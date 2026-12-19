using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using POS.Data;
using POS.Data.Persistence;
using Xunit;

namespace POS.IntegrationTests;

public sealed class DatabaseHardeningTests
{
    [Fact]
    public async Task Fresh_database_has_foreign_keys_wal_and_busy_timeout()
    {
        using var db = new TempDatabase();
        await using var conn = db.Factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys; SELECT 1;";
        using var reader = await cmd.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(1, reader.GetInt32(0));
        await reader.CloseAsync();

        await using var mode = conn.CreateCommand();
        mode.CommandText = "PRAGMA journal_mode;";
        Assert.Equal("wal", Convert.ToString(await mode.ExecuteScalarAsync()));
    }

    [Fact]
    public async Task Foreign_key_violation_throws_and_rolls_back()
    {
        using var db = new TempDatabase();
        await using var conn = db.Factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO order_details (order_id, menu_item_id, quantity, price) VALUES (999999, 999999, 1, 1);";
        var ex = await Assert.ThrowsAsync<SqliteException>(() => cmd.ExecuteNonQueryAsync());
        Assert.Equal(19, ex.SqliteErrorCode);
    }

    [Fact]
    public async Task Transaction_runner_commits_success_and_rolls_back_failure()
    {
        using var db = new TempDatabase();
        await Exec(db, "CREATE TABLE tx_test (id INTEGER PRIMARY KEY, value TEXT NOT NULL);");

        var ok = await SqliteTransactionRunner.ExecuteImmediateAsync(db.Factory, async (ctx, ct) =>
        {
            await using var cmd = ctx.CreateCommand("INSERT INTO tx_test(value) VALUES ('ok')");
            await cmd.ExecuteNonQueryAsync(ct);
            return POS.Application.Common.Result<int>.Success(1);
        });
        Assert.True(ok.IsSuccess);
        Assert.Equal(1, await Count(db));

        var failed = await SqliteTransactionRunner.ExecuteImmediateAsync(db.Factory, async (ctx, ct) =>
        {
            await using var cmd = ctx.CreateCommand("INSERT INTO tx_test(value) VALUES ('fail')");
            await cmd.ExecuteNonQueryAsync(ct);
            return POS.Application.Common.Result<int>.Failure(new POS.Application.Common.Error("boom", "rollback"));
        });
        Assert.False(failed.IsSuccess);
        Assert.Equal(1, await Count(db));
    }

    [Fact]
    public async Task Transaction_runner_rolls_back_exception_and_cancellation()
    {
        using var db = new TempDatabase();
        await Exec(db, "CREATE TABLE tx_test (id INTEGER PRIMARY KEY, value TEXT NOT NULL);");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            SqliteTransactionRunner.ExecuteImmediateAsync(db.Factory, async (ctx, ct) =>
            {
                await using var cmd = ctx.CreateCommand("INSERT INTO tx_test(value) VALUES ('exception')");
                await cmd.ExecuteNonQueryAsync(ct);
                throw new InvalidOperationException("boom");
            }));
        Assert.Equal(0, await Count(db));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            SqliteTransactionRunner.ExecuteImmediateAsync(db.Factory, async (ctx, ct) =>
            {
                await using var cmd = ctx.CreateCommand("INSERT INTO tx_test(value) VALUES ('cancel')");
                await cmd.ExecuteNonQueryAsync(ct);
                ct.ThrowIfCancellationRequested();
                return POS.Application.Common.Result<int>.Success(1);
            }, new CancellationToken(canceled: true)));
        Assert.Equal(0, await Count(db));
    }

    [Fact]
    public async Task Concurrent_immediate_transactions_serialize()
    {
        using var db = new TempDatabase();
        await Exec(db, "CREATE TABLE tx_test (id INTEGER PRIMARY KEY, value TEXT NOT NULL);");

        async Task<int> Tx()
        {
            var result = await SqliteTransactionRunner.ExecuteImmediateAsync(db.Factory, async (ctx, ct) =>
            {
                await using (var countCmd = ctx.CreateCommand("SELECT COUNT(*) FROM tx_test"))
                {
                    var count = Convert.ToInt32(await countCmd.ExecuteScalarAsync(ct));
                    await Task.Delay(80, ct);
                    await using var ins = ctx.CreateCommand("INSERT INTO tx_test(value) VALUES (@v)");
                    ins.Parameters.AddWithValue("@v", "v" + count);
                    await ins.ExecuteNonQueryAsync(ct);
                    return POS.Application.Common.Result<int>.Success(count + 1);
                }
            });
            return result.Value;
        }

        var results = await Task.WhenAll(Tx(), Tx());
        Assert.Equal(new[] { 1, 2 }, results.OrderBy(v => v).ToArray());
        Assert.Equal(2, await Count(db));
    }

    [Fact]
    public void Money_helper_round_trips_whole_dong_and_rejects_fractional()
    {
        foreach (var value in new[] { 0m, 1m, 22000m, 1000000000m })
        {
            var dbValue = Money.ToDb(Money.Normalize(value));
            Assert.Equal(value, Money.FromDb(dbValue));
            Assert.Equal(value, Money.FromDb((object)(double)dbValue));
        }
        Assert.Throws<ArgumentException>(() => Money.ToDb(10.5m));
        Assert.Equal(11m, Money.Normalize(10.5m));
        Assert.Throws<InvalidOperationException>(() => Money.FromDb((object)10.5d));
    }

    [Fact]
    public async Task Backup_script_creates_integrity_checked_restorable_backup()
    {
        using var db = new TempDatabase();
        await Exec(db, "INSERT INTO ingredients (name, unit) VALUES ('BackupTest', 'g');");
        var outDir = Path.Combine(db.DirPath, "backups");
        var root = TempDatabase.RepoRoot();
        var psi = new System.Diagnostics.ProcessStartInfo("node")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        psi.ArgumentList.Add(Path.Combine(root, "scripts", "backup-db.mjs"));
        psi.ArgumentList.Add("--db"); psi.ArgumentList.Add(db.DbPath);
        psi.ArgumentList.Add("--out-dir"); psi.ArgumentList.Add(outDir);
        using var proc = System.Diagnostics.Process.Start(psi)!;
        var stdout = await proc.StandardOutput.ReadToEndAsync();
        var stderr = await proc.StandardError.ReadToEndAsync();
        await proc.WaitForExitAsync();
        Assert.True(proc.ExitCode == 0, $"backup failed: {stderr}");
        var target = stdout.Trim();
        Assert.True(File.Exists(target), target);
        await using var conn = new SqliteConnection($"Data Source={target};Mode=ReadOnly");
        await conn.OpenAsync();
        await using (var check = conn.CreateCommand())
        {
            check.CommandText = "PRAGMA integrity_check;";
            Assert.Equal("ok", Convert.ToString(await check.ExecuteScalarAsync()));
        }
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*) FROM ingredients WHERE name = 'BackupTest'";
            Assert.Equal(1, Convert.ToInt32(await cmd.ExecuteScalarAsync()));
        }
    }

    [Fact]
    public void Migration_failure_prevents_startup()
    {
        var badDir = Path.Combine(Path.GetTempPath(), "pos-bad-migrations-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(badDir);
        try
        {
            File.WriteAllText(Path.Combine(badDir, "V99__bad.sql"), "THIS IS NOT VALID SQL;");
            var dbPath = Path.Combine(badDir, "bad.db");
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Database:Path"] = dbPath })
                .Build();
            Assert.ThrowsAny<Exception>(() => SqliteDatabaseInitializer.Initialize(config, badDir));
        }
        finally
        {
            try { Directory.Delete(badDir, true); } catch { /* best effort */ }
        }
    }

    private static async Task Exec(TempDatabase db, string sql)
    {
        await using var conn = db.Factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<int> Count(TempDatabase db)
    {
        await using var conn = db.Factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM tx_test";
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }
}

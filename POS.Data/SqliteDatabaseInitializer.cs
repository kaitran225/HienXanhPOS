using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using POS.Data.Persistence;

namespace POS.Data;

public static class SqliteDatabaseInitializer
{
    public static string Initialize(IConfiguration configuration, string? migrationsPath = null)
    {
        var path = DatabasePathResolver.Resolve(configuration);
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        if (!File.Exists(path)) CreateEmptyDatabase(path);
        var connectionString = new SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true, DefaultTimeout = 5 }.ConnectionString;
        DatabaseMigrationRunner.Run(connectionString, migrationsPath);
        using (var conn = new SqliteConnection(connectionString))
        {
            conn.Open();
            using (var pragma = conn.CreateCommand())
            {
                pragma.CommandText = "PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL; PRAGMA busy_timeout=5000;";
                pragma.ExecuteNonQuery();
            }
            using (var fk = conn.CreateCommand())
            {
                fk.CommandText = "PRAGMA foreign_keys;";
                var fkValue = Convert.ToInt32(fk.ExecuteScalar());
                if (fkValue != 1) throw new InvalidOperationException("SQLite foreign keys are not enabled.");
            }
            using (var mode = conn.CreateCommand())
            {
                mode.CommandText = "PRAGMA journal_mode;";
                var journal = Convert.ToString(mode.ExecuteScalar());
                if (!string.Equals(journal, "wal", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("SQLite WAL mode is not enabled.");
            }
            using (var check = conn.CreateCommand())
            {
                check.CommandText = "PRAGMA integrity_check;";
                var result = Convert.ToString(check.ExecuteScalar());
                if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"SQLite integrity check failed: {result}");
            }
        }
        return path;
    }

    private static void CreateEmptyDatabase(string path)
    {
        using var conn = new SqliteConnection($"Data Source={path}");
        conn.Open();
    }
}

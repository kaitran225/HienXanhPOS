using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using POS.Data;

namespace POS.Web;

public sealed record SqlQueryRequest(string? Sql);

public static class AdminEndpoints
{
    private const int MaxRows = 200;

    public static void MapAdminEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/admin/schema", async (IConfiguration config, CancellationToken ct) =>
        {
            try
            {
                await using var conn = OpenReadOnly(config);
                await conn.OpenAsync(ct);
                var names = new List<string>();
                await using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT name FROM sqlite_master WHERE type IN ('table','view') AND name NOT LIKE 'sqlite_%' ORDER BY name";
                    await using var reader = await cmd.ExecuteReaderAsync(ct);
                    while (await reader.ReadAsync(ct)) names.Add(reader.GetString(0));
                }
                var tables = new List<object>();
                foreach (var name in names)
                {
                    var columns = new List<string>();
                    await using var cmd = conn.CreateCommand();
                    cmd.CommandText = $"PRAGMA table_info(\"{name.Replace("\"", "\"\"")}\")";
                    await using var reader = await cmd.ExecuteReaderAsync(ct);
                    while (await reader.ReadAsync(ct)) columns.Add(reader.GetString(1));
                    tables.Add(new { name, columns });
                }
                return Results.Ok(tables);
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        api.MapPost("/admin/query", async (SqlQueryRequest body, IConfiguration config, CancellationToken ct) =>
        {
            var sql = (body.Sql ?? "").Trim();
            if (sql.EndsWith(';')) sql = sql[..^1].TrimEnd();
            if (sql.Length == 0) return Results.BadRequest(new { error = "Vui lòng nhập câu lệnh SQL." });
            if (sql.Contains(';')) return Results.BadRequest(new { error = "Chỉ hỗ trợ một câu lệnh mỗi lần chạy." });
            if (!Regex.IsMatch(sql, @"^(select|with|explain|pragma)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                return Results.BadRequest(new { error = "Chỉ hỗ trợ truy vấn đọc dữ liệu (SELECT / WITH / EXPLAIN / PRAGMA)." });

            var sw = Stopwatch.StartNew();
            try
            {
                await using var conn = OpenReadOnly(config);
                await conn.OpenAsync(ct);
                await using (var ro = conn.CreateCommand())
                {
                    ro.CommandText = "PRAGMA query_only = ON;";
                    await ro.ExecuteNonQueryAsync(ct);
                }
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;
                cmd.CommandTimeout = 5;
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                var columns = new List<string>();
                for (var i = 0; i < reader.FieldCount; i++) columns.Add(reader.GetName(i));
                var rows = new List<object?[]>();
                var truncated = false;
                while (await reader.ReadAsync(ct))
                {
                    if (rows.Count >= MaxRows) { truncated = true; break; }
                    var row = new object?[reader.FieldCount];
                    for (var i = 0; i < reader.FieldCount; i++)
                    {
                        if (reader.IsDBNull(i)) { row[i] = null; continue; }
                        var value = reader.GetValue(i);
                        row[i] = value is byte[] bytes ? $"[blob {bytes.Length} bytes]" : value;
                    }
                    rows.Add(row);
                }
                sw.Stop();
                return Results.Ok(new
                {
                    columns,
                    rows,
                    rowCount = rows.Count,
                    truncated,
                    elapsedMs = sw.ElapsedMilliseconds
                });
            }
            catch (SqliteException ex)
            {
                return Results.BadRequest(new { error = "Lỗi SQL: " + ex.Message });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });
    }

    private static SqliteConnection OpenReadOnly(IConfiguration config)
    {
        var path = DatabasePathResolver.Resolve(config);
        var cs = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly,
            Cache = SqliteCacheMode.Shared
        }.ConnectionString;
        return new SqliteConnection(cs);
    }
}

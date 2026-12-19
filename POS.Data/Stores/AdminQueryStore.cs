using System.Data;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using POS.Application.Common;
using POS.Application.Features.Admin;

namespace POS.Data.Stores;

public sealed class AdminQueryStore(IConfiguration configuration) : IAdminQueryStore
{
    private static readonly HashSet<string> AllowedTables = new(StringComparer.OrdinalIgnoreCase)
    {
        "categories", "menu_items", "discounts", "customer", "customer_points", "orders", "order_details",
        "order_detail_options", "refunds", "tables", "shift_sessions", "audit_log", "finance_entries",
        "daily_sales", "ingredients", "ingredient_tracking", "ingredient_conversions", "unit_conversions",
        "recipe_ingredients", "notebook_recipes", "product_option_groups", "product_option_values",
        "menu_item_option_groups"
    };
    private const int MaxValueBytes = 64 * 1024;
    private const int MaxResultBytes = 512 * 1024;

    private SqliteConnection OpenReadOnly()
    {
        var path = DatabasePathResolver.Resolve(configuration);
        var cs = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ConnectionString;
        return new SqliteConnection(cs);
    }

    public async Task<Result<IReadOnlyList<AdminSchemaTable>>> GetSchemaAsync(CancellationToken ct = default)
    {
        try
        {
            await using var conn = OpenReadOnly();
            await conn.OpenAsync(ct).ConfigureAwait(false);
            await using (var ro = conn.CreateCommand())
            {
                ro.CommandText = "PRAGMA query_only = ON;";
                await ro.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            }
            var tables = new List<AdminSchemaTable>();
            foreach (var name in AllowedTables.OrderBy(t => t, StringComparer.OrdinalIgnoreCase))
            {
                var columns = new List<string>();
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT name FROM pragma_table_info(@Name) ORDER BY cid";
                cmd.Parameters.AddWithValue("@Name", name);
                await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                while (await reader.ReadAsync(ct).ConfigureAwait(false)) columns.Add(reader.GetString(0));
                if (columns.Count > 0 && !(name == "users"))
                {
                    var foreignKeys = new List<AdminForeignKey>();
                    await using var fkCmd = conn.CreateCommand();
                    fkCmd.CommandText = "SELECT \"from\", \"table\", \"to\" FROM pragma_foreign_key_list('" + name.Replace("'", "''") + "') ORDER BY id, seq";
                    await using var fkReader = await fkCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                    while (await fkReader.ReadAsync(ct).ConfigureAwait(false))
                    {
                        var from = fkReader.GetString(0);
                        var toTable = fkReader.GetString(1);
                        var toColumn = fkReader.IsDBNull(2) ? "id" : fkReader.GetString(2);
                        if (AllowedTables.Contains(toTable))
                            foreignKeys.Add(new AdminForeignKey(from, toTable, toColumn));
                    }
                    tables.Add(new AdminSchemaTable(name, columns, foreignKeys));
                }
            }
            return Result<IReadOnlyList<AdminSchemaTable>>.Success(tables);
        }
        catch (Exception)
        {
            return Result<IReadOnlyList<AdminSchemaTable>>.Failure(new Error("schema_error", "Không đọc được lược đồ dữ liệu."));
        }
    }

    public async Task<Result<AdminQueryResult>> RunReadOnlyAsync(string sql, int maxRows = 500, int timeoutSeconds = 5, CancellationToken ct = default)
    {
        var normalized = (sql ?? string.Empty).Trim();
        if (normalized.EndsWith(';')) normalized = normalized[..^1].TrimEnd();
        if (normalized.Length == 0) return Result<AdminQueryResult>.Failure(new Error("invalid_query", "Vui lòng nhập câu lệnh SQL."));
        if (normalized.Length > 10_000) return Result<AdminQueryResult>.Failure(new Error("invalid_query", "Câu lệnh SQL quá dài."));
        var stripped = Regex.Replace(normalized, @"/\*.*?\*/", " ", RegexOptions.Singleline);
        stripped = Regex.Replace(stripped, @"--[^\r\n]*", " ");
        if (stripped.Contains(';')) return Result<AdminQueryResult>.Failure(new Error("forbidden", "Chỉ hỗ trợ một câu lệnh mỗi lần chạy."));
        if (!Regex.IsMatch(stripped, @"^(select|with)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return Result<AdminQueryResult>.Failure(new Error("forbidden", "Chỉ cho phép truy vấn đọc dữ liệu (SELECT)."));
        if (Regex.IsMatch(stripped, @"\bwith\s+recursive\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return Result<AdminQueryResult>.Failure(new Error("forbidden", "Không hỗ trợ truy vấn đệ quy."));
        if (Regex.IsMatch(stripped, @"\b(insert|update|delete|drop|alter|create|attach|detach|pragma|vacuum|replace|reindex|analyze|load_extension|writefile|readfile)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return Result<AdminQueryResult>.Failure(new Error("forbidden", "Chỉ cho phép truy vấn đọc dữ liệu (SELECT)."));
        if (Regex.IsMatch(stripped, @"\b(users|sqlite_master|sqlite_schema|sqlite_temp_master|sqlite_sequence|password_hash|security_stamp|password)\b|pragma_", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return Result<AdminQueryResult>.Failure(new Error("forbidden", "Không được phép truy cập bảng hoặc cột nhạy cảm."));

        foreach (Match match in Regex.Matches(stripped, @"\b(?:from|join)\s+[\[\`""]?([A-Za-z_][A-Za-z0-9_]*)", RegexOptions.IgnoreCase))
        {
            var table = match.Groups[1].Value;
            if (!AllowedTables.Contains(table))
                return Result<AdminQueryResult>.Failure(new Error("forbidden", $"Bảng '{table}' không được phép truy cập."));
        }

        var sw = Stopwatch.StartNew();
        try
        {
            await using var conn = OpenReadOnly();
            await conn.OpenAsync(ct).ConfigureAwait(false);
            await using (var ro = conn.CreateCommand())
            {
                ro.CommandText = "PRAGMA query_only = ON;";
                await ro.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            }
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = normalized;
            cmd.CommandTimeout = Math.Clamp(timeoutSeconds, 1, 30);
            await using var reader = await cmd.ExecuteReaderAsync(CommandBehavior.SingleResult, ct).ConfigureAwait(false);
            var columns = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToList();
            var rows = new List<object?[]>();
            var truncated = false;
            string? truncationReason = null;
            long totalBytes = 0;
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                if (sw.Elapsed > TimeSpan.FromSeconds(timeoutSeconds))
                    return Result<AdminQueryResult>.Failure(new Error("timeout", "Truy vấn quá thời gian cho phép."));
                if (rows.Count >= Math.Clamp(maxRows, 1, 500))
                {
                    truncated = true;
                    truncationReason = "row_limit";
                    break;
                }
                var row = new object?[reader.FieldCount];
                for (var i = 0; i < reader.FieldCount; i++)
                {
                    if (reader.IsDBNull(i)) { row[i] = null; continue; }
                    var value = reader.GetValue(i);
                    if (value is string text)
                    {
                        if (text.Length * 2 > MaxValueBytes)
                        {
                            row[i] = text[..(MaxValueBytes / 2)] + "…";
                            truncated = true;
                            truncationReason ??= "value_too_large";
                            totalBytes += MaxValueBytes;
                        }
                        else
                        {
                            row[i] = text;
                            totalBytes += text.Length * 2;
                        }
                    }
                    else if (value is byte[] bytes)
                    {
                        if (bytes.Length > MaxValueBytes) { row[i] = $"[blob {bytes.Length} bytes truncated]"; truncated = true; truncationReason ??= "value_too_large"; }
                        else row[i] = $"[blob {bytes.Length} bytes]";
                        totalBytes += MaxValueBytes;
                    }
                    else
                    {
                        row[i] = value;
                        totalBytes += 16;
                    }
                }
                if (totalBytes > MaxResultBytes)
                {
                    truncated = true;
                    truncationReason ??= "byte_limit";
                    break;
                }
                rows.Add(row);
            }
            return Result<AdminQueryResult>.Success(new AdminQueryResult(columns, rows, rows.Count, truncated, truncationReason));
        }
        catch (OperationCanceledException)
        {
            return Result<AdminQueryResult>.Failure(new Error("timeout", "Truy vấn đã bị huỷ hoặc quá thời gian."));
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 9 || ex.Message.Contains("interrupted", StringComparison.OrdinalIgnoreCase))
        {
            return Result<AdminQueryResult>.Failure(new Error("timeout", "Truy vấn quá thời gian cho phép."));
        }
        catch (SqliteException)
        {
            return Result<AdminQueryResult>.Failure(new Error("invalid_query", "Câu lệnh SQL không hợp lệ."));
        }
    }
}

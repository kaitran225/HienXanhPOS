using System.Text.Json;
using POS.Core.Contracts;
using POS.Data;

namespace POS.Web.Services;

public sealed class SettingsBackupService(IDbConnectionFactory factory)
{
    private static readonly string[] Tables =
    [
        "categories", "discounts", "customer", "tables", "menu_items",
        "ingredients", "ingredient_tracking", "ingredient_conversions",
        "notebook_recipes", "recipe_ingredients"
    ];

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<string> ExportAsync(CancellationToken ct = default)
    {
        var data = new Dictionary<string, object?>();
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        foreach (var table in Tables)
        {
            var rows = new List<Dictionary<string, object?>>();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"SELECT * FROM \"{table}\"";
            await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                for (var i = 0; i < reader.FieldCount; i++)
                    row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                rows.Add(row);
            }
            data[table] = rows;
        }
        return JsonSerializer.Serialize(new { app = "hienxanh-pos", version = 1, exportedAt = DateTime.UtcNow, tables = data }, JsonOptions);
    }

    public async Task<(bool Ok, string Message)> RestoreAsync(JsonElement root, CancellationToken ct = default)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("tables", out var tablesEl) || tablesEl.ValueKind != JsonValueKind.Object)
            return (false, "Tệp sao lưu không hợp lệ.");
        if (!root.TryGetProperty("app", out var appEl) || !string.Equals(appEl.GetString(), "hienxanh-pos", StringComparison.Ordinal) ||
            !tablesEl.TryGetProperty("categories", out _) || !tablesEl.TryGetProperty("menu_items", out _))
            return (false, "Tệp sao lưu không đúng định dạng Hiên Xanh POS.");
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        await using (var fk = conn.CreateCommand())
        {
            fk.CommandText = "PRAGMA foreign_keys = OFF";
            await fk.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
        await using var tx = await conn.BeginTransactionAsync(ct).ConfigureAwait(false);
        try
        {
            for (var i = Tables.Length - 1; i >= 0; i--)
            {
                await using var del = conn.CreateCommand();
                del.Transaction = tx;
                del.CommandText = $"DELETE FROM \"{Tables[i]}\"";
                await del.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            }
            var imported = 0;
            foreach (var table in Tables)
            {
                if (!tablesEl.TryGetProperty(table, out var rowsEl) || rowsEl.ValueKind != JsonValueKind.Array) continue;
                var validColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                await using (var info = conn.CreateCommand())
                {
                    info.Transaction = tx;
                    info.CommandText = $"PRAGMA table_info(\"{table}\")";
                    await using var reader = await info.ExecuteReaderAsync(ct).ConfigureAwait(false);
                    while (await reader.ReadAsync(ct).ConfigureAwait(false)) validColumns.Add(reader.GetString(1));
                }
                foreach (var rowEl in rowsEl.EnumerateArray())
                {
                    if (rowEl.ValueKind != JsonValueKind.Object) continue;
                    var columns = new List<string>();
                    var parameters = new List<object?>();
                    foreach (var prop in rowEl.EnumerateObject())
                    {
                        if (!validColumns.Contains(prop.Name)) continue;
                        columns.Add(prop.Name);
                        parameters.Add(prop.Value.ValueKind switch
                        {
                            JsonValueKind.Null or JsonValueKind.Undefined => null,
                            JsonValueKind.Number => prop.Value.TryGetInt64(out var l) ? l : prop.Value.GetDouble(),
                            JsonValueKind.True => 1L,
                            JsonValueKind.False => 0L,
                            _ => prop.Value.GetString()
                        });
                    }
                    if (columns.Count == 0) continue;
                    await using var ins = conn.CreateCommand();
                    ins.Transaction = tx;
                    var names = string.Join(", ", columns.Select(c => $"\"{c}\""));
                    var holders = string.Join(", ", columns.Select((_, idx) => $"@p{idx}"));
                    ins.CommandText = $"INSERT INTO \"{table}\" ({names}) VALUES ({holders})";
                    for (var p = 0; p < parameters.Count; p++) ins.Parameters.AddWithValue($"@p{p}", parameters[p] ?? DBNull.Value);
                    await ins.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
                    imported++;
                }
            }
            await tx.CommitAsync(ct).ConfigureAwait(false);
            return (true, $"Đã khôi phục {imported} dòng dữ liệu.");
        }
        catch (Exception)
        {
            try { await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(false); } catch { /* ignore */ }
            return (false, "Không thể khôi phục dữ liệu từ tệp sao lưu.");
        }
    }
}

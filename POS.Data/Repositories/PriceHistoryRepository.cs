using System.Globalization;
using POS.Core.Contracts;
using POS.Core.Models;
using POS.Data;

namespace POS.Data.Repositories;

public sealed class PriceHistoryRepository : IPriceHistoryRepository
{
    private readonly IDbConnectionFactory _factory;

    public PriceHistoryRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task AddAsync(PriceHistoryEntry entry, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "INSERT INTO price_history (entity_type, entity_id, entity_name, field, old_value, new_value, changed_by, changed_at, reason) " +
            "VALUES (@EntityType, @EntityId, @EntityName, @Field, @OldValue, @NewValue, @ChangedBy, @ChangedAt, @Reason)");
        cmd.Parameters.AddWithValue("@EntityType", entry.EntityType);
        cmd.Parameters.AddWithValue("@EntityId", entry.EntityId);
        cmd.Parameters.AddWithValue("@EntityName", (object?)entry.EntityName ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Field", entry.Field);
        cmd.Parameters.AddWithValue("@OldValue", (object?)entry.OldValue ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@NewValue", (object?)entry.NewValue ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ChangedBy", string.IsNullOrWhiteSpace(entry.ChangedBy) ? "Staff" : entry.ChangedBy);
        cmd.Parameters.AddWithValue("@ChangedAt", string.IsNullOrWhiteSpace(entry.ChangedAt)
            ? DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            : entry.ChangedAt);
        cmd.Parameters.AddWithValue("@Reason", (object?)entry.Reason ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<PriceHistoryEntry>> GetRecentAsync(string? search = null, int limit = 300, CancellationToken cancellationToken = default)
    {
        var list = new List<PriceHistoryEntry>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "SELECT id, entity_type, entity_id, entity_name, field, old_value, new_value, changed_by, changed_at, reason " +
            "FROM price_history WHERE (@Search IS NULL OR COALESCE(entity_name, '') LIKE @Search ESCAPE '\\' OR field LIKE @Search ESCAPE '\\' OR COALESCE(changed_by, '') LIKE @Search ESCAPE '\\') " +
            "ORDER BY id DESC LIMIT @Limit");
        var term = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
        cmd.Parameters.AddWithValue("@Search", (object?)term ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Limit", Math.Clamp(limit, 1, 1000));
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            list.Add(new PriceHistoryEntry
            {
                Id = reader.GetInt32(0),
                EntityType = reader.GetString(1),
                EntityId = reader.GetInt32(2),
                EntityName = reader.IsDBNull(3) ? null : reader.GetString(3),
                Field = reader.GetString(4),
                OldValue = reader.IsDBNull(5) ? null : reader.GetDecimal(5),
                NewValue = reader.IsDBNull(6) ? null : reader.GetDecimal(6),
                ChangedBy = reader.IsDBNull(7) ? "Staff" : reader.GetString(7),
                ChangedAt = reader.IsDBNull(8) ? string.Empty : reader.GetString(8),
                Reason = reader.IsDBNull(9) ? null : reader.GetString(9)
            });
        }
        return list;
    }
}

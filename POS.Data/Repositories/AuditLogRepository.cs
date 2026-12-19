using System.Data.Common;
using POS.Data;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Data.Repositories;

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly IDbConnectionFactory _factory;

    public AuditLogRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task AddAsync(AuditLogEntry entry, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("INSERT INTO audit_log (username, action, entity_type, entity_id, details) VALUES (@User, @Action, @EntityType, @EntityId, @Details)");
        cmd.Parameters.AddWithValue("@User", entry.Username);
        cmd.Parameters.AddWithValue("@Action", entry.Action);
        cmd.Parameters.AddWithValue("@EntityType", (object?)entry.EntityType ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@EntityId", (object?)entry.EntityId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Details", (object?)entry.Details ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

}

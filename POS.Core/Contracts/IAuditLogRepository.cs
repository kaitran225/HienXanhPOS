using POS.Core.Models;

namespace POS.Core.Contracts;

public interface IAuditLogRepository
{
    Task AddAsync(AuditLogEntry entry, CancellationToken cancellationToken = default);

}

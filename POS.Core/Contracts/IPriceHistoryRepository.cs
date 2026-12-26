using POS.Core.Models;

namespace POS.Core.Contracts;

public interface IPriceHistoryRepository
{
    Task AddAsync(PriceHistoryEntry entry, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PriceHistoryEntry>> GetRecentAsync(string? search = null, int limit = 300, CancellationToken cancellationToken = default);
}

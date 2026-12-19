using POS.Core.Models;

namespace POS.Core.Contracts;

public interface IRecipeCostService
{
    Task<IReadOnlyList<RecipeCostResult>> GetRecipeCostsAsync(CancellationToken cancellationToken = default);
    Task RefreshMenuCostsAsync(CancellationToken cancellationToken = default);
}

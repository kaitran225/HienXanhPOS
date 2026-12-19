namespace POS.Application.Features.Menu;

public interface IMenuStockEstimator
{
    /// <summary>
    /// Estimates remaining servings per menu item from ingredient tracking and recipes.
    /// Menu items without a usable recipe/ingredient stock are omitted (unknown).
    /// </summary>
    Task<IReadOnlyDictionary<int, int>> EstimateAsync(CancellationToken ct = default);
}

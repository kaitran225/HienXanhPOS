using POS.Application.Abstractions.Persistence;
using POS.Core.Contracts;
using POS.Core.Models;
using POS.Core.Services;

namespace POS.Data.Services;

public sealed class RecipeCostService : IRecipeCostService
{
    private readonly IRecipeRepository _recipes;
    private readonly IIngredientRepository _ingredients;
    private readonly IDbConnectionFactory _factory;

    public RecipeCostService(IRecipeRepository recipes, IIngredientRepository ingredients, IDbConnectionFactory factory)
    {
        _recipes = recipes;
        _ingredients = ingredients;
        _factory = factory;
    }

    public async Task<IReadOnlyList<RecipeCostResult>> GetRecipeCostsAsync(CancellationToken cancellationToken = default)
    {
        var recipes = await _recipes.GetRecipesAsync(cancellationToken).ConfigureAwait(false);
        var catalog = await _ingredients.GetIngredientCatalogAsync(cancellationToken).ConfigureAwait(false);
        var unitConversions = await _ingredients.GetUnitConversionsAsync(cancellationToken).ConfigureAwait(false);
        var byId = catalog.GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.First());
        var byName = catalog
            .GroupBy(c => c.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var results = new List<RecipeCostResult>(recipes.Count);
        foreach (var recipe in recipes)
            results.Add(RecipeCostCalculator.Calculate(recipe, byId, byName, unitConversions));
        return results;
    }

    public async Task RefreshMenuCostsAsync(CancellationToken cancellationToken = default)
    {
        var results = await GetRecipeCostsAsync(cancellationToken).ConfigureAwait(false);
        var costsByMenuItem = new Dictionary<int, decimal?>();
        foreach (var result in results)
        {
            if (!result.MenuItemId.HasValue) continue;
            costsByMenuItem[result.MenuItemId.Value] = result.TotalCost;
        }

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var tx = await conn.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var clear = conn.CreateTextCommand("UPDATE menu_items SET cost_price = NULL"))
        {
            clear.Transaction = tx;
            await clear.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        foreach (var pair in costsByMenuItem)
        {
            await using var update = conn.CreateTextCommand("UPDATE menu_items SET cost_price = @Cost WHERE id = @Id");
            update.Transaction = tx;
            update.Parameters.AddWithValue("@Cost", (object?)pair.Value ?? DBNull.Value);
            update.Parameters.AddWithValue("@Id", pair.Key);
            await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}

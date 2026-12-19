using POS.Application.Abstractions.Persistence;
using POS.Application.Common;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Application.Features.Recipes;

public sealed record RecipeCatalogDto(
    IReadOnlyList<NotebookRecipe> Recipes,
    IReadOnlyList<IngredientCatalogItem> Catalog);

public sealed class GetRecipesHandler(IRecipeRepository recipes, IIngredientRepository ingredients, IRecipeCostService costService)
{
    public async Task<Result<RecipeCatalogDto>> HandleAsync(CancellationToken ct = default)
    {
        var list = (await recipes.GetRecipesAsync(ct).ConfigureAwait(false)).ToList();
        var catalog = await ingredients.GetIngredientCatalogAsync(ct).ConfigureAwait(false);
        var costs = await costService.GetRecipeCostsAsync(ct).ConfigureAwait(false);
        var byRecipe = costs.GroupBy(c => c.RecipeId).ToDictionary(g => g.Key, g => g.First());
        foreach (var recipe in list)
        {
            if (!byRecipe.TryGetValue(recipe.Id, out var cost)) continue;
            recipe.KnownCost = cost.KnownCost;
            recipe.TotalCost = cost.TotalCost;
            recipe.CostComplete = cost.Complete;
            recipe.MissingCostCount = cost.MissingCount;
            var lines = cost.Lines.GroupBy(l => l.LineId).ToDictionary(g => g.Key, g => g.First());
            foreach (var item in recipe.Items)
            {
                if (!lines.TryGetValue(item.Id, out var line)) continue;
                item.LineCost = line.Cost;
                item.CostReason = line.Reason;
                item.CostPurchaseUnit = line.PurchaseUnit;
            }
        }
        return Result<RecipeCatalogDto>.Success(new RecipeCatalogDto(list, catalog));
    }
}

public sealed class RecipeItemInput
{
    public int? IngredientId { get; set; }
    public string? IngredientName { get; set; }
    public decimal Quantity { get; set; }
    public string? Unit { get; set; }
    public string? Note { get; set; }
}

public sealed record SaveRecipeRequest(
    int? Id,
    string? Title,
    int? MenuItemId,
    string? Steps,
    string? Note,
    IReadOnlyList<RecipeItemInput>? Items);

public sealed class SaveRecipeHandler(IRecipeRepository repo, IRecipeCostService costService)
{
    public async Task<Result<int>> HandleAsync(SaveRecipeRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            return Result<int>.Failure(new Error("validation", "Tên công thức không được trống."));
        foreach (var item in request.Items ?? Array.Empty<RecipeItemInput>())
        {
            if (string.IsNullOrWhiteSpace(item.IngredientName))
                return Result<int>.Failure(new Error("validation", "Tên nguyên liệu không được trống."));
            if (item.Quantity <= 0)
                return Result<int>.Failure(new Error("validation", "Số lượng nguyên liệu phải lớn hơn 0."));
            if (string.IsNullOrWhiteSpace(item.Unit))
                return Result<int>.Failure(new Error("validation", "Đơn vị nguyên liệu không được trống."));
        }
        var recipe = new NotebookRecipe
        {
            Id = request.Id ?? 0,
            Title = request.Title.Trim(),
            MenuItemId = request.MenuItemId,
            Steps = request.Steps ?? string.Empty,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            Items = (request.Items ?? Array.Empty<RecipeItemInput>()).Select(i => new RecipeIngredient
            {
                IngredientId = i.IngredientId,
                IngredientName = (i.IngredientName ?? string.Empty).Trim(),
                Quantity = i.Quantity,
                Unit = (i.Unit ?? string.Empty).Trim(),
                Note = string.IsNullOrWhiteSpace(i.Note) ? null : i.Note.Trim()
            }).ToList()
        };
        if (recipe.Id == 0)
        {
            await repo.AddRecipeAsync(recipe, ct).ConfigureAwait(false);
        }
        else if (!await repo.UpdateRecipeAsync(recipe, ct).ConfigureAwait(false))
        {
            return Result<int>.Failure(new Error("not_found", "Không tìm thấy công thức."));
        }
        await costService.RefreshMenuCostsAsync(ct).ConfigureAwait(false);
        return Result<int>.Success(recipe.Id);
    }
}

public sealed class DeleteRecipeHandler(IRecipeRepository repo, IRecipeCostService costService)
{
    public async Task<Result> HandleAsync(int id, CancellationToken ct = default)
    {
        var all = await repo.GetRecipesAsync(ct).ConfigureAwait(false);
        if (all.All(r => r.Id != id)) return Result.Failure(new Error("not_found", "Không tìm thấy công thức."));
        await repo.DeleteRecipeAsync(id, ct).ConfigureAwait(false);
        await costService.RefreshMenuCostsAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }
}

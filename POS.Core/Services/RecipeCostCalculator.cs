using POS.Core.Models;

namespace POS.Core.Services;

/// <summary>
/// Single source of truth for recipe and product cost calculation.
/// Reads the latest ingredient purchase price and per-ingredient conversions from the database;
/// measurement units use the standardised enum in <see cref="StandardMeasurement"/>.
/// </summary>
public static class RecipeCostCalculator
{
    public static RecipeCostResult Calculate(
        NotebookRecipe recipe,
        IReadOnlyDictionary<int, IngredientCatalogItem> catalogById,
        IReadOnlyDictionary<string, IngredientCatalogItem> catalogByName)
    {
        var result = new RecipeCostResult
        {
            RecipeId = recipe.Id,
            MenuItemId = recipe.MenuItemId
        };
        decimal knownCost = 0m;
        var missing = 0;
        var positiveItems = 0;

        foreach (var item in recipe.Items)
        {
            var name = (item.IngredientName ?? string.Empty).Trim();
            var quantity = item.Quantity;
            if (name.Length == 0 || quantity <= 0)
            {
                result.Lines.Add(new RecipeLineCostResult { LineId = item.Id, Reason = "optional" });
                continue;
            }
            positiveItems++;

            IngredientCatalogItem? catalogItem = null;
            if (item.IngredientId.HasValue) catalogById.TryGetValue(item.IngredientId.Value, out catalogItem);
            if (catalogItem is null) catalogByName.TryGetValue(name, out catalogItem);

            var useAverage = catalogItem?.AverageUnitCost.HasValue == true && !string.IsNullOrWhiteSpace(catalogItem.AverageCostUnit);
            var unitPrice = useAverage ? catalogItem!.AverageUnitCost!.Value : catalogItem?.LatestUnitPrice ?? 0m;
            if (catalogItem is null || (!useAverage && catalogItem.LatestUnitPrice is null))
            {
                missing++;
                result.Lines.Add(new RecipeLineCostResult { LineId = item.Id, Reason = "price" });
                continue;
            }

            var recipeUnit = (string.IsNullOrWhiteSpace(item.Unit) ? catalogItem.Unit : item.Unit)?.Trim() ?? string.Empty;
            var purchaseUnit = (useAverage ? catalogItem.AverageCostUnit : catalogItem.LatestPriceUnit ?? string.Empty)?.Trim() ?? string.Empty;
            var recipeKey = NormalizeUnit(recipeUnit);
            var purchaseKey = NormalizeUnit(purchaseUnit);
            if (recipeKey.Length == 0 || purchaseKey.Length == 0)
            {
                missing++;
                result.Lines.Add(new RecipeLineCostResult { LineId = item.Id, Reason = "unit", PurchaseUnit = purchaseUnit });
                continue;
            }

            var factor = FindUnitFactor(recipeKey, purchaseKey, catalogItem);
            var effectiveQuantity = quantity;
            if (factor is null && item.AltQuantity is > 0m && !string.IsNullOrWhiteSpace(item.AltUnit))
            {
                var altKey = NormalizeUnit(item.AltUnit);
                var altFactor = altKey.Length == 0 ? null : FindUnitFactor(altKey, purchaseKey, catalogItem);
                if (altFactor is not null)
                {
                    factor = altFactor;
                    effectiveQuantity = item.AltQuantity.Value;
                }
            }
            if (factor is null)
            {
                missing++;
                result.Lines.Add(new RecipeLineCostResult
                {
                    LineId = item.Id,
                    Reason = "mismatch",
                    PurchaseUnit = purchaseUnit
                });
                continue;
            }

            var lineCost = effectiveQuantity * unitPrice * factor.Value;
            knownCost += lineCost;
            result.Lines.Add(new RecipeLineCostResult
            {
                LineId = item.Id,
                Cost = lineCost,
                PurchaseUnit = purchaseUnit
            });
        }

        result.KnownCost = knownCost;
        result.MissingCount = missing;
        result.Complete = positiveItems > 0 && missing == 0;
        result.TotalCost = result.Complete ? knownCost : null;
        return result;
    }

    private static string NormalizeUnit(string? unit)
        => (unit ?? string.Empty).Trim().ToLowerInvariant().Replace(" ", "").Replace(".", "");

    public static decimal? FindUnitFactor(
        string fromKey,
        string toKey,
        IngredientCatalogItem catalogItem)
    {
        if (string.Equals(fromKey, toKey, StringComparison.OrdinalIgnoreCase)) return 1m;

        var edges = new Dictionary<string, List<(string To, decimal Factor)>>(StringComparer.OrdinalIgnoreCase);
        void AddEdge(string from, string to, decimal factor)
        {
            if (from.Length == 0 || to.Length == 0 || factor <= 0) return;
            if (!edges.TryGetValue(from, out var list)) edges[from] = list = new List<(string, decimal)>();
            list.Add((to, factor));
        }
        void AddConversion(string fromRaw, string toRaw, decimal factor)
        {
            var from = NormalizeUnit(fromRaw);
            var to = NormalizeUnit(toRaw);
            if (factor <= 0 || from.Length == 0 || to.Length == 0 || string.Equals(from, to, StringComparison.OrdinalIgnoreCase)) return;
            AddEdge(from, to, factor);
            AddEdge(to, from, 1m / factor);
        }

        foreach (var unit in StandardMeasurement.Units)
        {
            var factor = StandardMeasurement.Factor(unit, "g") ?? StandardMeasurement.Factor(unit, "ml");
            if (factor.HasValue) AddConversion(unit, StandardMeasurement.Factor(unit, "g").HasValue ? "g" : "ml", factor.Value);
        }
        foreach (var conversion in catalogItem.Conversions)
            AddConversion(conversion.FromUnit, conversion.ToUnit, conversion.Factor);

        var queue = new Queue<(string Unit, decimal Factor)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { fromKey };
        queue.Enqueue((fromKey, 1m));
        while (queue.Count > 0)
        {
            var (unit, factor) = queue.Dequeue();
            if (string.Equals(unit, toKey, StringComparison.OrdinalIgnoreCase)) return factor;
            if (!edges.TryGetValue(unit, out var next)) continue;
            foreach (var edge in next)
            {
                if (!seen.Add(edge.To)) continue;
                queue.Enqueue((edge.To, factor * edge.Factor));
            }
        }
        return null;
    }
}

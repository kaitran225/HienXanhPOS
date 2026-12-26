using System.Data.Common;
using POS.Core.Models;
using POS.Core.Services;

namespace POS.Data.Services;

/// <summary>Computes the quantity-weighted average cost of the latest 3 purchase lots per ingredient.</summary>
public static class IngredientCostAverager
{
    public static async Task ApplyAsync(DbConnection conn, IReadOnlyList<IngredientCatalogItem> list, CancellationToken cancellationToken)
    {
        if (list.Count == 0) return;
        var byId = list.ToDictionary(i => i.Id);
        var recentLots = new Dictionary<int, List<(string Unit, decimal Quantity, decimal TotalPrice, decimal UnitPrice)>>();
        await using (var cmd = conn.CreateTextCommand(
            "SELECT ingredient_id, COALESCE(unit, ''), COALESCE(quantity, 0), COALESCE(total_price, 0), COALESCE(unit_price, 0) " +
            "FROM ingredient_tracking WHERE ingredient_id IS NOT NULL AND COALESCE(quantity, 0) > 0 " +
            "ORDER BY ingredient_id, COALESCE(purchase_date, '') DESC, id DESC"))
        await using (var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var ingredientId = reader.GetInt32(0);
                if (!recentLots.TryGetValue(ingredientId, out var lots)) recentLots[ingredientId] = lots = new();
                if (lots.Count < 3)
                    lots.Add((reader.GetString(1), reader.GetDecimal(2), reader.GetDecimal(3), reader.GetDecimal(4)));
            }
        }
        foreach (var (ingredientId, lots) in recentLots)
        {
            if (!byId.TryGetValue(ingredientId, out var item)) continue;
            var baseUnit = StandardMeasurement.TryStandardize(item.Unit, out var standardized) ? standardized : item.Unit.Trim();
            if (baseUnit.Length == 0) continue;
            decimal totalQty = 0m, totalValue = 0m;
            var samples = 0;
            foreach (var lot in lots)
            {
                var lotUnit = StandardMeasurement.TryStandardize(lot.Unit, out var lotStandardized) ? lotStandardized : lot.Unit.Trim();
                if (lotUnit.Length == 0) continue;
                var factor = POS.Core.Services.RecipeCostCalculator.FindUnitFactor(lotUnit, baseUnit, item);
                if (factor is null or <= 0m) continue;
                var qtyInBase = lot.Quantity * factor.Value;
                if (qtyInBase <= 0m) continue;
                var value = lot.TotalPrice > 0m ? lot.TotalPrice : lot.UnitPrice > 0m ? lot.UnitPrice * lot.Quantity : 0m;
                totalQty += qtyInBase;
                totalValue += value;
                samples++;
            }
            if (samples > 0 && totalQty > 0m)
            {
                item.AverageUnitCost = Math.Round(totalValue / totalQty, 4, MidpointRounding.AwayFromZero);
                item.AverageCostUnit = baseUnit;
                item.AverageCostLotCount = samples;
            }
        }
    }
}

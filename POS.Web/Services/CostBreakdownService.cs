using POS.Web.Options;

namespace POS.Web.Services;

public sealed record CostBreakdown(
    decimal? IngredientCost,
    decimal SuppliesPerCup,
    decimal OperatingPerCup,
    decimal LaborPerCup,
    decimal? TotalCost,
    decimal? CostRatioPercent,
    decimal? Profit);

/// <summary>Full per-cup cost model from the cost template: ingredients + supplies + operating + labor.</summary>
public sealed class CostBreakdownService(CostConfigStore store)
{
    public CostOptions Options => store.Get();

    public decimal SuppliesPerCup
    {
        get
        {
            var options = Options;
            return (options.Supplies ?? new())
                .Where(s => s.PackQuantity > 0m)
                .Sum(s => s.PackPrice / s.PackQuantity * s.PerCup);
        }
    }

    public decimal MonthlyOperating => (Options.Operating ?? new()).Sum(o => o.MonthlyAmount);

    public decimal OperatingPerCup
    {
        get
        {
            var options = Options;
            return options.CupsPerDay > 0m ? MonthlyOperating / options.DaysPerMonth / options.CupsPerDay : 0m;
        }
    }

    public decimal LaborPerCup
    {
        get
        {
            var options = Options;
            return options.CupsPerDay > 0m ? options.DailyLabor / options.CupsPerDay : 0m;
        }
    }

    public CostBreakdown For(decimal? ingredientCost, decimal? sellPrice)
    {
        var other = SuppliesPerCup + OperatingPerCup + LaborPerCup;
        decimal? total = ingredientCost.HasValue ? ingredientCost.Value + other : null;
        decimal? ratio = total.HasValue && sellPrice is > 0m ? total.Value / sellPrice.Value * 100m : null;
        decimal? profit = total.HasValue && sellPrice.HasValue ? sellPrice.Value - total.Value : null;
        return new CostBreakdown(ingredientCost, SuppliesPerCup, OperatingPerCup, LaborPerCup, total, ratio, profit);
    }
}

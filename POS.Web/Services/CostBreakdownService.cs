using Microsoft.Extensions.Options;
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
public sealed class CostBreakdownService
{
    private readonly CostOptions _options;

    public CostBreakdownService(IOptions<CostOptions> options) => _options = options.Value;

    public CostOptions Options => _options;

    public decimal SuppliesPerCup => (_options.Supplies ?? new())
        .Where(s => s.PackQuantity > 0m)
        .Sum(s => s.PackPrice / s.PackQuantity * s.PerCup);

    public decimal MonthlyOperating => (_options.Operating ?? new()).Sum(o => o.MonthlyAmount);

    public decimal OperatingPerCup => _options.CupsPerDay > 0m
        ? MonthlyOperating / _options.DaysPerMonth / _options.CupsPerDay
        : 0m;

    public decimal LaborPerCup => _options.CupsPerDay > 0m ? _options.DailyLabor / _options.CupsPerDay : 0m;

    public CostBreakdown For(decimal? ingredientCost, decimal? sellPrice)
    {
        var other = SuppliesPerCup + OperatingPerCup + LaborPerCup;
        decimal? total = ingredientCost.HasValue ? ingredientCost.Value + other : null;
        decimal? ratio = total.HasValue && sellPrice is > 0m ? total.Value / sellPrice.Value * 100m : null;
        decimal? profit = total.HasValue && sellPrice.HasValue ? sellPrice.Value - total.Value : null;
        return new CostBreakdown(ingredientCost, SuppliesPerCup, OperatingPerCup, LaborPerCup, total, ratio, profit);
    }
}

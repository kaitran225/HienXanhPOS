using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Menu;
using POS.Web.Services;
using POS.Web.ViewModels;
namespace POS.Web.Pages.Settings;
public sealed class CostBreakdownModel(GetMenuCatalogHandler menuHandler, CostBreakdownService costBreakdown) : PageModel
{
    public sealed record CostRow(string Name, decimal SellPrice, decimal? IngredientCost, decimal Supplies, decimal Operating, decimal Labor, decimal? TotalCost, decimal? CostRatio, decimal? Profit);
    public IReadOnlyList<CostRow> CostRows { get; private set; } = Array.Empty<CostRow>();
    public IReadOnlyList<CostRow> PagedCostRows { get; private set; } = Array.Empty<CostRow>();
    public PagerModel Pager { get; private set; } = new();
    public Options.CostOptions CostSettings => costBreakdown.Options;
    public decimal SuppliesPerCup => costBreakdown.SuppliesPerCup;
    public decimal OperatingPerCup => costBreakdown.OperatingPerCup;
    public decimal LaborPerCup => costBreakdown.LaborPerCup;
    public async Task OnGetAsync(int costPage = 1, CancellationToken ct = default)
    {
        var menu = await menuHandler.HandleAsync(ct);
        if (menu.Value is null) return;
        CostRows = menu.Value.Products.Select(p =>
        {
            var b = costBreakdown.For(p.CostPrice is > 0m ? p.CostPrice : null, p.SellPrice);
            return new CostRow(p.Name, p.SellPrice, b.IngredientCost, b.SuppliesPerCup, b.OperatingPerCup, b.LaborPerCup, b.TotalCost, b.CostRatioPercent, b.Profit);
        }).Where(r => r.TotalCost.HasValue).ToList();
        var slice = PagerModel.Slice(CostRows, costPage, 12);
        PagedCostRows = slice.Items;
        Pager = new PagerModel { Page = slice.Page, PageSize = 12, TotalCount = slice.TotalCount, BaseUrl = "/costs/breakdown", ParamName = "costPage", Label = "Phân trang giá vốn mỗi ly" };
    }
}

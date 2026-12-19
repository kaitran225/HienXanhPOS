using System.Globalization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Web.Pages;

public sealed class IndexModel(
    ISalesReportService reportService,
    IBusinessClock clock,
    IMenuItemRepository items,
    IIngredientRepository ingredients) : PageModel
{
    public decimal TodayRevenue { get; private set; }
    public int TodayOrders { get; private set; }
    public SalesReportTopItem? TopItem { get; private set; }
    public int MenuCount { get; private set; }
    public int IngredientCount { get; private set; }
    public string TodayLabel { get; private set; } = string.Empty;

    public async Task OnGetAsync(CancellationToken ct)
    {
        var today = clock.BusinessToday();
        TodayLabel = today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        var report = await reportService.GetReportAsync(today.ToDateTime(TimeOnly.MinValue), today.ToDateTime(TimeOnly.MinValue), ct).ConfigureAwait(false);
        TodayRevenue = report.Summary.TotalRevenue;
        TodayOrders = report.Summary.OrderCount;
        TopItem = report.TopSelling.FirstOrDefault();
        MenuCount = (await items.GetAllAsync(ct).ConfigureAwait(false)).Count;
        IngredientCount = (await ingredients.GetIngredientCatalogAsync(ct).ConfigureAwait(false)).Count;
    }
}

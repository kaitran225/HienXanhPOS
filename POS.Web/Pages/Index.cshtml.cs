using System.Globalization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;
using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Web.Pages;

public sealed class IndexModel(
    ISalesReportService reportService,
    IBusinessClock clock,
    IMenuItemRepository items,
    IIngredientRepository ingredients,
    IMemoryCache cache) : PageModel
{
    private sealed record HomeStats(decimal Revenue, int Orders, string? TopItem, int MenuCount, int IngredientCount);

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
        var cacheKey = $"home-dashboard:{today:yyyyMMdd}";
        var stats = cache.Get<HomeStats>(cacheKey);
        if (stats is null)
        {
            // Run the report and the lightweight counts in parallel; counts use COUNT(*) so no image blobs are read.
            var reportTask = reportService.GetReportAsync(today.ToDateTime(TimeOnly.MinValue), today.ToDateTime(TimeOnly.MinValue), ct);
            var menuCountTask = items.CountAsync(ct);
            var ingredientCountTask = ingredients.CountAsync(ct);
            await Task.WhenAll(reportTask, menuCountTask, ingredientCountTask).ConfigureAwait(false);
            var report = await reportTask.ConfigureAwait(false);
            stats = new HomeStats(
                report.Summary.TotalRevenue,
                report.Summary.OrderCount,
                report.TopSelling.FirstOrDefault()?.Name,
                await menuCountTask.ConfigureAwait(false),
                await ingredientCountTask.ConfigureAwait(false));
            cache.Set(cacheKey, stats, TimeSpan.FromSeconds(20));
        }
        TodayRevenue = stats.Revenue;
        TodayOrders = stats.Orders;
        TopItem = stats.TopItem is null ? null : new SalesReportTopItem { Name = stats.TopItem };
        MenuCount = stats.MenuCount;
        IngredientCount = stats.IngredientCount;
    }
}

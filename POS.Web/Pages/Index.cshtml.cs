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
    IOrderRepository orders,
    IMemoryCache cache) : PageModel
{
    public sealed record RecentOrder(int Id, DateTime CreatedAt, decimal TotalPrice, string ServiceType, string KitchenStatus);
    private sealed record HomeStats(decimal Revenue, int Orders, string? TopItem, int MenuCount, int IngredientCount, int PreparingCount,
        IReadOnlyList<decimal> Hourly, IReadOnlyList<RecentOrder> Recent);

    public decimal TodayRevenue { get; private set; }
    public int TodayOrders { get; private set; }
    public SalesReportTopItem? TopItem { get; private set; }
    public int MenuCount { get; private set; }
    public int IngredientCount { get; private set; }
    public int PreparingCount { get; private set; }
    public IReadOnlyList<decimal> Hourly { get; private set; } = Array.Empty<decimal>();
    public IReadOnlyList<RecentOrder> RecentOrders { get; private set; } = Array.Empty<RecentOrder>();
    public string TodayLabel { get; private set; } = string.Empty;
    public string Range { get; private set; } = "today";
    public string RangeLabel => Range == "week" ? "7 ngày qua" : "Hôm nay";

    public async Task OnGetAsync(string? range, CancellationToken ct)
    {
        Range = string.Equals(range, "week", StringComparison.OrdinalIgnoreCase) ? "week" : "today";
        var today = clock.BusinessToday();
        TodayLabel = today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        var cacheKey = $"home-dashboard:{Range}:{today:yyyyMMdd}";
        var stats = cache.Get<HomeStats>(cacheKey);
        if (stats is null)
        {
            var from = Range == "week" ? today.AddDays(-6) : today;
            var reportTask = reportService.GetReportAsync(from.ToDateTime(TimeOnly.MinValue), today.ToDateTime(TimeOnly.MinValue), ct);
            var menuCountTask = items.CountAsync(ct);
            var ingredientCountTask = ingredients.CountAsync(ct);
            var ordersTask = orders.GetAllAsync(ct);
            await Task.WhenAll(reportTask, menuCountTask, ingredientCountTask, ordersTask).ConfigureAwait(false);
            var report = await reportTask.ConfigureAwait(false);
            var allOrders = await ordersTask.ConfigureAwait(false);
            var recent = allOrders
                .OrderByDescending(o => o.CreatedAt)
                .Take(5)
                .Select(o => new RecentOrder(o.Id, o.CreatedAt, o.TotalPrice, o.ServiceType ?? "Dine-in", o.KitchenStatus))
                .ToList();
            stats = new HomeStats(
                report.Summary.TotalRevenue,
                report.Summary.OrderCount,
                report.TopSelling.FirstOrDefault()?.Name,
                await menuCountTask.ConfigureAwait(false),
                await ingredientCountTask.ConfigureAwait(false),
                allOrders.Count(o => !string.Equals(o.KitchenStatus, "done", StringComparison.OrdinalIgnoreCase)),
                report.Hourly.Select(v => (decimal)v).ToList(),
                recent);
            cache.Set(cacheKey, stats, TimeSpan.FromSeconds(20));
        }
        TodayRevenue = stats.Revenue;
        TodayOrders = stats.Orders;
        TopItem = stats.TopItem is null ? null : new SalesReportTopItem { Name = stats.TopItem };
        MenuCount = stats.MenuCount;
        IngredientCount = stats.IngredientCount;
        PreparingCount = stats.PreparingCount;
        Hourly = stats.Hourly;
        RecentOrders = stats.Recent;
    }
}

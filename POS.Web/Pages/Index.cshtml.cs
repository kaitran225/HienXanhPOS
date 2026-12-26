using System.Globalization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Core.Contracts;
using POS.Core.Models;
using POS.Web.Options;
using POS.Web.Services;

namespace POS.Web.Pages;

public sealed class IndexModel(
    ISalesReportService reportService,
    IBusinessClock clock,
    IMenuItemRepository items,
    IIngredientRepository ingredients,
    IOrderRepository orders,
    IMemoryCache cache,
    CostBreakdownService costs,
    IWebHostEnvironment env,
    IOptions<MusicOptions> musicOptions) : PageModel
{
    public sealed record RecentOrder(int Id, DateTime CreatedAt, decimal TotalPrice, string ServiceType, string KitchenStatus);
    public sealed record ChartPoint(string Label, decimal Value);
    private sealed record HomeStats(decimal Revenue, int Orders, string? TopItem, decimal? PreviousRevenue,
        int MenuCount, int IngredientCount, int LowStockCount, int PreparingCount,
        IReadOnlyList<ChartPoint> ChartPoints, IReadOnlyList<RecentOrder> Recent);

    public decimal TodayRevenue { get; private set; }
    public int TodayOrders { get; private set; }
    public SalesReportTopItem? TopItem { get; private set; }
    public decimal? PreviousRevenue { get; private set; }
    public int MenuCount { get; private set; }
    public int IngredientCount { get; private set; }
    public int LowStockCount { get; private set; }
    public int PreparingCount { get; private set; }
    public IReadOnlyList<ChartPoint> ChartPoints { get; private set; } = Array.Empty<ChartPoint>();
    public IReadOnlyList<RecentOrder> RecentOrders { get; private set; } = Array.Empty<RecentOrder>();
    public string TodayLabel { get; private set; } = string.Empty;
    public decimal CostSuppliesPerCup { get; private set; }
    public decimal CostOperatingPerCup { get; private set; }
    public decimal CostLaborPerCup { get; private set; }
    public decimal CostExtraPerCup => CostSuppliesPerCup + CostOperatingPerCup + CostLaborPerCup;
    public bool HasMusic { get; private set; }
    public string Range { get; private set; } = "today";
    public string RangeLabel => Range == "week" ? "7 ngày qua" : "Hôm nay";
    public string ChartCaption => Range == "week" ? "Doanh thu theo ngày" : "Doanh thu theo giờ";

    public string ComparisonText
    {
        get
        {
            if (PreviousRevenue is null or <= 0)
                return TodayRevenue > 0 ? "Kỳ trước chưa có doanh thu" : "Chưa có doanh thu";
            var pct = (TodayRevenue - PreviousRevenue.Value) / PreviousRevenue.Value * 100m;
            var sign = pct >= 0 ? "+" : "";
            var vs = Range == "week" ? "tuần trước" : "hôm qua";
            return $"{sign}{pct.ToString("0.0", CultureInfo.InvariantCulture)}% so với {vs}";
        }
    }

    public async Task OnGetAsync(string? range, CancellationToken ct)
    {
        Range = string.Equals(range, "week", StringComparison.OrdinalIgnoreCase) ? "week" : "today";
        var today = clock.BusinessToday();
        TodayLabel = today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        CostSuppliesPerCup = costs.SuppliesPerCup;
        CostOperatingPerCup = costs.OperatingPerCup;
        CostLaborPerCup = costs.LaborPerCup;
        HasMusic = MusicLibrary.List(env, musicOptions.Value).Count > 0;
        var cacheKey = $"home-dashboard:v2:{Range}:{today:yyyyMMdd}";
        var stats = cache.Get<HomeStats>(cacheKey);
        if (stats is null)
        {
            var from = Range == "week" ? today.AddDays(-6) : today;
            var prevTo = Range == "week" ? today.AddDays(-7) : today.AddDays(-1);
            var prevFrom = Range == "week" ? today.AddDays(-13) : today.AddDays(-1);
            var reportTask = reportService.GetReportAsync(from.ToDateTime(TimeOnly.MinValue), today.ToDateTime(TimeOnly.MinValue), ct);
            var prevReportTask = reportService.GetReportAsync(prevFrom.ToDateTime(TimeOnly.MinValue), prevTo.ToDateTime(TimeOnly.MinValue), ct);
            var menuCountTask = items.CountAsync(ct);
            var ingredientCountTask = ingredients.CountAsync(ct);
            var lowStockTask = ingredients.CountLowStockAsync(today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), ct);
            var ordersTask = orders.GetAllAsync(ct);
            await Task.WhenAll(reportTask, prevReportTask, menuCountTask, ingredientCountTask, lowStockTask, ordersTask).ConfigureAwait(false);
            var report = await reportTask.ConfigureAwait(false);
            var prevReport = await prevReportTask.ConfigureAwait(false);
            var allOrders = await ordersTask.ConfigureAwait(false);
            var recent = allOrders.OrderByDescending(o => o.CreatedAt).Take(5)
                .Select(o => new RecentOrder(o.Id, o.CreatedAt, o.TotalPrice, o.ServiceType ?? "Dine-in", o.KitchenStatus)).ToList();
            var chart = Range == "week"
                ? BuildWeeklyChart(allOrders, today)
                : report.Hourly.Select((v, i) => new ChartPoint($"{i}:00", (decimal)v)).ToList();
            stats = new HomeStats(
                report.Summary.TotalRevenue,
                report.Summary.OrderCount,
                report.TopSelling.FirstOrDefault()?.Name,
                prevReport.Summary.TotalRevenue,
                await menuCountTask.ConfigureAwait(false),
                await ingredientCountTask.ConfigureAwait(false),
                await lowStockTask.ConfigureAwait(false),
                allOrders.Count(o => !string.Equals(o.KitchenStatus, "done", StringComparison.OrdinalIgnoreCase)),
                chart,
                recent);
            cache.Set(cacheKey, stats, TimeSpan.FromSeconds(20));
        }
        TodayRevenue = stats.Revenue;
        TodayOrders = stats.Orders;
        TopItem = stats.TopItem is null ? null : new SalesReportTopItem { Name = stats.TopItem };
        PreviousRevenue = stats.PreviousRevenue;
        MenuCount = stats.MenuCount;
        IngredientCount = stats.IngredientCount;
        LowStockCount = stats.LowStockCount;
        PreparingCount = stats.PreparingCount;
        ChartPoints = stats.ChartPoints;
        RecentOrders = stats.Recent;
    }

    private List<ChartPoint> BuildWeeklyChart(IReadOnlyList<Order> allOrders, DateOnly today)
    {
        var totals = new Dictionary<DateOnly, decimal>();
        for (var i = 6; i >= 0; i--) totals[today.AddDays(-i)] = 0m;
        foreach (var order in allOrders)
        {
            var utc = DateTime.SpecifyKind(order.CreatedAt, DateTimeKind.Utc);
            var local = TimeZoneInfo.ConvertTimeFromUtc(utc, clock.TimeZone);
            var date = DateOnly.FromDateTime(local);
            if (totals.ContainsKey(date)) totals[date] += order.TotalPrice;
        }
        return totals.OrderBy(p => p.Key).Select(p => new ChartPoint(p.Key.ToString("dd/MM", CultureInfo.InvariantCulture), p.Value)).ToList();
    }
}

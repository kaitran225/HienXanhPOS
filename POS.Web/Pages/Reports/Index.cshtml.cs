using System.Globalization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Application.Features.Menu;
using POS.Core.Contracts;
using POS.Web.Services;
using POS.Web.ViewModels.Reports;

namespace POS.Web.Pages.Reports;

public sealed class IndexModel(ISalesReportService reportService, IBusinessClock clock, GetMenuCatalogHandler menuHandler, CostBreakdownService costBreakdown) : PageModel
{
    public ReportsPageViewModel View { get; private set; } = new();

    public async Task OnGetAsync(string? range, string? from, string? to, CancellationToken ct)
    {
        var today = clock.BusinessToday();
        var selectedRange = string.IsNullOrWhiteSpace(range) ? "today" : range.Trim().ToLowerInvariant();
        DateOnly fromDate;
        DateOnly toDate;
        if (selectedRange == "custom" && DateOnly.TryParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f) &&
            DateOnly.TryParseExact(to, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
        {
            if (t < f) (f, t) = (t, f);
            fromDate = f; toDate = t;
        }
        else
        {
            selectedRange = selectedRange is "week" or "month" ? selectedRange : "today";
            fromDate = selectedRange == "week" ? today.AddDays(-6) : selectedRange == "month" ? today.AddDays(-29) : today;
            toDate = today;
        }
        var report = await reportService.GetReportAsync(fromDate.ToDateTime(TimeOnly.MinValue), toDate.ToDateTime(TimeOnly.MinValue), ct);
        var estimatedCost = 0m;
        var missingCost = 0;
        var menu = await menuHandler.HandleAsync(ct);
        var products = (menu.Value?.Products ?? Array.Empty<POS.Core.Models.MenuItem>())
            .GroupBy(p => p.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        foreach (var item in report.Items)
        {
            if (!products.TryGetValue(item.Name.Trim(), out var product))
            {
                missingCost++;
                continue;
            }
            var breakdown = costBreakdown.For(product.CostPrice is > 0m ? product.CostPrice : null, product.SellPrice);
            if (breakdown.TotalCost.HasValue) estimatedCost += item.Quantity * breakdown.TotalCost.Value;
            else missingCost++;
        }
        var profit = report.Summary.TotalRevenue - estimatedCost;
        View = new ReportsPageViewModel
        {
            Report = report,
            Range = selectedRange,
            From = fromDate.ToString("yyyy-MM-dd"),
            To = toDate.ToString("yyyy-MM-dd"),
            EstimatedCost = estimatedCost,
            EstimatedProfit = profit,
            ProfitMarginPercent = report.Summary.TotalRevenue > 0 ? profit / report.Summary.TotalRevenue * 100m : null,
            CostRatioPercent = report.Summary.TotalRevenue > 0 ? estimatedCost / report.Summary.TotalRevenue * 100m : null,
            MissingCostItems = missingCost
        };
    }
}

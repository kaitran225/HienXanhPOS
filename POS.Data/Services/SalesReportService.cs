using POS.Application.Abstractions.Persistence;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Data.Services;

/// <summary>
/// Single shared aggregation for dashboard + reports.
/// POS orders are authoritative for POS sales; daily_sales is a separate manual ledger
/// (not auto-created from orders), and finance_entries is a separate cash ledger.
/// </summary>
public sealed class SalesReportService : ISalesReportService
{
    private readonly IAnalyticsRepository _analytics;
    private readonly ISalesLogRepository _salesLog;
    private readonly IFinanceRepository _finance;

    public SalesReportService(IAnalyticsRepository analytics, ISalesLogRepository salesLog, IFinanceRepository finance)
    {
        _analytics = analytics;
        _salesLog = salesLog;
        _finance = finance;
    }

    public async Task<SalesReportResult> GetReportAsync(DateTime fromDate, DateTime toDate, CancellationToken cancellationToken = default)
    {
        if (toDate < fromDate) (fromDate, toDate) = (toDate, fromDate);
        var fromStr = fromDate.ToString("yyyy-MM-dd");
        var toStr = toDate.ToString("yyyy-MM-dd");
        var (fromUtc, toUtc) = LocalRangeUtc(fromDate, toDate);
        var summary = await _analytics.GetSalesSummaryAsync(fromUtc, toUtc, cancellationToken).ConfigureAwait(false);
        var topPos = await _analytics.GetTopSellingAsync(fromUtc, toUtc, 50, cancellationToken).ConfigureAwait(false);
        var hourly = await _analytics.GetSalesByHourAsync(fromDate.Date, toDate.Date, cancellationToken).ConfigureAwait(false);
        var salesLog = await _salesLog.GetDailySalesAsync(fromStr, toStr, cancellationToken).ConfigureAwait(false);
        var finance = await _finance.GetFinanceAsync(fromStr, toStr, cancellationToken).ConfigureAwait(false);

        var countedSalesLog = salesLog.Where(e => e.CountsInReport()).ToList();
        var salesLogExcludedCount = salesLog.Count - countedSalesLog.Count;
        var salesLogAutoExcludedCount = salesLog.Count(e => !e.CountsInReport() && e.ReportMode == "auto");
        var salesLogRevenue = countedSalesLog.Sum(e => e.Quantity * e.UnitPrice);
        var salesLogCount = countedSalesLog.Count;
        var totalRevenue = summary.TotalRevenue + salesLogRevenue;
        var averageTicket = summary.OrderCount > 0
            ? summary.AverageTicket
            : salesLogCount > 0 ? salesLogRevenue / salesLogCount : 0m;
        var averageBasis = summary.OrderCount > 0 ? "order" : salesLogCount > 0 ? "saleslog" : "none";

        var topMap = new Dictionary<string, (string Name, decimal Revenue)>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in topPos)
        {
            if (kv.Key is not { Length: > 0 }) continue;
            topMap[kv.Key] = (kv.Key, Convert.ToDecimal(kv.Value));
        }
        foreach (var entry in countedSalesLog)
        {
            var name = (entry.ItemName ?? "").Trim();
            if (name.Length == 0) continue;
            var revenue = entry.Quantity * entry.UnitPrice;
            topMap[name] = topMap.TryGetValue(name, out var existing)
                ? (existing.Name, existing.Revenue + revenue)
                : (name, revenue);
        }

        return new SalesReportResult
        {
            From = fromStr,
            To = toStr,
            Summary = new SalesReportSummary
            {
                TotalRevenue = totalRevenue,
                PosRevenue = summary.TotalRevenue,
                SalesLogRevenue = salesLogRevenue,
                OrderCount = summary.OrderCount,
                SalesLogCount = salesLogCount,
                AverageTicket = averageTicket,
                AverageBasis = averageBasis,
                SalesLogExcludedCount = salesLogExcludedCount,
                SalesLogAutoExcludedCount = salesLogAutoExcludedCount
            },
            TopSelling = topMap.Values
                .OrderByDescending(x => x.Revenue)
                .Take(10)
                .Select(x => new SalesReportTopItem { Name = x.Name, Revenue = x.Revenue })
                .ToList(),
            Hourly = hourly.ToList(),
            Finance = new FinanceSummary
            {
                Income = finance.Sum(e => e.Income),
                Expense = finance.Sum(e => e.Expense),
                Count = finance.Count,
                Balance = finance.Sum(e => e.Income) - finance.Sum(e => e.Expense)
            }
        };
    }

    private static (DateTime FromUtc, DateTime ToUtc) LocalRangeUtc(DateTime fromDate, DateTime toDate)
    {
        var fromLocal = DateTime.SpecifyKind(fromDate.Date, DateTimeKind.Local);
        var toLocal = DateTime.SpecifyKind(toDate.Date.AddDays(1), DateTimeKind.Local);
        var fromUtc = TimeZoneInfo.ConvertTimeToUtc(fromLocal, TimeZoneInfo.Local);
        var toUtc = TimeZoneInfo.ConvertTimeToUtc(toLocal, TimeZoneInfo.Local).AddSeconds(-1);
        return (fromUtc, toUtc);
    }
}

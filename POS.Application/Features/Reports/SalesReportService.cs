using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Core.Contracts;
using POS.Core.Models;
namespace POS.Application.Features.Reports;
/// <summary>
/// Single shared aggregation for dashboard + reports.
/// POS orders are authoritative for POS sales; daily_sales is a separate manual ledger
/// (counted in reports unless explicitly excluded), and finance_entries is a separate cash ledger.
/// </summary>
public sealed class SalesReportService : ISalesReportService
{
    private readonly IAnalyticsRepository _analytics;
    private readonly ISalesLogRepository _salesLog;
    private readonly IFinanceRepository _finance;
    private readonly IMenuItemRepository _menuItems;
    private readonly ICategoryRepository _categories;
    private readonly IBusinessClock _clock;
    public SalesReportService(IAnalyticsRepository analytics, ISalesLogRepository salesLog, IFinanceRepository finance,
        IMenuItemRepository menuItems, ICategoryRepository categories, IBusinessClock clock)
    {
        _analytics = analytics;
        _salesLog = salesLog;
        _finance = finance;
        _menuItems = menuItems;
        _categories = categories;
        _clock = clock;
    }
    public async Task<SalesReportResult> GetReportAsync(DateTime fromDate, DateTime toDate, CancellationToken cancellationToken = default)
    {
        if (toDate < fromDate) (fromDate, toDate) = (toDate, fromDate);
        fromDate = fromDate.Date;
        toDate = toDate.Date;
        var fromStr = fromDate.ToString("yyyy-MM-dd");
        var toStr = toDate.ToString("yyyy-MM-dd");
        var (fromUtc, toUtcExclusive) = _clock.LocalDateRangeToUtc(DateOnly.FromDateTime(fromDate), DateOnly.FromDateTime(toDate));
        var toUtc = toUtcExclusive.AddSeconds(-1);
        var summary = await _analytics.GetSalesSummaryAsync(fromUtc, toUtc, cancellationToken).ConfigureAwait(false);
        var posItems = await _analytics.GetItemSalesAsync(fromUtc, toUtc, cancellationToken).ConfigureAwait(false);
        var hourly = await _analytics.GetSalesByHourAsync(fromDate, toDate, cancellationToken).ConfigureAwait(false);
        var payments = await _analytics.GetPaymentMethodBreakdownAsync(fromUtc, toUtc, cancellationToken).ConfigureAwait(false);
        var serviceTypes = await _analytics.GetServiceTypeBreakdownAsync(fromUtc, toUtc, cancellationToken).ConfigureAwait(false);
        var dailyPos = await _analytics.GetDailyPosSalesAsync(fromDate, toDate, cancellationToken).ConfigureAwait(false);
        var salesLog = await _salesLog.GetDailySalesAsync(fromStr, toStr, cancellationToken).ConfigureAwait(false);
        var finance = await _finance.GetFinanceAsync(fromStr, toStr, cancellationToken).ConfigureAwait(false);
        var menu = await _menuItems.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var categories = await _categories.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var categoryNames = categories.GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.First().Name);
        var itemCategory = menu
            .GroupBy(m => m.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => categoryNames.GetValueOrDefault(g.First().CategoryId) ?? "Khác", StringComparer.OrdinalIgnoreCase);

        var countedSalesLog = salesLog.Where(e => e.CountsInReport()).ToList();
        var salesLogExcludedCount = salesLog.Count - countedSalesLog.Count;
        var salesLogAutoExcludedCount = salesLog.Count(e => !e.CountsInReport() && e.ReportMode == "auto");
        var salesLogRevenue = countedSalesLog.Sum(e => e.Quantity * e.UnitPrice);
        var salesLogCount = countedSalesLog.Count;
        var salesLogQuantity = countedSalesLog.Sum(e => e.Quantity);
        var totalRevenue = summary.TotalRevenue + salesLogRevenue;
        var averageTicket = summary.OrderCount > 0
            ? summary.AverageTicket
            : salesLogCount > 0 ? salesLogRevenue / salesLogCount : 0m;
        var averageBasis = summary.OrderCount > 0 ? "order" : salesLogCount > 0 ? "saleslog" : "none";

        var itemMap = new Dictionary<string, SalesReportItem>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in posItems)
        {
            var name = (item.Name ?? string.Empty).Trim();
            if (name.Length == 0) continue;
            itemMap[name] = new SalesReportItem { Name = name, Quantity = item.Quantity, Revenue = item.Revenue };
        }
        foreach (var entry in countedSalesLog)
        {
            var name = (entry.ItemName ?? string.Empty).Trim();
            if (name.Length == 0) continue;
            var revenue = entry.Quantity * entry.UnitPrice;
            var lineCost = entry.LineCost;
            if (itemMap.TryGetValue(name, out var existing))
            {
                existing.Quantity += entry.Quantity;
                existing.Revenue += revenue;
                existing.ManualQuantity += entry.Quantity;
                if (lineCost.HasValue) existing.ManualRawCost = (existing.ManualRawCost ?? 0m) + lineCost.Value;
                else existing.ManualMissingQuantity += entry.Quantity;
            }
            else
            {
                itemMap[name] = new SalesReportItem
                {
                    Name = name,
                    Quantity = entry.Quantity,
                    Revenue = revenue,
                    ManualQuantity = entry.Quantity,
                    ManualRawCost = lineCost,
                    ManualMissingQuantity = lineCost.HasValue ? 0m : entry.Quantity
                };
            }
        }
        var items = itemMap.Values.OrderByDescending(x => x.Revenue).ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToList();
        var categoryMap = new Dictionary<string, SalesReportCategory>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            if (!itemCategory.TryGetValue(item.Name, out var categoryName) || string.IsNullOrWhiteSpace(categoryName)) categoryName = "Khác";
            if (!categoryMap.TryGetValue(categoryName, out var row))
                categoryMap[categoryName] = row = new SalesReportCategory { Name = categoryName };
            row.Quantity += item.Quantity;
            row.Revenue += item.Revenue;
        }

        var financeIncome = finance.Where(e => !string.Equals(e.EntryKind, "capital", StringComparison.OrdinalIgnoreCase)).Sum(e => e.Income);
        var financeCapital = finance.Where(e => string.Equals(e.EntryKind, "capital", StringComparison.OrdinalIgnoreCase)).Sum(e => e.Income);
        var financeExpense = finance.Sum(e => e.Expense);
        // Sales revenue (POS orders + counted manual sales-log lines) is operating income for the period,
        // alongside manually recorded non-capital income entries. Owner capital is shown separately.
        var totalIncome = financeIncome + totalRevenue;
        var dailySalesLog = countedSalesLog
            .GroupBy(e => e.SaleDate)
            .ToDictionary(g => g.Key, g => new { Revenue = g.Sum(e => e.Quantity * e.UnitPrice) });
        var dailyPosMap = dailyPos.GroupBy(d => d.Date).ToDictionary(g => g.Key, g => g.First());
        var daily = new List<SalesDailyRevenue>();
        for (var day = fromDate; day <= toDate; day = day.AddDays(1))
        {
            var key = day.ToString("yyyy-MM-dd");
            var pos = dailyPosMap.GetValueOrDefault(key);
            daily.Add(new SalesDailyRevenue
            {
                Date = key,
                PosRevenue = pos?.PosRevenue ?? 0m,
                Orders = pos?.Orders ?? 0,
                SalesLogRevenue = dailySalesLog.TryGetValue(key, out var log) ? log.Revenue : 0m
            });
        }

        var posQuantity = posItems.Sum(i => i.Quantity);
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
                TotalQuantity = (int)Math.Round(posQuantity + salesLogQuantity),
                PosQuantity = (int)Math.Round(posQuantity),
                SalesLogQuantity = (int)salesLogQuantity,
                AverageTicket = averageTicket,
                AverageBasis = averageBasis,
                SalesLogExcludedCount = salesLogExcludedCount,
                SalesLogAutoExcludedCount = salesLogAutoExcludedCount
            },
            TopSelling = items.Take(10).Select(x => new SalesReportTopItem
            {
                Name = x.Name,
                Quantity = (int)Math.Round(x.Quantity),
                Revenue = x.Revenue
            }).ToList(),
            Items = items,
            PaymentMethods = payments.Select(p => new SalesReportBreakdown
            {
                Name = FormatPayment(p.Name),
                Count = p.Count,
                Revenue = p.Revenue
            }).OrderByDescending(p => p.Revenue).ToList(),
            ServiceTypes = serviceTypes.Select(s => new SalesReportBreakdown
            {
                Name = FormatServiceType(s.Name),
                Count = s.Count,
                Revenue = s.Revenue
            }).OrderByDescending(s => s.Revenue).ToList(),
            Categories = categoryMap.Values.OrderByDescending(c => c.Revenue).ToList(),
            Daily = daily,
            Hourly = hourly.ToList(),
            Finance = new FinanceSummary
            {
                Income = totalIncome,
                Capital = financeCapital,
                Expense = financeExpense,
                Count = finance.Count,
                Balance = totalIncome + financeCapital - financeExpense
            }
        };
    }

    private static string FormatPayment(string? name) => (name ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "cash" => "Tiền mặt",
        "transfer" or "bank" or "banktransfer" => "Chuyển khoản",
        "card" => "Thẻ",
        "momo" or "zalopay" or "wallet" => "Ví điện tử",
        "" => "Khác",
        _ => name!.Trim()
    };

    private static string FormatServiceType(string? name) => (name ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "dine-in" or "dinein" or "tại quán" => "Tại quán",
        "takeaway" or "take-away" or "mang đi" => "Mang đi",
        "delivery" or "giao hàng" => "Giao hàng",
        "" => "Khác",
        _ => name!.Trim()
    };
}

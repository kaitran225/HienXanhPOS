using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Application.Features.Menu;
using POS.Core.Contracts;
using POS.Web.Services;
using POS.Web.ViewModels.Reports;

namespace POS.Web.Pages.Reports;

public sealed class IndexModel(
    ISalesReportService reportService,
    IBusinessClock clock,
    GetMenuCatalogHandler menuHandler,
    CostBreakdownService costBreakdown,
    IOrderRepository ordersRepo,
    IRefundRepository refundsRepo) : PageModel
{
    public sealed record VatRow(int OrderId, DateTime LocalTime, string PaymentMethod, decimal Subtotal, decimal Discount, decimal Tax, decimal Total, decimal Refunded, decimal NetTotal, decimal NetTax);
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
        var vatRows = await BuildVatRowsAsync(fromDate, toDate, ct);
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
            MissingCostItems = missingCost,
            VatCollected = vatRows.Sum(x => x.NetTax),
            VatNetSales = vatRows.Sum(x => x.NetTotal),
            VatOrderCount = vatRows.Count
        };
    }
    public async Task<IActionResult> OnGetVatExportAsync(string? from, string? to, CancellationToken ct)
    {
        var today = clock.BusinessToday();
        var fromDate = DateOnly.TryParseExact(from ?? string.Empty, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f) ? f : today;
        var toDate = DateOnly.TryParseExact(to ?? string.Empty, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : today;
        if (toDate < fromDate) (fromDate, toDate) = (toDate, fromDate);
        var rows = await BuildVatRowsAsync(fromDate, toDate, ct);
        var sb = new StringBuilder();
        sb.AppendLine("Mã đơn,Thời gian,Phương thức,Tạm tính,Giảm giá,Thuế GTGT,Tổng thanh toán,Đã hoàn,Doanh thu thuần,VAT thuần");
        foreach (var row in rows)
        {
            sb.AppendLine(string.Join(",", new[]
            {
                row.OrderId.ToString(CultureInfo.InvariantCulture), Quote(row.LocalTime.ToString("yyyy-MM-dd HH:mm")),
                Quote(row.PaymentMethod), N(row.Subtotal), N(row.Discount), N(row.Tax), N(row.Total), N(row.Refunded), N(row.NetTotal), N(row.NetTax)
            }));
        }
        sb.AppendLine(string.Join(",", new[]
        {
            Quote("TỔNG"), Quote($"{fromDate:yyyy-MM-dd} → {toDate:yyyy-MM-dd}"), Quote(""), N(rows.Sum(x => x.Subtotal)),
            N(rows.Sum(x => x.Discount)), N(rows.Sum(x => x.Tax)), N(rows.Sum(x => x.Total)), N(rows.Sum(x => x.Refunded)),
            N(rows.Sum(x => x.NetTotal)), N(rows.Sum(x => x.NetTax))
        }));
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"vat-{fromDate:yyyyMMdd}-{toDate:yyyyMMdd}.csv");
    }
    private async Task<List<VatRow>> BuildVatRowsAsync(DateOnly fromDate, DateOnly toDate, CancellationToken ct)
    {
        var rows = new List<VatRow>();
        var refundedByOrder = (await refundsRepo.GetAllAsync(ct).ConfigureAwait(false)).GroupBy(r => r.OrderId).ToDictionary(g => g.Key, g => g.Sum(r => r.Amount));
        foreach (var order in await ordersRepo.GetAllAsync(ct).ConfigureAwait(false))
        {
            var local = POS.Core.Services.BusinessTime.FromUtc(order.CreatedAt, clock.TimeZone);
            var day = DateOnly.FromDateTime(local);
            if (day < fromDate || day > toDate) continue;
            var refunded = refundedByOrder.GetValueOrDefault(order.Id);
            var netTotal = Math.Max(0m, order.TotalPrice - refunded);
            var netTax = order.TotalPrice > 0m ? Math.Round(order.TaxAmount * netTotal / order.TotalPrice, 0, MidpointRounding.AwayFromZero) : 0m;
            rows.Add(new VatRow(order.Id, local, order.PaymentMethod ?? "Cash", order.Subtotal, order.DiscountAmount, order.TaxAmount, order.TotalPrice, refunded, netTotal, netTax));
        }
        return rows.OrderBy(r => r.LocalTime).ThenBy(r => r.OrderId).ToList();
    }
    private static string N(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    private static string Quote(string? value) => "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
}

using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Application.Features.Menu;
using POS.Core.Contracts;
using POS.Web.Services;
using POS.Web.ViewModels;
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
    public IReadOnlyList<ReportsPageViewModel.ItemRow> PagedItemRows { get; private set; } = Array.Empty<ReportsPageViewModel.ItemRow>();
    public PagerModel ItemPager { get; private set; } = new();

    public async Task OnGetAsync(string? range, string? from, string? to, int itemPage = 1, CancellationToken ct = default)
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
            var monthStart = new DateOnly(today.Year, today.Month, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);
            var lastMonthStart = monthStart.AddMonths(-1);
            var lastMonthEnd = monthStart.AddDays(-1);
            var weekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            switch (selectedRange)
            {
                case "yesterday": fromDate = today.AddDays(-1); toDate = fromDate; break;
                case "week": fromDate = today.AddDays(-6); toDate = today; break;
                case "thisweek": fromDate = weekStart; toDate = weekStart.AddDays(6); break;
                case "month": fromDate = today.AddDays(-29); toDate = today; break;
                case "thismonth": fromDate = monthStart; toDate = monthEnd; break;
                case "lastmonth": fromDate = lastMonthStart; toDate = lastMonthEnd; break;
                case "year": fromDate = new DateOnly(today.Year, 1, 1); toDate = new DateOnly(today.Year, 12, 31); break;
                case "all": fromDate = new DateOnly(2000, 1, 1); toDate = today; break;
                default: selectedRange = "today"; fromDate = today; toDate = today; break;
            }
        }
        var report = await reportService.GetReportAsync(fromDate.ToDateTime(TimeOnly.MinValue), toDate.ToDateTime(TimeOnly.MinValue), ct);
        var itemRows = await BuildItemRowsAsync(report.Items, ct).ConfigureAwait(false);
        var itemSlice = PagerModel.Slice(itemRows, itemPage, 10);
        PagedItemRows = itemSlice.Items;
        ItemPager = new PagerModel { Page = itemSlice.Page, PageSize = 10, TotalCount = itemSlice.TotalCount, BaseUrl = $"/reports?range={selectedRange}&from={fromDate:yyyy-MM-dd}&to={toDate:yyyy-MM-dd}", ParamName = "itemPage", Label = "Phân trang chi tiết món" };
        var estimatedCost = itemRows.Where(r => r.Cost.HasValue).Sum(r => r.Cost!.Value);
        var missingCost = itemRows.Count(r => !r.Cost.HasValue);
        var profit = report.Summary.TotalRevenue - estimatedCost;
        var overheadPerCup = costBreakdown.SuppliesPerCup + costBreakdown.OperatingPerCup + costBreakdown.LaborPerCup;
        var overheadCost = itemRows.Sum(r => r.OverheadCost);
        var netProfit = report.Summary.TotalRevenue - estimatedCost - overheadCost;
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
            OverheadPerCup = overheadPerCup,
            OverheadCost = overheadCost,
            NetProfit = netProfit,
            NetProfitMarginPercent = report.Summary.TotalRevenue > 0 ? netProfit / report.Summary.TotalRevenue * 100m : null,
            CostRatioPercent = report.Summary.TotalRevenue > 0 ? estimatedCost / report.Summary.TotalRevenue * 100m : null,
            MissingCostItems = missingCost,
            VatCollected = vatRows.Sum(x => x.NetTax),
            VatNetSales = vatRows.Sum(x => x.NetTotal),
            VatOrderCount = vatRows.Count,
            ItemRows = itemRows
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
    private async Task<IReadOnlyList<ReportsPageViewModel.ItemRow>> BuildItemRowsAsync(IReadOnlyList<POS.Core.Models.SalesReportItem> items, CancellationToken ct)
    {
        var menu = await menuHandler.HandleAsync(ct).ConfigureAwait(false);
        var products = (menu.Value?.Products ?? Array.Empty<POS.Core.Models.MenuItem>())
            .GroupBy(p => p.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var rows = new List<ReportsPageViewModel.ItemRow>();
        foreach (var item in items)
        {
            var posQuantity = Math.Max(0m, item.Quantity - item.ManualQuantity);
            decimal? posUnitCost = null;
            if (products.TryGetValue(item.Name.Trim(), out var product) && product.CostPrice is > 0m)
                posUnitCost = product.CostPrice.Value;
            decimal totalCost = 0m;
            var complete = true;
            if (posQuantity > 0m)
            {
                if (posUnitCost.HasValue) totalCost += posUnitCost.Value * posQuantity;
                else complete = false;
            }
            if (item.ManualQuantity > 0m)
            {
                if (item.ManualRawCost.HasValue) totalCost += item.ManualRawCost.Value;
                if (item.ManualMissingQuantity > 0m)
                {
                    if (posUnitCost.HasValue) totalCost += posUnitCost.Value * item.ManualMissingQuantity;
                    else complete = false;
                }
            }
            decimal? unitCost = complete && item.Quantity > 0m ? totalCost / item.Quantity : null;
            var cost = complete ? totalCost : (decimal?)null;
            var profit = cost.HasValue ? item.Revenue - cost.Value : (decimal?)null;
            var overheadPerCup = costBreakdown.SuppliesPerCup + costBreakdown.OperatingPerCup + costBreakdown.LaborPerCup;
            var overheadCost = overheadPerCup * item.Quantity;
            var netProfit = profit.HasValue ? profit.Value - overheadCost : (decimal?)null;
            rows.Add(new ReportsPageViewModel.ItemRow(item.Name, (int)Math.Round(item.Quantity), item.Revenue, unitCost, cost, profit,
                profit.HasValue && item.Revenue > 0 ? profit.Value / item.Revenue * 100m : null,
                overheadPerCup, overheadCost, netProfit,
                netProfit.HasValue && item.Revenue > 0m ? netProfit.Value / item.Revenue * 100m : null));
        }
        return rows;
    }
    public async Task<IActionResult> OnGetExportCsvAsync(string? from, string? to, CancellationToken ct)
    {
        var today = clock.BusinessToday();
        var fromDate = DateOnly.TryParseExact(from ?? string.Empty, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f) ? f : today;
        var toDate = DateOnly.TryParseExact(to ?? string.Empty, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : today;
        if (toDate < fromDate) (fromDate, toDate) = (toDate, fromDate);
        var report = await reportService.GetReportAsync(fromDate.ToDateTime(TimeOnly.MinValue), toDate.ToDateTime(TimeOnly.MinValue), ct).ConfigureAwait(false);
        var items = await BuildItemRowsAsync(report.Items, ct).ConfigureAwait(false);
        var vat = await BuildVatRowsAsync(fromDate, toDate, ct).ConfigureAwait(false);
        var sb = new StringBuilder();
        void Row(params string?[] cells) => sb.AppendLine(string.Join(",", cells.Select(c => Csv(c ?? string.Empty))));
        Row("BÁO CÁO KINH DOANH HIÊN XANH");
        Row("Từ ngày", fromDate.ToString("yyyy-MM-dd"), "Đến ngày", toDate.ToString("yyyy-MM-dd"));
        Row();
        Row("TỔNG QUAN"); Row("Chỉ tiêu", "Giá trị");
        Row("Doanh thu POS", Num(report.Summary.PosRevenue)); Row("Doanh thu sổ tay", Num(report.Summary.SalesLogRevenue));
        Row("Tổng doanh thu", Num(report.Summary.TotalRevenue)); Row("Số đơn POS", report.Summary.OrderCount.ToString(CultureInfo.InvariantCulture));
        Row("Số dòng sổ tay", report.Summary.SalesLogCount.ToString(CultureInfo.InvariantCulture));
        Row("Tổng ly", report.Summary.TotalQuantity.ToString(CultureInfo.InvariantCulture));
        Row("Giá vốn nguyên liệu", items.Where(x => x.Cost.HasValue).Sum(x => x.Cost!.Value).ToString("0.##", CultureInfo.InvariantCulture));
        Row("Lãi gộp", (report.Summary.TotalRevenue - items.Where(x => x.Cost.HasValue).Sum(x => x.Cost!.Value)).ToString("0.##", CultureInfo.InvariantCulture));
        Row("Chi phí vận hành & nhân công", items.Sum(x => x.OverheadCost).ToString("0.##", CultureInfo.InvariantCulture));
        Row("Lợi nhuận sau vận hành & nhân công", (report.Summary.TotalRevenue - items.Where(x => x.Cost.HasValue).Sum(x => x.Cost!.Value) - items.Sum(x => x.OverheadCost)).ToString("0.##", CultureInfo.InvariantCulture));
        Row("VAT thu được", vat.Sum(x => x.NetTax).ToString("0.##", CultureInfo.InvariantCulture));
        Row(); Row("DOANH THU THEO NGÀY"); Row("Ngày", "POS", "Sổ tay", "Tổng");
        foreach (var d in report.Daily) Row(d.Date, Num(d.PosRevenue), Num(d.SalesLogRevenue), Num(d.TotalRevenue));
        Row(); Row("CHI TIẾT THEO MÓN"); Row("Món", "Số lượng", "Doanh thu", "Giá vốn NL", "Lãi gộp", "Biên gộp %", "Vận hành + NC", "Lợi nhuận sau CP", "Biên ròng %");
        foreach (var i in items)
            Row(i.Name, i.Quantity.ToString(CultureInfo.InvariantCulture), Num(i.Revenue), i.Cost.HasValue ? Num(i.Cost.Value) : "", i.Profit.HasValue ? Num(i.Profit.Value) : "", i.MarginPercent.HasValue ? i.MarginPercent.Value.ToString("0.0", CultureInfo.InvariantCulture) : "", Num(i.OverheadCost), i.NetProfit.HasValue ? Num(i.NetProfit.Value) : "", i.NetMarginPercent.HasValue ? i.NetMarginPercent.Value.ToString("0.0", CultureInfo.InvariantCulture) : "");
        Row(); Row("PHƯƠNG THỨC THANH TOÁN"); Row("Phương thức", "Số đơn", "Doanh thu");
        foreach (var p in report.PaymentMethods) Row(p.Name, p.Count.ToString(CultureInfo.InvariantCulture), Num(p.Revenue));
        Row(); Row("HÌNH THỨC PHỤC VỤ"); Row("Hình thức", "Số đơn", "Doanh thu");
        foreach (var st in report.ServiceTypes) Row(st.Name, st.Count.ToString(CultureInfo.InvariantCulture), Num(st.Revenue));
        Row(); Row("DOANH THU THEO NHÓM MÓN"); Row("Nhóm", "Số lượng", "Doanh thu");
        foreach (var c in report.Categories) Row(c.Name, c.Quantity.ToString(CultureInfo.InvariantCulture), Num(c.Revenue));
        Row(); Row("THU CHI"); Row("Tổng thu", Num(report.Finance.Income)); Row("Vốn góp", Num(report.Finance.Capital));
        Row("Tổng chi", Num(report.Finance.Expense)); Row("Cân đối", Num(report.Finance.Balance));
        Row(); Row("VAT THEO ĐƠN"); Row("Mã đơn", "Thời gian", "Phương thức", "Tạm tính", "Giảm giá", "VAT", "Tổng", "Đã hoàn", "Doanh thu thuần", "VAT thuần");
        foreach (var v in vat) Row(v.OrderId.ToString(CultureInfo.InvariantCulture), v.LocalTime.ToString("yyyy-MM-dd HH:mm"), v.PaymentMethod, Num(v.Subtotal), Num(v.Discount), Num(v.Tax), Num(v.Total), Num(v.Refunded), Num(v.NetTotal), Num(v.NetTax));
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"bao-cao-{fromDate:yyyyMMdd}-{toDate:yyyyMMdd}.csv");
    }
    public async Task<IActionResult> OnGetExportExcelAsync(string? from, string? to, CancellationToken ct)
    {
        var today = clock.BusinessToday();
        var fromDate = DateOnly.TryParseExact(from ?? string.Empty, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f) ? f : today;
        var toDate = DateOnly.TryParseExact(to ?? string.Empty, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : today;
        if (toDate < fromDate) (fromDate, toDate) = (toDate, fromDate);
        var report = await reportService.GetReportAsync(fromDate.ToDateTime(TimeOnly.MinValue), toDate.ToDateTime(TimeOnly.MinValue), ct).ConfigureAwait(false);
        var items = await BuildItemRowsAsync(report.Items, ct).ConfigureAwait(false);
        var vat = await BuildVatRowsAsync(fromDate, toDate, ct).ConfigureAwait(false);
        var sb = new StringBuilder();
        sb.AppendLine("<html><head><meta charset=\"utf-8\"></head><body><h2>Báo cáo kinh doanh Hiên Xanh</h2>");
        sb.AppendLine($"<p>Từ ngày {fromDate:dd/MM/yyyy} đến {toDate:dd/MM/yyyy}</p><table border=\"1\" cellspacing=\"0\" cellpadding=\"4\">");
        void Tr(params string[] cells) { sb.Append("<tr>"); foreach (var c in cells) sb.Append($"<td>{System.Net.WebUtility.HtmlEncode(c)}</td>"); sb.AppendLine("</tr>"); }
        void Head(string title) => sb.AppendLine($"<tr><th colspan=\"6\" style=\"background:#e8f0eb;text-align:left\">{System.Net.WebUtility.HtmlEncode(title)}</th></tr>");
        Head("Tổng quan"); Tr("Doanh thu POS", Num(report.Summary.PosRevenue)); Tr("Doanh thu sổ tay", Num(report.Summary.SalesLogRevenue));
        Tr("Tổng doanh thu", Num(report.Summary.TotalRevenue)); Tr("Số đơn", report.Summary.OrderCount.ToString(CultureInfo.InvariantCulture));
        Tr("Tổng ly", report.Summary.TotalQuantity.ToString(CultureInfo.InvariantCulture));
        Head("Theo ngày"); Tr("Ngày", "POS", "Sổ tay", "Tổng");
        foreach (var d in report.Daily) Tr(d.Date, Num(d.PosRevenue), Num(d.SalesLogRevenue), Num(d.TotalRevenue));
        Head("Theo món"); Tr("Món", "SL", "Doanh thu", "Giá vốn NL", "Lãi gộp", "Biên gộp %", "Vận hành + NC", "Lợi nhuận sau CP", "Biên ròng %");
        foreach (var i in items) Tr(i.Name, i.Quantity.ToString(CultureInfo.InvariantCulture), Num(i.Revenue), i.Cost.HasValue ? Num(i.Cost.Value) : "", i.Profit.HasValue ? Num(i.Profit.Value) : "", i.MarginPercent.HasValue ? i.MarginPercent.Value.ToString("0.0", CultureInfo.InvariantCulture) : "", Num(i.OverheadCost), i.NetProfit.HasValue ? Num(i.NetProfit.Value) : "", i.NetMarginPercent.HasValue ? i.NetMarginPercent.Value.ToString("0.0", CultureInfo.InvariantCulture) : "");
        Head("Thanh toán"); Tr("Phương thức", "Số đơn", "Doanh thu");
        foreach (var p in report.PaymentMethods) Tr(p.Name, p.Count.ToString(CultureInfo.InvariantCulture), Num(p.Revenue));
        Head("Thu chi"); Tr("Tổng thu", Num(report.Finance.Income)); Tr("Vốn góp", Num(report.Finance.Capital)); Tr("Tổng chi", Num(report.Finance.Expense)); Tr("Cân đối", Num(report.Finance.Balance));
        Head("VAT"); Tr("Mã đơn", "Thời gian", "VAT", "Doanh thu thuần", "VAT thuần");
        foreach (var v in vat) Tr(v.OrderId.ToString(CultureInfo.InvariantCulture), v.LocalTime.ToString("yyyy-MM-dd HH:mm"), Num(v.Tax), Num(v.NetTotal), Num(v.NetTax));
        sb.AppendLine("</table></body></html>");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "application/vnd.ms-excel; charset=utf-8", $"bao-cao-{fromDate:yyyyMMdd}-{toDate:yyyyMMdd}.xls");
    }
    private static string Num(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    private static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
}

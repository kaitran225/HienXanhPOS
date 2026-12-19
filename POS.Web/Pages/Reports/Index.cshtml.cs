using System.Globalization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Core.Contracts;
using POS.Web.ViewModels.Reports;

namespace POS.Web.Pages.Reports;

public sealed class IndexModel(ISalesReportService reportService, IBusinessClock clock) : PageModel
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
        View = new ReportsPageViewModel { Report = report, Range = selectedRange, From = fromDate.ToString("yyyy-MM-dd"), To = toDate.ToString("yyyy-MM-dd") };
    }
}

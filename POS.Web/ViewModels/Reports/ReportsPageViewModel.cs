using POS.Core.Models;

namespace POS.Web.ViewModels.Reports;

public sealed class ReportsPageViewModel
{
    public SalesReportResult Report { get; init; } = new();
    public string Range { get; init; } = "today";
    public string From { get; init; } = string.Empty;
    public string To { get; init; } = string.Empty;
}

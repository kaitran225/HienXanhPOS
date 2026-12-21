using POS.Core.Models;

namespace POS.Web.ViewModels.Reports;

public sealed class ReportsPageViewModel
{
    public SalesReportResult Report { get; init; } = new();
    public string Range { get; init; } = "today";
    public string From { get; init; } = string.Empty;
    public string To { get; init; } = string.Empty;
    public decimal EstimatedCost { get; init; }
    public decimal EstimatedProfit { get; init; }
    public decimal? ProfitMarginPercent { get; init; }
    public decimal? CostRatioPercent { get; init; }
    public int MissingCostItems { get; init; }
    public decimal VatCollected { get; init; }
    public decimal VatNetSales { get; init; }
    public int VatOrderCount { get; init; }
}

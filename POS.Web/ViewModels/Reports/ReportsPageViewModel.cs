using POS.Core.Models;

namespace POS.Web.ViewModels.Reports;

public sealed class ReportsPageViewModel
{
    public sealed record ItemRow(string Name, int Quantity, decimal Revenue, decimal? UnitCost, decimal? Cost, decimal? Profit, decimal? MarginPercent, decimal OverheadPerCup = 0m, decimal OverheadCost = 0m, decimal? NetProfit = null, decimal? NetMarginPercent = null);
    public SalesReportResult Report { get; init; } = new();
    public string Range { get; init; } = "today";
    public string From { get; init; } = string.Empty;
    public string To { get; init; } = string.Empty;
    public decimal EstimatedCost { get; init; }
    public decimal EstimatedProfit { get; init; }
    public decimal? ProfitMarginPercent { get; init; }
    public decimal OverheadPerCup { get; init; }
    public decimal OverheadCost { get; init; }
    public decimal NetProfit { get; init; }
    public decimal? NetProfitMarginPercent { get; init; }
    public decimal? CostRatioPercent { get; init; }
    public int MissingCostItems { get; init; }
    public decimal VatCollected { get; init; }
    public decimal VatNetSales { get; init; }
    public int VatOrderCount { get; init; }
    public IReadOnlyList<ItemRow> ItemRows { get; init; } = Array.Empty<ItemRow>();
}

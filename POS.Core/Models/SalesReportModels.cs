namespace POS.Core.Models;

public sealed class SalesReportResult
{
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public SalesReportSummary Summary { get; set; } = new();
    public List<SalesReportTopItem> TopSelling { get; set; } = new();
    public List<SalesReportItem> Items { get; set; } = new();
    public List<SalesReportBreakdown> PaymentMethods { get; set; } = new();
    public List<SalesReportBreakdown> ServiceTypes { get; set; } = new();
    public List<SalesReportCategory> Categories { get; set; } = new();
    public List<SalesDailyRevenue> Daily { get; set; } = new();
    public List<float> Hourly { get; set; } = new();
    public FinanceSummary Finance { get; set; } = new();
}

public sealed class SalesReportSummary
{
    public decimal TotalRevenue { get; set; }
    public decimal PosRevenue { get; set; }
    public decimal SalesLogRevenue { get; set; }
    public int OrderCount { get; set; }
    public int SalesLogCount { get; set; }
    public int TotalQuantity { get; set; }
    public int PosQuantity { get; set; }
    public int SalesLogQuantity { get; set; }
    public decimal AverageTicket { get; set; }
    public string AverageBasis { get; set; } = "none";
    public int SalesLogExcludedCount { get; set; }
    public int SalesLogAutoExcludedCount { get; set; }
}

public sealed class SalesReportTopItem
{
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Revenue { get; set; }
}

public sealed class SalesReportItem
{
    public string Name { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Revenue { get; set; }
    public decimal ManualQuantity { get; set; }
    public decimal? ManualRawCost { get; set; }
    public decimal ManualMissingQuantity { get; set; }
}

public sealed class SalesReportBreakdown
{
    public string Name { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Revenue { get; set; }
}

public sealed class SalesReportCategory
{
    public string Name { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Revenue { get; set; }
}

public sealed class SalesDailyRevenue
{
    public string Date { get; set; } = string.Empty;
    public decimal PosRevenue { get; set; }
    public decimal SalesLogRevenue { get; set; }
    public int Orders { get; set; }
    public decimal TotalRevenue => PosRevenue + SalesLogRevenue;
}

public sealed class FinanceSummary
{
    public decimal Income { get; set; }
    public decimal Capital { get; set; }
    public decimal Expense { get; set; }
    public decimal Balance { get; set; }
    public int Count { get; set; }
}

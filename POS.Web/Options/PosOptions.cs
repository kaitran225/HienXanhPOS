namespace POS.Web.Options;

public sealed class ReceiptOptions
{
    public string BusinessName { get; set; } = "Hiên Xanh Coffee";
    public string Address { get; set; } = string.Empty;
    public string TaxId { get; set; } = string.Empty;
    public string ThankYou { get; set; } = "Cảm ơn quý khách!";
    public string BankName { get; set; } = "";
    public string BankAccountNo { get; set; } = "";
    public string BankAccountName { get; set; } = "";
}

public sealed class TaxOptions
{
    public decimal Rate { get; set; } = 0.1m;
    public string Name { get; set; } = "VAT";
}

public sealed class LoyaltyOptions
{
    public decimal EarnPerAmount { get; set; } = 10000m;
    public int EarnPoints { get; set; } = 1;
    public decimal ValuePerPoint { get; set; } = 100m;
}

public sealed class StaffOptions
{
    public string DisplayName { get; set; } = "Hiên Xanh";
}


public sealed class DatabaseOptions
{
    public string Path { get; set; } = "data/hienxanh.db";
}

public sealed class BusinessHourRange
{
    public string Open { get; set; } = "07:00";
    public string Close { get; set; } = "22:00";
}

public sealed class BusinessOptions
{
    public string TimeZone { get; set; } = "Asia/Ho_Chi_Minh";
    public List<BusinessHourRange> Hours { get; set; } = new() { new BusinessHourRange() };
    public bool RestrictPriceChangesToClosedHours { get; set; } = true;
}

public sealed class MusicOptions
{
    public string ToolsPath { get; set; } = "Tools";
    public string OutputPath { get; set; } = "wwwroot/music";
    public int MaxFileSizeMb { get; set; } = 0;
    public int TimeoutSeconds { get; set; } = 0;
    public int MaxOutputBytes { get; set; } = 65536;
}

public sealed class SupplyCostItem
{
    public string Name { get; set; } = string.Empty;
    public decimal PackPrice { get; set; }
    public decimal PackQuantity { get; set; } = 1m;
    public decimal PerCup { get; set; } = 1m;
}
public sealed class OperatingCostItem
{
    public string Name { get; set; } = string.Empty;
    public decimal MonthlyAmount { get; set; }
}
public sealed class CostOptions
{
    public string VatName { get; set; } = "VAT";
    public decimal VatRate { get; set; } = 0.1m;
    public decimal DaysPerMonth { get; set; } = 30m;
    public decimal CupsPerDay { get; set; } = 30m;
    public decimal DailyLabor { get; set; } = 300000m;
    public List<SupplyCostItem> Supplies { get; set; } = new();
    public List<OperatingCostItem> Operating { get; set; } = new();
}

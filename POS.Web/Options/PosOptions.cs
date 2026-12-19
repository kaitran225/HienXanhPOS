namespace POS.Web.Options;

public sealed class ReceiptOptions
{
    public string BusinessName { get; set; } = "Hiên Xanh Coffee";
    public string Address { get; set; } = string.Empty;
    public string TaxId { get; set; } = string.Empty;
    public string ThankYou { get; set; } = "Cảm ơn quý khách!";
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

public sealed class AuthOptions
{
    public string InitialAdminUsername { get; set; } = "admin";
    public string InitialAdminPassword { get; set; } = string.Empty;
    public string CookieName { get; set; } = "hx_auth";
    public string CookieSecurityMode { get; set; } = "SameAsRequest";
    public int LockoutMaxAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;
    public int SessionHours { get; set; } = 8;
}

public sealed class DatabaseOptions
{
    public string Path { get; set; } = "data/hienxanh.db";
}

public sealed class BusinessOptions
{
    public string TimeZone { get; set; } = "Asia/Ho_Chi_Minh";
}

public sealed class MusicOptions
{
    public string ToolsPath { get; set; } = "Tools";
    public string OutputPath { get; set; } = "wwwroot/music";
    public int MaxFileSizeMb { get; set; } = 25;
    public int TimeoutSeconds { get; set; } = 90;
    public int MaxOutputBytes { get; set; } = 65536;
}

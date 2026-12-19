namespace POS.Core.Services;

public static class SalesLogPolicy
{
    public static bool IsValidReportMode(string? mode)
    {
        var normalized = (mode ?? string.Empty).Trim().ToLowerInvariant();
        return normalized.Length == 0 || normalized is "auto" or "include" or "exclude";
    }

    public static string NormalizeReportMode(string? mode) => (mode ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "include" => "include",
        "exclude" => "exclude",
        _ => "auto"
    };

    public static bool Counts(string reportMode, bool hasPosOrders) => NormalizeReportMode(reportMode) switch
    {
        "exclude" => false,
        "include" => true,
        _ => !hasPosOrders
    };
}

using System.Globalization;
namespace POS.Core.Services;
/// <summary>Single place for UTC storage → local business time/date conversion.</summary>
public static class BusinessTime
{
    public static DateTime FromUtc(DateTime utc, TimeZoneInfo timeZone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), timeZone);
    public static string DateKey(DateTime local) =>
        local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

using Microsoft.Extensions.Options;
using POS.Web.Options;

namespace POS.Web.Hosting;

public static class OptionsRegistration
{
    public static IServiceCollection AddPosOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ReceiptOptions>().Bind(configuration.GetSection("Receipt"))
            .Validate(o => !string.IsNullOrWhiteSpace(o.BusinessName), "Receipt:BusinessName is required").ValidateOnStart();
        services.AddOptions<TaxOptions>().Bind(configuration.GetSection("Tax"))
            .Validate(o => o.Rate >= 0m && o.Rate <= 1m, "Tax:Rate must be between 0 and 1").ValidateOnStart();
        services.AddOptions<LoyaltyOptions>().Bind(configuration.GetSection("Loyalty"))
            .Validate(o => o.EarnPerAmount > 0m && o.EarnPoints >= 0 && o.ValuePerPoint >= 0m, "Loyalty options are invalid").ValidateOnStart();
        services.AddOptions<StaffOptions>().Bind(configuration.GetSection("Staff")).ValidateOnStart();
        services.AddOptions<DatabaseOptions>().Bind(configuration.GetSection("Database")).ValidateOnStart();
        services.AddOptions<BusinessOptions>().Bind(configuration.GetSection("Business"))
            .Validate(o => IsValidTimeZone(o.TimeZone) && IsValidBusinessHours(o.Hours), "Business timezone or hours are invalid").ValidateOnStart();
        services.AddOptions<MusicOptions>().Bind(configuration.GetSection("Music"))
            .Validate(o => o.TimeoutSeconds >= 0 && o.MaxFileSizeMb >= 0 && o.MaxOutputBytes > 0, "Music options are invalid").ValidateOnStart();
        services.AddOptions<CostOptions>().Bind(configuration.GetSection("Cost"))
            .Validate(o => o.VatRate >= 0m && o.VatRate <= 1m && o.DaysPerMonth > 0m && o.CupsPerDay > 0m && o.DailyLabor >= 0m &&
                (o.Supplies ?? new()).All(x => x.PackPrice >= 0m && x.PackQuantity > 0m && x.PerCup >= 0m) &&
                (o.Operating ?? new()).All(x => x.MonthlyAmount >= 0m), "Cost options are invalid").ValidateOnStart();
        return services;
    }

    public static void ValidatePosConfiguration(IServiceProvider services)
    {
        _ = services.GetRequiredService<IOptions<ReceiptOptions>>().Value;
        _ = services.GetRequiredService<IOptions<TaxOptions>>().Value;
        _ = services.GetRequiredService<IOptions<LoyaltyOptions>>().Value;
        _ = services.GetRequiredService<IOptions<StaffOptions>>().Value;
        _ = services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        var business = services.GetRequiredService<IOptions<BusinessOptions>>().Value;
        if (!IsValidTimeZone(business.TimeZone)) throw new InvalidOperationException("Business:TimeZone is invalid.");
        if (!IsValidBusinessHours(business.Hours)) throw new InvalidOperationException("Business:Hours is invalid.");
        _ = services.GetRequiredService<IOptions<MusicOptions>>().Value;
        _ = services.GetRequiredService<IOptions<CostOptions>>().Value;
    }

    private static bool IsValidBusinessHours(IReadOnlyList<BusinessHourRange>? hours)
    {
        if (hours is null || hours.Count == 0) return false;
        foreach (var range in hours)
        {
            if (range is null) return false;
            if (!TimeOnly.TryParseExact(range.Open, "HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var open)) return false;
            if (!TimeOnly.TryParseExact(range.Close, "HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var close)) return false;
            if (open == close) return false;
        }
        return true;
    }

    private static bool IsValidTimeZone(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(id);
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            return false;
        }
    }
}

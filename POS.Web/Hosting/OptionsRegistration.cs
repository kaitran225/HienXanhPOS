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
        services.AddOptions<AuthOptions>().Bind(configuration.GetSection("Auth"))
            .Validate(o => o.CookieSecurityMode is "SameAsRequest" or "Always" or "TrustedLanHttp", "Auth:CookieSecurityMode is invalid")
            .Validate(o => o.LockoutMaxAttempts > 0 && o.LockoutMinutes > 0 && o.SessionHours > 0, "Auth lockout/session values must be positive")
            .ValidateOnStart();
        services.AddOptions<DatabaseOptions>().Bind(configuration.GetSection("Database")).ValidateOnStart();
        services.AddOptions<BusinessOptions>().Bind(configuration.GetSection("Business"))
            .Validate(o => IsValidTimeZone(o.TimeZone), "Business:TimeZone is invalid").ValidateOnStart();
        services.AddOptions<MusicOptions>().Bind(configuration.GetSection("Music"))
            .Validate(o => o.TimeoutSeconds > 0 && o.MaxFileSizeMb > 0 && o.MaxOutputBytes > 0, "Music options are invalid").ValidateOnStart();
        return services;
    }

    public static void ValidatePosConfiguration(IServiceProvider services)
    {
        _ = services.GetRequiredService<IOptions<ReceiptOptions>>().Value;
        _ = services.GetRequiredService<IOptions<TaxOptions>>().Value;
        _ = services.GetRequiredService<IOptions<LoyaltyOptions>>().Value;
        _ = services.GetRequiredService<IOptions<StaffOptions>>().Value;
        var auth = services.GetRequiredService<IOptions<AuthOptions>>().Value;
        if (auth.CookieSecurityMode is not ("SameAsRequest" or "Always" or "TrustedLanHttp"))
            throw new InvalidOperationException("Auth:CookieSecurityMode is invalid.");
        _ = services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        var business = services.GetRequiredService<IOptions<BusinessOptions>>().Value;
        if (!IsValidTimeZone(business.TimeZone)) throw new InvalidOperationException("Business:TimeZone is invalid.");
        _ = services.GetRequiredService<IOptions<MusicOptions>>().Value;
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

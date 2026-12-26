using System.Globalization;
using Microsoft.Extensions.Options;
using POS.Application.Abstractions;
using POS.Application.Features.Menu;
using POS.Web.Options;

namespace POS.Web.Services;

public sealed class PriceChangePolicy(IOptions<BusinessOptions> options, IBusinessClock clock) : IPriceChangePolicy
{
    private const string TimeFormat = "HH:mm";
    private readonly BusinessOptions _options = options.Value;

    public string BusinessHoursLabel => $"{OpenText}–{CloseText}";

    public bool CanChangePrice(out string message)
    {
        if (!_options.RestrictPriceChangesToClosedHours)
        {
            message = string.Empty;
            return true;
        }
        var local = TimeZoneInfo.ConvertTimeFromUtc(clock.UtcNow, clock.TimeZone);
        if (!IsInsideBusinessHours(local))
        {
            message = string.Empty;
            return true;
        }
        message = $"Chỉ được đổi giá ngoài giờ mở cửa ({BusinessHoursLabel}).";
        return false;
    }

    private string OpenText => TimeOnly.TryParseExact(_options.OpenTime, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value)
        ? value.ToString(TimeFormat, CultureInfo.InvariantCulture)
        : "07:00";
    private string CloseText => TimeOnly.TryParseExact(_options.CloseTime, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value)
        ? value.ToString(TimeFormat, CultureInfo.InvariantCulture)
        : "22:00";

    private bool IsInsideBusinessHours(DateTime local)
    {
        var open = TimeOnly.ParseExact(OpenText, TimeFormat, CultureInfo.InvariantCulture);
        var close = TimeOnly.ParseExact(CloseText, TimeFormat, CultureInfo.InvariantCulture);
        var now = TimeOnly.FromDateTime(local);
        if (open == close) return false;
        return open < close
            ? now >= open && now < close
            : now >= open || now < close;
    }
}

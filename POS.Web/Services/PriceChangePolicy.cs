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

    public string BusinessHoursLabel => string.Join(", ", Ranges().Select(r => $"{r.Open.ToString(TimeFormat, CultureInfo.InvariantCulture)}–{r.Close.ToString(TimeFormat, CultureInfo.InvariantCulture)}"));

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
        var label = BusinessHoursLabel;
        message = $"Chỉ được đổi giá ngoài giờ mở cửa ({label}).";
        return false;
    }

    private IEnumerable<(TimeOnly Open, TimeOnly Close)> Ranges()
    {
        foreach (var range in _options.Hours ?? new List<BusinessHourRange>())
        {
            if (range is null) continue;
            if (!TimeOnly.TryParseExact(range.Open, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var open)) continue;
            if (!TimeOnly.TryParseExact(range.Close, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var close)) continue;
            if (open == close) continue;
            yield return (open, close);
        }
    }

    private bool IsInsideBusinessHours(DateTime local)
    {
        var now = TimeOnly.FromDateTime(local);
        foreach (var (open, close) in Ranges())
        {
            var inside = open < close
                ? now >= open && now < close
                : now >= open || now < close;
            if (inside) return true;
        }
        return false;
    }
}

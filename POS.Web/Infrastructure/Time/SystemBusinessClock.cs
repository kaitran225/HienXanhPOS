using Microsoft.Extensions.Options;
using POS.Application.Abstractions;
using POS.Web.Options;

namespace POS.Web.Infrastructure.Time;

public sealed class SystemBusinessClock : IBusinessClock
{
    private readonly TimeZoneInfo _timeZone;

    public SystemBusinessClock(IOptions<BusinessOptions> options)
    {
        _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);
    }

    public TimeZoneInfo TimeZone => _timeZone;
    public DateTime UtcNow => DateTime.UtcNow;
    public DateOnly BusinessToday() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, _timeZone));

    public DateTime ToUtc(DateOnly businessDate, TimeOnly localTime)
    {
        var local = DateTime.SpecifyKind(businessDate.ToDateTime(localTime), DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(local, _timeZone);
    }

    public (DateTime FromUtcInclusive, DateTime ToUtcExclusive) LocalDateRangeToUtc(DateOnly from, DateOnly to)
    {
        if (to < from) (from, to) = (to, from);
        return (ToUtc(from, TimeOnly.MinValue), ToUtc(to.AddDays(1), TimeOnly.MinValue));
    }
}

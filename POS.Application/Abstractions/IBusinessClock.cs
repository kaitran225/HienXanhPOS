namespace POS.Application.Abstractions;

public interface IBusinessClock
{
    TimeZoneInfo TimeZone { get; }
    DateTime UtcNow { get; }
    DateOnly BusinessToday();
    DateTime ToUtc(DateOnly businessDate, TimeOnly localTime);
    (DateTime FromUtcInclusive, DateTime ToUtcExclusive) LocalDateRangeToUtc(DateOnly from, DateOnly to);
}

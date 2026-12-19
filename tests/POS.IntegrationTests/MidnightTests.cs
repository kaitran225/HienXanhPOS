using System.Globalization;
using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Data.Repositories;
using Xunit;

namespace POS.IntegrationTests;

public sealed class MidnightTests
{
    private sealed class FixedClock(TimeZoneInfo zone, DateTime utcNow) : IBusinessClock
    {
        public TimeZoneInfo TimeZone => zone;
        public DateTime UtcNow => utcNow;
        public DateOnly BusinessToday() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcNow, zone));
        public DateTime ToUtc(DateOnly businessDate, TimeOnly localTime) =>
            TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(businessDate.ToDateTime(localTime), DateTimeKind.Unspecified), zone);
        public (DateTime FromUtcInclusive, DateTime ToUtcExclusive) LocalDateRangeToUtc(DateOnly from, DateOnly to) =>
            (ToUtc(from, TimeOnly.MinValue), ToUtc(to.AddDays(1), TimeOnly.MinValue));
    }

    [Fact]
    public async Task Orders_around_local_midnight_map_to_business_date()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
        var clock = new FixedClock(zone, new DateTime(2026, 12, 19, 0, 30, 0, DateTimeKind.Utc));
        using var db = new TempDatabase();
        await using (var conn = db.Factory.CreateConnection())
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO orders (total_price, created_at, subtotal, payment_method) VALUES (22000, '2026-12-18 17:30:00', 22000, 'Cash')";
            await cmd.ExecuteNonQueryAsync();
        }
        var repo = new SalesLogRepository(db.Factory, clock);
        await repo.AddDailySaleAsync(new POS.Core.Models.DailySaleEntry { SaleDate = "2026-12-19", ItemName = "Cà phê đen", Quantity = 1, UnitPrice = 20000m, ReportMode = "auto" });
        await repo.AddDailySaleAsync(new POS.Core.Models.DailySaleEntry { SaleDate = "2026-12-18", ItemName = "Trà đào", Quantity = 1, UnitPrice = 15000m, ReportMode = "auto" });
        var list = await repo.GetDailySalesAsync("2026-12-18", "2026-12-19");
        Assert.True(list.Single(e => e.SaleDate == "2026-12-19").HasPosOrders);
        Assert.False(list.Single(e => e.SaleDate == "2026-12-18").HasPosOrders);
        Assert.False(list.Single(e => e.SaleDate == "2026-12-19").CountsInReport());
        Assert.True(list.Single(e => e.SaleDate == "2026-12-18").CountsInReport());
    }

    [Fact]
    public void Dst_timezone_boundaries_convert_correctly()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var clock = new FixedClock(zone, new DateTime(2026, 3, 8, 12, 0, 0, DateTimeKind.Utc));
        var (fromUtc, toUtc) = clock.LocalDateRangeToUtc(new DateOnly(2026, 3, 8), new DateOnly(2026, 3, 8));
        Assert.Equal(new DateTime(2026, 3, 8, 5, 0, 0, DateTimeKind.Utc), fromUtc);
        Assert.Equal(new DateTime(2026, 3, 9, 4, 0, 0, DateTimeKind.Utc), toUtc);
    }
}

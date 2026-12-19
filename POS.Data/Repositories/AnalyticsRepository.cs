using System.Globalization;
using POS.Application.Abstractions;
using POS.Core.Contracts;
using POS.Core.Models;
namespace POS.Data.Repositories;
public sealed class AnalyticsRepository : IAnalyticsRepository
{
    private readonly IDbConnectionFactory _factory;
    private readonly IBusinessClock _clock;
    public AnalyticsRepository(IDbConnectionFactory factory, IBusinessClock clock)
    {
        _factory = factory;
        _clock = clock;
    }

    public async Task<IReadOnlyList<KeyValuePair<string, float>>> GetTopSellingAsync(DateTime from, DateTime to, int limit = 10, CancellationToken cancellationToken = default)
    {
        var list = new List<KeyValuePair<string, float>>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "SELECT m.name, COALESCE(SUM(od.quantity * od.price), 0) AS total FROM order_details od JOIN menu_items m ON od.menu_item_id = m.id JOIN orders o ON od.order_id = o.id WHERE o.created_at >= @From AND o.created_at <= @To GROUP BY m.name ORDER BY total DESC LIMIT @Limit");
        cmd.Parameters.AddWithValue("@From", from.ToString("yyyy-MM-dd HH:mm:ss"));
        cmd.Parameters.AddWithValue("@To", to.ToString("yyyy-MM-dd HH:mm:ss"));
        cmd.Parameters.AddWithValue("@Limit", Math.Clamp(limit, 1, 50));
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(new KeyValuePair<string, float>(reader.GetString(0), (float)reader.GetDecimal(1)));
        return list;
    }

    public async Task<IReadOnlyList<float>> GetSalesByHourAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var values = new decimal[24];
        var (fromUtc, toUtc) = _clock.LocalDateRangeToUtc(DateOnly.FromDateTime(from.Date), DateOnly.FromDateTime(to.Date));
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "SELECT created_at, COALESCE(total_price, 0) FROM orders WHERE created_at >= @From AND created_at < @To");
        cmd.Parameters.AddWithValue("@From", fromUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("@To", toUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var raw = reader.GetString(0);
            if (!DateTime.TryParseExact(raw, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var utc)) continue;
            utc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            var localHour = TimeZoneInfo.ConvertTimeFromUtc(utc, _clock.TimeZone).Hour;
            if (localHour is >= 0 and < 24) values[localHour] += reader.GetDecimal(1);
        }
        return values.Select(v => (float)v).ToList();
    }
    public async Task<SalesSummaryDto> GetSalesSummaryAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "SELECT COALESCE(SUM(o.total_price - COALESCE(r.refunded, 0)), 0), COUNT(*), " +
            "CASE WHEN COUNT(*) = 0 THEN 0 ELSE COALESCE(SUM(o.total_price - COALESCE(r.refunded, 0)), 0) / COUNT(*) END " +
            "FROM orders o LEFT JOIN (SELECT order_id, SUM(amount) AS refunded FROM refunds GROUP BY order_id) r ON r.order_id = o.id " +
            "WHERE o.created_at >= @From AND o.created_at <= @To");
        cmd.Parameters.AddWithValue("@From", from.ToString("yyyy-MM-dd HH:mm:ss"));
        cmd.Parameters.AddWithValue("@To", to.ToString("yyyy-MM-dd HH:mm:ss"));
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return new SalesSummaryDto
            {
                TotalRevenue = reader.GetDecimal(0),
                OrderCount = reader.GetInt32(1),
                AverageTicket = reader.GetDecimal(2)
            };
        return new SalesSummaryDto();
    }
}

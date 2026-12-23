using System.Globalization;
using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Data.Repositories;

public sealed class SalesLogRepository(IDbConnectionFactory factory, IBusinessClock clock) : ISalesLogRepository
{
    public async Task<IReadOnlyList<DailySaleEntry>> GetDailySalesAsync(string? from, string? to, CancellationToken cancellationToken = default)
    {
        var list = new List<DailySaleEntry>();
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        var sql = "SELECT id, sale_date, item_name, quantity, COALESCE(unit_price, 0), note, created_at, COALESCE(report_mode, 'auto'), " +
            "unit_cost, raw_cost_total, COALESCE(cost_status, 'missing') FROM daily_sales WHERE 1=1";
        if (!string.IsNullOrWhiteSpace(from)) sql += " AND sale_date >= @From";
        if (!string.IsNullOrWhiteSpace(to)) sql += " AND sale_date <= @To";
        sql += " ORDER BY sale_date, item_name";
        await using (var cmd = conn.CreateTextCommand(sql))
        {
            if (!string.IsNullOrWhiteSpace(from)) cmd.Parameters.AddWithValue("@From", from.Trim());
            if (!string.IsNullOrWhiteSpace(to)) cmd.Parameters.AddWithValue("@To", to.Trim());
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                list.Add(new DailySaleEntry
                {
                    Id = reader.GetInt32(0),
                    SaleDate = reader.GetString(1),
                    ItemName = reader.GetString(2),
                    Quantity = reader.GetInt32(3),
                    UnitPrice = reader.GetDecimal(4),
                    Note = reader.IsDBNull(5) ? null : reader.GetString(5),
                    CreatedAt = reader.ReadDateTime(6),
                    ReportMode = reader.GetString(7),
                    UnitCost = reader.IsDBNull(8) ? null : reader.GetDecimal(8),
                    RawCostTotal = reader.IsDBNull(9) ? null : reader.GetDecimal(9),
                    CostStatus = reader.GetString(10)
                });
            }
        }
        foreach (var saleDate in list.Select(e => e.SaleDate).Distinct())
        {
            if (!DateOnly.TryParseExact(saleDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) continue;
            var (fromUtc, toUtc) = clock.LocalDateRangeToUtc(date, date);
            await using var posCmd = conn.CreateTextCommand(
                "SELECT 1 FROM orders WHERE created_at >= @FromUtc AND created_at < @ToUtc LIMIT 1");
            posCmd.Parameters.AddWithValue("@FromUtc", fromUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            posCmd.Parameters.AddWithValue("@ToUtc", toUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            var found = await posCmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null;
            foreach (var entry in list.Where(e => e.SaleDate == saleDate)) entry.HasPosOrders = found;
        }
        return list;
    }

    public async Task<DailySaleEntry> AddDailySaleAsync(DailySaleEntry entry, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "INSERT INTO daily_sales (sale_date, item_name, quantity, unit_price, note, report_mode, unit_cost, raw_cost_total, cost_status) VALUES (@Date, @ItemName, @Quantity, @UnitPrice, @Note, @ReportMode, @UnitCost, @RawCostTotal, @CostStatus) RETURNING id");
        cmd.Parameters.AddWithValue("@Date", entry.SaleDate);
        cmd.Parameters.AddWithValue("@ItemName", entry.ItemName);
        cmd.Parameters.AddWithValue("@Quantity", entry.Quantity);
        cmd.Parameters.AddWithValue("@UnitPrice", entry.UnitPrice);
        cmd.Parameters.AddWithValue("@Note", (object?)NullIfBlank(entry.Note) ?? DBNull.Value);
        entry.ReportMode = string.IsNullOrWhiteSpace(entry.ReportMode) ? "auto" : entry.ReportMode.Trim().ToLowerInvariant();
        cmd.Parameters.AddWithValue("@ReportMode", entry.ReportMode);
        cmd.Parameters.AddWithValue("@UnitCost", (object?)entry.UnitCost ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@RawCostTotal", (object?)entry.RawCostTotal ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CostStatus", string.IsNullOrWhiteSpace(entry.CostStatus) ? "missing" : entry.CostStatus);
        entry.Id = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
        entry.CreatedAt = DateTime.Now;
        return entry;
    }

    public async Task<bool> UpdateDailySaleAsync(DailySaleEntry entry, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "UPDATE daily_sales SET sale_date = @Date, item_name = @ItemName, quantity = @Quantity, unit_price = @UnitPrice, note = @Note, report_mode = @ReportMode, unit_cost = @UnitCost, raw_cost_total = @RawCostTotal, cost_status = @CostStatus WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Date", entry.SaleDate);
        cmd.Parameters.AddWithValue("@ItemName", entry.ItemName);
        cmd.Parameters.AddWithValue("@Quantity", entry.Quantity);
        cmd.Parameters.AddWithValue("@UnitPrice", entry.UnitPrice);
        cmd.Parameters.AddWithValue("@Note", (object?)NullIfBlank(entry.Note) ?? DBNull.Value);
        entry.ReportMode = string.IsNullOrWhiteSpace(entry.ReportMode) ? "auto" : entry.ReportMode.Trim().ToLowerInvariant();
        cmd.Parameters.AddWithValue("@ReportMode", entry.ReportMode);
        cmd.Parameters.AddWithValue("@UnitCost", (object?)entry.UnitCost ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@RawCostTotal", (object?)entry.RawCostTotal ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CostStatus", string.IsNullOrWhiteSpace(entry.CostStatus) ? "missing" : entry.CostStatus);
        cmd.Parameters.AddWithValue("@Id", entry.Id);
        return await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
    }

    public async Task DeleteDailySaleAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("DELETE FROM daily_sales WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

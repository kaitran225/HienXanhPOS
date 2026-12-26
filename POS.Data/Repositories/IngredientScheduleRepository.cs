using POS.Application.Abstractions.Persistence;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Data.Repositories;

public sealed class IngredientScheduleRepository(IDbConnectionFactory factory) : IIngredientScheduleRepository
{
    public async Task<IReadOnlyList<IngredientImportSchedule>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = new List<IngredientImportSchedule>();
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "SELECT s.id, s.ingredient_id, COALESCE(i.name, 'Nguyên liệu'), s.quantity, s.unit, s.unit_price, s.total_price, " +
            "s.supplier, s.note, s.brand, s.post_to_finance, s.active, s.last_run_date, s.updated_at " +
            "FROM ingredient_import_schedules s JOIN ingredients i ON i.id = s.ingredient_id ORDER BY i.name COLLATE NOCASE");
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(Map(reader));
        return list;
    }

    public async Task<IngredientImportSchedule?> GetByIngredientIdAsync(int ingredientId, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "SELECT s.id, s.ingredient_id, COALESCE(i.name, 'Nguyên liệu'), s.quantity, s.unit, s.unit_price, s.total_price, " +
            "s.supplier, s.note, s.brand, s.post_to_finance, s.active, s.last_run_date, s.updated_at " +
            "FROM ingredient_import_schedules s JOIN ingredients i ON i.id = s.ingredient_id WHERE s.ingredient_id = @Id");
        cmd.Parameters.AddWithValue("@Id", ingredientId);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? Map(reader) : null;
    }

    public async Task UpsertAsync(IngredientImportSchedule schedule, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "INSERT INTO ingredient_import_schedules (ingredient_id, quantity, unit, unit_price, total_price, supplier, note, brand, post_to_finance, active, last_run_date, updated_at) " +
            "VALUES (@IngredientId, @Quantity, @Unit, @UnitPrice, @TotalPrice, @Supplier, @Note, @Brand, @PostToFinance, @Active, @LastRunDate, @UpdatedAt) " +
            "ON CONFLICT(ingredient_id) DO UPDATE SET quantity = excluded.quantity, unit = excluded.unit, unit_price = excluded.unit_price, " +
            "total_price = excluded.total_price, supplier = excluded.supplier, note = excluded.note, brand = excluded.brand, post_to_finance = excluded.post_to_finance, " +
            "active = excluded.active, last_run_date = excluded.last_run_date, updated_at = excluded.updated_at");
        cmd.Parameters.AddWithValue("@IngredientId", schedule.IngredientId);
        cmd.Parameters.AddWithValue("@Quantity", schedule.Quantity);
        cmd.Parameters.AddWithValue("@Unit", schedule.Unit);
        cmd.Parameters.AddWithValue("@UnitPrice", schedule.UnitPrice);
        cmd.Parameters.AddWithValue("@TotalPrice", schedule.TotalPrice);
        cmd.Parameters.AddWithValue("@Supplier", (object?)NullIfBlank(schedule.Supplier) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Note", (object?)NullIfBlank(schedule.Note) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Brand", (object?)NullIfBlank(schedule.Brand) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@PostToFinance", schedule.PostToFinance ? 1 : 0);
        cmd.Parameters.AddWithValue("@Active", schedule.Active ? 1 : 0);
        cmd.Parameters.AddWithValue("@LastRunDate", (object?)NullIfBlank(schedule.LastRunDate) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> DeleteByIngredientIdAsync(int ingredientId, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("DELETE FROM ingredient_import_schedules WHERE ingredient_id = @Id");
        cmd.Parameters.AddWithValue("@Id", ingredientId);
        return await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
    }

    public async Task MarkRunAsync(int id, string runDate, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("UPDATE ingredient_import_schedules SET last_run_date = @Date, updated_at = @UpdatedAt WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Date", runDate);
        cmd.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static IngredientImportSchedule Map(System.Data.Common.DbDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        IngredientId = reader.GetInt32(1),
        ItemName = reader.GetString(2),
        Quantity = reader.GetDecimal(3),
        Unit = reader.GetString(4),
        UnitPrice = reader.GetDecimal(5),
        TotalPrice = reader.GetDecimal(6),
        Supplier = reader.IsDBNull(7) ? null : reader.GetString(7),
        Note = reader.IsDBNull(8) ? null : reader.GetString(8),
        Brand = reader.IsDBNull(9) || string.IsNullOrWhiteSpace(reader.GetString(9)) ? null : reader.GetString(9),
        PostToFinance = reader.GetInt32(10) != 0,
        Active = reader.GetInt32(11) != 0,
        LastRunDate = reader.IsDBNull(12) ? null : reader.GetString(12),
        UpdatedAt = reader.IsDBNull(13) ? null : reader.GetString(13)
    };

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

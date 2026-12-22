using System.Data.Common;
using POS.Application.Abstractions.Persistence;
using POS.Core.Contracts;
using POS.Core.Models;
namespace POS.Data.Repositories;
public sealed class FinanceRepository(IDbConnectionFactory factory) : IFinanceRepository
{
    private const string Columns = "id, entry_date, COALESCE(description, ''), COALESCE(income, 0), COALESCE(expense, 0), note, created_at, COALESCE(entry_kind, 'normal'), COALESCE(expense_kind, 'other'), ingredient_entry_id";
    public async Task<IReadOnlyList<FinanceEntry>> GetFinanceAsync(string? from, string? to, CancellationToken cancellationToken = default)
    {
        var list = new List<FinanceEntry>();
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        var sql = $"SELECT {Columns} FROM finance_entries WHERE 1=1";
        if (!string.IsNullOrWhiteSpace(from)) sql += " AND entry_date >= @From";
        if (!string.IsNullOrWhiteSpace(to)) sql += " AND entry_date <= @To";
        sql += " ORDER BY entry_date, id";
        await using var cmd = conn.CreateTextCommand(sql);
        if (!string.IsNullOrWhiteSpace(from)) cmd.Parameters.AddWithValue("@From", from.Trim());
        if (!string.IsNullOrWhiteSpace(to)) cmd.Parameters.AddWithValue("@To", to.Trim());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(Map(reader));
        return list;
    }
    public async Task<FinanceEntry?> GetFinanceByIngredientEntryIdAsync(int ingredientEntryId, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand($"SELECT {Columns} FROM finance_entries WHERE ingredient_entry_id = @Id LIMIT 1");
        cmd.Parameters.AddWithValue("@Id", ingredientEntryId);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? Map(reader) : null;
    }
    public async Task<FinanceEntry> AddFinanceAsync(FinanceEntry entry, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "INSERT INTO finance_entries (entry_date, description, income, expense, note, entry_kind, expense_kind, ingredient_entry_id) " +
            "VALUES (@Date, @Description, @Income, @Expense, @Note, @Kind, @ExpenseKind, @IngredientEntryId) RETURNING id");
        Bind(cmd, entry);
        entry.Id = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
        entry.CreatedAt = DateTime.Now;
        return entry;
    }
    public async Task<bool> UpdateFinanceAsync(FinanceEntry entry, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "UPDATE finance_entries SET entry_date = @Date, description = @Description, income = @Income, expense = @Expense, note = @Note, " +
            "entry_kind = @Kind, expense_kind = @ExpenseKind, ingredient_entry_id = @IngredientEntryId WHERE id = @Id");
        Bind(cmd, entry);
        cmd.Parameters.AddWithValue("@Id", entry.Id);
        return await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
    }
    public async Task DeleteFinanceAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("DELETE FROM finance_entries WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
    private static void Bind(DbCommand cmd, FinanceEntry entry)
    {
        cmd.Parameters.AddWithValue("@Date", entry.EntryDate);
        cmd.Parameters.AddWithValue("@Description", entry.Description ?? "");
        cmd.Parameters.AddWithValue("@Income", entry.Income);
        cmd.Parameters.AddWithValue("@Expense", entry.Expense);
        cmd.Parameters.AddWithValue("@Note", (object?)entry.Note ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Kind", string.IsNullOrWhiteSpace(entry.EntryKind) ? "normal" : entry.EntryKind.Trim().ToLowerInvariant());
        cmd.Parameters.AddWithValue("@ExpenseKind", string.IsNullOrWhiteSpace(entry.ExpenseKind) ? "other" : entry.ExpenseKind.Trim().ToLowerInvariant());
        cmd.Parameters.AddWithValue("@IngredientEntryId", (object?)entry.IngredientEntryId ?? DBNull.Value);
    }
    private static FinanceEntry Map(DbDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        EntryDate = reader.GetString(1),
        Description = reader.GetString(2),
        Income = reader.GetDecimal(3),
        Expense = reader.GetDecimal(4),
        Note = reader.IsDBNull(5) ? null : reader.GetString(5),
        CreatedAt = reader.ReadDateTime(6),
        EntryKind = reader.IsDBNull(7) ? "normal" : reader.GetString(7),
        ExpenseKind = reader.IsDBNull(8) ? "other" : reader.GetString(8),
        IngredientEntryId = reader.IsDBNull(9) ? null : reader.GetInt32(9)
    };
}

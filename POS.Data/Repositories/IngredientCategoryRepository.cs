using POS.Application.Abstractions.Persistence;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Data.Repositories;

public sealed class IngredientCategoryRepository(IDbConnectionFactory factory) : IIngredientCategoryRepository
{
    public async Task<IReadOnlyList<IngredientCategory>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = new List<IngredientCategory>();
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "SELECT ic.id, ic.name, " +
            "(SELECT COUNT(*) FROM ingredients i WHERE lower(trim(COALESCE(i.category, ''))) = lower(trim(ic.name))) " +
            "FROM ingredient_categories ic ORDER BY ic.name COLLATE NOCASE");
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(new IngredientCategory { Id = reader.GetInt32(0), Name = reader.GetString(1), IngredientCount = reader.GetInt32(2) });
        return list;
    }

    public async Task<IngredientCategory?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT id, name FROM ingredient_categories WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
            ? new IngredientCategory { Id = reader.GetInt32(0), Name = reader.GetString(1) }
            : null;
    }

    public async Task<bool> ExistsAsync(string name, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT 1 FROM ingredient_categories WHERE lower(trim(name)) = lower(trim(@Name)) LIMIT 1");
        cmd.Parameters.AddWithValue("@Name", name);
        return await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null;
    }

    public async Task<int> AddAsync(IngredientCategory category, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("INSERT INTO ingredient_categories (name) VALUES (@Name) RETURNING id");
        cmd.Parameters.AddWithValue("@Name", category.Name);
        category.Id = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0);
        return category.Id;
    }

    public async Task<bool> UpdateAsync(IngredientCategory category, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        string? oldName;
        await using (var read = conn.CreateTextCommand("SELECT name FROM ingredient_categories WHERE id = @Id"))
        {
            read.Parameters.AddWithValue("@Id", category.Id);
            oldName = await read.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
        }
        if (oldName is null) return false;
        await using var tx = await conn.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var cmd = conn.CreateTextCommand("UPDATE ingredient_categories SET name = @Name WHERE id = @Id"))
        {
            cmd.Transaction = tx;
            cmd.Parameters.AddWithValue("@Name", category.Name);
            cmd.Parameters.AddWithValue("@Id", category.Id);
            if (await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0) return false;
        }
        await using (var sync = conn.CreateTextCommand("UPDATE ingredients SET category = @NewName WHERE lower(trim(COALESCE(category, ''))) = lower(trim(@OldName))"))
        {
            sync.Transaction = tx;
            sync.Parameters.AddWithValue("@NewName", category.Name);
            sync.Parameters.AddWithValue("@OldName", oldName);
            await sync.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("DELETE FROM ingredient_categories WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);
        return await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
    }
}

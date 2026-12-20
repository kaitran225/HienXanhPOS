using System.Data.Common;
using System.Globalization;
using POS.Application.Abstractions.Persistence;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Data.Repositories;

public sealed class RecipeRepository(IDbConnectionFactory factory) : IRecipeRepository
{
public async Task<IReadOnlyList<NotebookRecipe>> GetRecipesAsync(CancellationToken cancellationToken = default)
{
    var list = new List<NotebookRecipe>();
    await using var conn = factory.CreateConnection();
    await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
    await using (var cmd = conn.CreateTextCommand(
        "SELECT id, title, menu_item_id, COALESCE(ingredients, ''), COALESCE(steps, ''), note FROM notebook_recipes ORDER BY id"))
    await using (var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
    {
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            list.Add(new NotebookRecipe
            {
                Id = reader.GetInt32(0),
                Title = reader.GetString(1),
                MenuItemId = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                Ingredients = reader.GetString(3),
                Steps = reader.GetString(4),
                Note = reader.IsDBNull(5) ? null : reader.GetString(5)
            });
        }
    }

    var byId = list.ToDictionary(r => r.Id);
    await using (var itemCmd = conn.CreateTextCommand(
        "SELECT ri.id, ri.recipe_id, ri.ingredient_id, i.name, ri.quantity, COALESCE(ri.unit, ''), ri.alt_quantity, COALESCE(ri.alt_unit, ''), ri.note " +
        "FROM recipe_ingredients ri JOIN ingredients i ON i.id = ri.ingredient_id ORDER BY ri.recipe_id, ri.id"))
    await using (var reader = await itemCmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
    {
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            if (!byId.TryGetValue(reader.GetInt32(1), out var recipe)) continue;
            recipe.Items.Add(new RecipeIngredient
            {
                Id = reader.GetInt32(0),
                RecipeId = reader.GetInt32(1),
                IngredientId = reader.GetInt32(2),
                IngredientName = reader.GetString(3),
                Quantity = reader.GetDecimal(4),
                Unit = reader.GetString(5),
                AltQuantity = reader.IsDBNull(6) ? null : reader.GetDecimal(6),
                AltUnit = reader.IsDBNull(7) || string.IsNullOrWhiteSpace(reader.GetString(7)) ? null : reader.GetString(7),
                Note = reader.IsDBNull(8) ? null : reader.GetString(8)
            });
        }
    }
    foreach (var recipe in list.Where(r => r.Items.Count > 0))
        recipe.Ingredients = string.Join("\n", recipe.Items.Select(FormatIngredientLine));
    return list;
}

public async Task<NotebookRecipe> AddRecipeAsync(NotebookRecipe recipe, CancellationToken cancellationToken = default)
{
    await using var conn = factory.CreateConnection();
    await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
    await SyncRecipeItemsAsync(conn, recipe, cancellationToken).ConfigureAwait(false);
    await using (var cmd = conn.CreateTextCommand(
        "INSERT INTO notebook_recipes (title, menu_item_id, ingredients, steps, note) VALUES (@Title, @MenuItemId, @Ingredients, @Steps, @Note) RETURNING id"))
    {
        cmd.Parameters.AddWithValue("@Title", recipe.Title ?? "");
        cmd.Parameters.AddWithValue("@MenuItemId", (object?)recipe.MenuItemId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Ingredients", recipe.Ingredients ?? "");
        cmd.Parameters.AddWithValue("@Steps", recipe.Steps ?? "");
        cmd.Parameters.AddWithValue("@Note", (object?)NullIfBlank(recipe.Note) ?? DBNull.Value);
        recipe.Id = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
    }
    await InsertRecipeItemsAsync(conn, recipe, cancellationToken).ConfigureAwait(false);
    return recipe;
}

public async Task<bool> UpdateRecipeAsync(NotebookRecipe recipe, CancellationToken cancellationToken = default)
{
    await using var conn = factory.CreateConnection();
    await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
    await SyncRecipeItemsAsync(conn, recipe, cancellationToken).ConfigureAwait(false);
    await using (var cmd = conn.CreateTextCommand(
        "UPDATE notebook_recipes SET title = @Title, menu_item_id = @MenuItemId, ingredients = @Ingredients, steps = @Steps, note = @Note WHERE id = @Id"))
    {
        cmd.Parameters.AddWithValue("@Title", recipe.Title ?? "");
        cmd.Parameters.AddWithValue("@MenuItemId", (object?)recipe.MenuItemId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Ingredients", recipe.Ingredients ?? "");
        cmd.Parameters.AddWithValue("@Steps", recipe.Steps ?? "");
        cmd.Parameters.AddWithValue("@Note", (object?)NullIfBlank(recipe.Note) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Id", recipe.Id);
        if (await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0) return false;
    }
    await using (var del = conn.CreateTextCommand("DELETE FROM recipe_ingredients WHERE recipe_id = @Id"))
    {
        del.Parameters.AddWithValue("@Id", recipe.Id);
        await del.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
    await InsertRecipeItemsAsync(conn, recipe, cancellationToken).ConfigureAwait(false);
    return true;
}

public async Task DeleteRecipeAsync(int id, CancellationToken cancellationToken = default)
{
    await using var conn = factory.CreateConnection();
    await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
    await using (var items = conn.CreateTextCommand("DELETE FROM recipe_ingredients WHERE recipe_id = @Id"))
    {
        items.Parameters.AddWithValue("@Id", id);
        await items.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
    await using var cmd = conn.CreateTextCommand("DELETE FROM notebook_recipes WHERE id = @Id");
    cmd.Parameters.AddWithValue("@Id", id);
    await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
}

private static async Task SyncRecipeItemsAsync(DbConnection conn, NotebookRecipe recipe, CancellationToken cancellationToken)
{
    recipe.Items ??= new List<RecipeIngredient>();
    foreach (var item in recipe.Items)
    {
        var name = (item.IngredientName ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name)) continue;
        item.IngredientName = name;
        item.Unit = (item.Unit ?? string.Empty).Trim();
        if (item.Quantity < 0) item.Quantity = 0;
        if (item.IngredientId.HasValue)
        {
            await using var byId = conn.CreateTextCommand("SELECT name FROM ingredients WHERE id = @Id");
            byId.Parameters.AddWithValue("@Id", item.IngredientId.Value);
            var found = await byId.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (found is string dbName) item.IngredientName = dbName;
            else item.IngredientId = null;
        }
        if (!item.IngredientId.HasValue)
        {
            await using var byName = conn.CreateTextCommand("SELECT id, name FROM ingredients WHERE lower(name) = lower(@Name) LIMIT 1");
            byName.Parameters.AddWithValue("@Name", name);
            await using var reader = await byName.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                item.IngredientId = reader.GetInt32(0);
                item.IngredientName = reader.GetString(1);
            }
            else
            {
                await using var insert = conn.CreateTextCommand("INSERT INTO ingredients (name, unit) VALUES (@Name, @Unit) RETURNING id");
                insert.Parameters.AddWithValue("@Name", name);
                insert.Parameters.AddWithValue("@Unit", item.Unit);
                item.IngredientId = Convert.ToInt32(await insert.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
            }
        }
    }
    recipe.Items = recipe.Items.Where(i => !string.IsNullOrWhiteSpace(i.IngredientName)).ToList();
    if (recipe.Items.Count > 0)
        recipe.Ingredients = string.Join("\n", recipe.Items.Select(FormatIngredientLine));
}

private static async Task InsertRecipeItemsAsync(DbConnection conn, NotebookRecipe recipe, CancellationToken cancellationToken)
{
    foreach (var item in recipe.Items)
    {
        await using var cmd = conn.CreateTextCommand(
            "INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit, alt_quantity, alt_unit, note) VALUES (@RecipeId, @IngredientId, @Quantity, @Unit, @AltQuantity, @AltUnit, @Note)");
        cmd.Parameters.AddWithValue("@RecipeId", recipe.Id);
        cmd.Parameters.AddWithValue("@IngredientId", item.IngredientId ?? 0);
        cmd.Parameters.AddWithValue("@Quantity", item.Quantity);
        cmd.Parameters.AddWithValue("@Unit", item.Unit ?? "");
        cmd.Parameters.AddWithValue("@AltQuantity", item.AltQuantity is > 0 ? item.AltQuantity.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@AltUnit", (object?)NullIfBlank(item.AltUnit) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Note", (object?)NullIfBlank(item.Note) ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}

private static string FormatIngredientLine(RecipeIngredient item)
{
    var name = item.IngredientName.Trim();
    var unit = (item.Unit ?? string.Empty).Trim();
    var qty = item.Quantity > 0 ? item.Quantity.ToString("0.##", CultureInfo.InvariantCulture) : "";
    var line = $"{name} {qty}{unit}".Trim();
    if (item.AltQuantity is > 0 && !string.IsNullOrWhiteSpace(item.AltUnit))
        line += $" hoặc {item.AltQuantity.Value.ToString("0.##", CultureInfo.InvariantCulture)}{item.AltUnit.Trim()}";
    if (!string.IsNullOrWhiteSpace(item.Note)) line += $" ({item.Note.Trim()})";
    return line;
}

private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

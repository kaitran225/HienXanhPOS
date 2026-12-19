using System.Data.Common;
using System.Globalization;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Data.Repositories;

public sealed class NotebookRepository : INotebookRepository
{
    private readonly IDbConnectionFactory _factory;

    public NotebookRepository(IDbConnectionFactory factory) => _factory = factory;

    // ---- Finance ledger -------------------------------------------------
    public async Task<IReadOnlyList<FinanceEntry>> GetFinanceAsync(string? from, string? to, CancellationToken cancellationToken = default)
    {
        var list = new List<FinanceEntry>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        var sql = "SELECT id, entry_date, COALESCE(description, ''), COALESCE(income, 0), COALESCE(expense, 0), note, created_at FROM finance_entries WHERE 1=1";
        if (!string.IsNullOrWhiteSpace(from)) sql += " AND entry_date >= @From";
        if (!string.IsNullOrWhiteSpace(to)) sql += " AND entry_date <= @To";
        sql += " ORDER BY entry_date, id";
        await using var cmd = conn.CreateTextCommand(sql);
        if (!string.IsNullOrWhiteSpace(from)) cmd.Parameters.AddWithValue("@From", from.Trim());
        if (!string.IsNullOrWhiteSpace(to)) cmd.Parameters.AddWithValue("@To", to.Trim());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            list.Add(new FinanceEntry
            {
                Id = reader.GetInt32(0),
                EntryDate = reader.GetString(1),
                Description = reader.GetString(2),
                Income = reader.GetDecimal(3),
                Expense = reader.GetDecimal(4),
                Note = reader.IsDBNull(5) ? null : reader.GetString(5),
                CreatedAt = reader.ReadDateTime(6)
            });
        }
        return list;
    }

    public async Task<FinanceEntry> AddFinanceAsync(FinanceEntry entry, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "INSERT INTO finance_entries (entry_date, description, income, expense, note) VALUES (@Date, @Description, @Income, @Expense, @Note) RETURNING id");
        cmd.Parameters.AddWithValue("@Date", entry.EntryDate);
        cmd.Parameters.AddWithValue("@Description", entry.Description ?? "");
        cmd.Parameters.AddWithValue("@Income", entry.Income);
        cmd.Parameters.AddWithValue("@Expense", entry.Expense);
        cmd.Parameters.AddWithValue("@Note", (object?)entry.Note ?? DBNull.Value);
        entry.Id = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
        entry.CreatedAt = DateTime.Now;
        return entry;
    }

    public async Task<bool> UpdateFinanceAsync(FinanceEntry entry, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "UPDATE finance_entries SET entry_date = @Date, description = @Description, income = @Income, expense = @Expense, note = @Note WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Date", entry.EntryDate);
        cmd.Parameters.AddWithValue("@Description", entry.Description ?? "");
        cmd.Parameters.AddWithValue("@Income", entry.Income);
        cmd.Parameters.AddWithValue("@Expense", entry.Expense);
        cmd.Parameters.AddWithValue("@Note", (object?)entry.Note ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Id", entry.Id);
        return await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
    }

    public async Task DeleteFinanceAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("DELETE FROM finance_entries WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    // ---- Ingredient tracking -------------------------------------------
    private const string IngredientSelect =
        "SELECT id, ingredient_id, purchase_date, item_name, COALESCE(unit, ''), COALESCE(quantity, 0), COALESCE(unit_price, 0), COALESCE(total_price, 0), production_date, expiry_date, opened_date, used_date, finished_date, use_reason, supplier, note, created_at FROM ingredient_tracking";

    public async Task<IReadOnlyList<IngredientEntry>> GetIngredientsAsync(string? from, string? to, CancellationToken cancellationToken = default)
    {
        var list = new List<IngredientEntry>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        var sql = IngredientSelect + " WHERE 1=1";
        if (!string.IsNullOrWhiteSpace(from)) sql += " AND purchase_date >= @From";
        if (!string.IsNullOrWhiteSpace(to)) sql += " AND purchase_date <= @To";
        sql += " ORDER BY COALESCE(purchase_date, '') DESC, id DESC";
        await using var cmd = conn.CreateTextCommand(sql);
        if (!string.IsNullOrWhiteSpace(from)) cmd.Parameters.AddWithValue("@From", from.Trim());
        if (!string.IsNullOrWhiteSpace(to)) cmd.Parameters.AddWithValue("@To", to.Trim());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(MapIngredient(reader));
        return list;
    }

    public async Task<IReadOnlyList<IngredientCatalogItem>> GetIngredientCatalogAsync(CancellationToken cancellationToken = default)
    {
        var list = new List<IngredientCatalogItem>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        var conversions = new Dictionary<int, List<IngredientConversion>>();
        await using (var convCmd = conn.CreateTextCommand(
            "SELECT id, ingredient_id, from_unit, to_unit, factor FROM ingredient_conversions ORDER BY ingredient_id, id"))
        await using (var convReader = await convCmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await convReader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var item = new IngredientConversion
                {
                    Id = convReader.GetInt32(0),
                    IngredientId = convReader.GetInt32(1),
                    FromUnit = convReader.GetString(2),
                    ToUnit = convReader.GetString(3),
                    Factor = convReader.GetDecimal(4)
                };
                if (!conversions.TryGetValue(item.IngredientId, out var entries))
                    conversions[item.IngredientId] = entries = new List<IngredientConversion>();
                entries.Add(item);
            }
        }
        const string sql =
            "SELECT i.id, i.name, COALESCE(i.unit, ''), " +
            "COALESCE((SELECT GROUP_CONCAT(r.title, '|') FROM recipe_ingredients ri JOIN notebook_recipes r ON r.id = ri.recipe_id WHERE ri.ingredient_id = i.id), ''), " +
            "(SELECT MAX(t.purchase_date) FROM ingredient_tracking t WHERE t.ingredient_id = i.id), " +
            "(SELECT t.expiry_date FROM ingredient_tracking t WHERE t.ingredient_id = i.id AND t.finished_date IS NULL ORDER BY COALESCE(t.purchase_date, '') DESC, t.id DESC LIMIT 1), " +
            "(SELECT COUNT(*) FROM ingredient_tracking t WHERE t.ingredient_id = i.id), " +
            "(SELECT t.unit_price FROM ingredient_tracking t WHERE t.ingredient_id = i.id AND t.quantity > 0 AND t.unit_price > 0 AND TRIM(COALESCE(t.unit, '')) <> '' ORDER BY COALESCE(t.purchase_date, '') DESC, t.id DESC LIMIT 1), " +
            "(SELECT t.unit FROM ingredient_tracking t WHERE t.ingredient_id = i.id AND t.quantity > 0 AND t.unit_price > 0 AND TRIM(COALESCE(t.unit, '')) <> '' ORDER BY COALESCE(t.purchase_date, '') DESC, t.id DESC LIMIT 1) " +
            "FROM ingredients i ORDER BY i.name COLLATE NOCASE";
        await using var cmd = conn.CreateTextCommand(sql);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var titles = reader.GetString(3);
            list.Add(new IngredientCatalogItem
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Unit = reader.GetString(2),
                RecipeTitles = string.IsNullOrWhiteSpace(titles)
                    ? new List<string>()
                    : titles.Split('|', StringSplitOptions.RemoveEmptyEntries).Distinct().ToList(),
                LastPurchaseDate = reader.IsDBNull(4) ? null : reader.GetString(4),
                ExpiryDate = reader.IsDBNull(5) ? null : reader.GetString(5),
                TrackingCount = reader.GetInt32(6),
                LatestUnitPrice = reader.IsDBNull(7) ? null : reader.GetDecimal(7),
                LatestPriceUnit = reader.IsDBNull(8) ? null : reader.GetString(8),
                Conversions = conversions.TryGetValue(reader.GetInt32(0), out var conv)
                    ? conv
                    : new List<IngredientConversion>()
            });
        }
        return list;
    }

    public async Task<IReadOnlyList<UnitConversion>> GetUnitConversionsAsync(CancellationToken cancellationToken = default)
    {
        var list = new List<UnitConversion>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT from_unit, to_unit, factor FROM unit_conversions ORDER BY id");
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(new UnitConversion
            {
                FromUnit = reader.GetString(0),
                ToUnit = reader.GetString(1),
                Factor = reader.GetDecimal(2)
            });
        return list;
    }

    public async Task<bool> ReplaceIngredientConversionsAsync(int ingredientId, IReadOnlyList<IngredientConversion> conversions, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using (var exists = conn.CreateTextCommand("SELECT COUNT(*) FROM ingredients WHERE id = @Id"))
        {
            exists.Parameters.AddWithValue("@Id", ingredientId);
            if (Convert.ToInt32(await exists.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false)) == 0)
                return false;
        }
        await using var tx = await conn.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var del = conn.CreateTextCommand("DELETE FROM ingredient_conversions WHERE ingredient_id = @Id"))
        {
            del.Transaction = tx;
            del.Parameters.AddWithValue("@Id", ingredientId);
            await del.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        foreach (var c in conversions)
        {
            await using var ins = conn.CreateTextCommand(
                "INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) VALUES (@Id, @From, @To, @Factor)");
            ins.Transaction = tx;
            ins.Parameters.AddWithValue("@Id", ingredientId);
            ins.Parameters.AddWithValue("@From", c.FromUnit);
            ins.Parameters.AddWithValue("@To", c.ToUnit);
            ins.Parameters.AddWithValue("@Factor", c.Factor);
            await ins.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    public async Task<IngredientEntry> AddIngredientAsync(IngredientEntry entry, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        entry.IngredientId = await ResolveIngredientIdAsync(conn, entry, cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, unit_price, total_price, production_date, expiry_date, opened_date, used_date, finished_date, use_reason, supplier, note) " +
            "VALUES (@IngredientId, @PurchaseDate, @ItemName, @Unit, @Quantity, @UnitPrice, @TotalPrice, @ProductionDate, @ExpiryDate, @OpenedDate, @UsedDate, @FinishedDate, @UseReason, @Supplier, @Note) RETURNING id");
        BindIngredient(cmd, entry);
        entry.Id = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
        entry.CreatedAt = DateTime.Now;
        return entry;
    }

    public async Task<bool> UpdateIngredientAsync(IngredientEntry entry, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        entry.IngredientId = await ResolveIngredientIdAsync(conn, entry, cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "UPDATE ingredient_tracking SET ingredient_id = @IngredientId, purchase_date = @PurchaseDate, item_name = @ItemName, unit = @Unit, quantity = @Quantity, unit_price = @UnitPrice, total_price = @TotalPrice, production_date = @ProductionDate, expiry_date = @ExpiryDate, opened_date = @OpenedDate, used_date = @UsedDate, finished_date = @FinishedDate, use_reason = @UseReason, supplier = @Supplier, note = @Note WHERE id = @Id");
        BindIngredient(cmd, entry);
        cmd.Parameters.AddWithValue("@Id", entry.Id);
        return await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
    }

    private static async Task<int> ResolveIngredientIdAsync(DbConnection conn, IngredientEntry entry, CancellationToken cancellationToken)
    {
        var name = (entry.ItemName ?? string.Empty).Trim();
        if (entry.IngredientId.HasValue)
        {
            await using var byId = conn.CreateTextCommand("SELECT name FROM ingredients WHERE id = @Id");
            byId.Parameters.AddWithValue("@Id", entry.IngredientId.Value);
            var found = await byId.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (found is string dbName)
            {
                entry.ItemName = dbName;
                return entry.IngredientId.Value;
            }
            entry.IngredientId = null;
        }
        await using (var byName = conn.CreateTextCommand("SELECT id, name FROM ingredients WHERE lower(name) = lower(@Name) LIMIT 1"))
        {
            byName.Parameters.AddWithValue("@Name", name);
            await using var reader = await byName.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                entry.ItemName = reader.GetString(1);
                entry.IngredientId = reader.GetInt32(0);
                return entry.IngredientId.Value;
            }
        }
        await using var insert = conn.CreateTextCommand("INSERT INTO ingredients (name, unit) VALUES (@Name, @Unit) RETURNING id");
        insert.Parameters.AddWithValue("@Name", name);
        insert.Parameters.AddWithValue("@Unit", string.IsNullOrWhiteSpace(entry.Unit) ? "" : entry.Unit.Trim());
        entry.IngredientId = Convert.ToInt32(await insert.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
        entry.ItemName = name;
        return entry.IngredientId.Value;
    }

    public async Task DeleteIngredientAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("DELETE FROM ingredient_tracking WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static void BindIngredient(DbCommand cmd, IngredientEntry entry)
    {
        cmd.Parameters.AddWithValue("@IngredientId", (object?)entry.IngredientId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@PurchaseDate", (object?)NullIfBlank(entry.PurchaseDate) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ItemName", entry.ItemName ?? "");
        cmd.Parameters.AddWithValue("@Unit", entry.Unit ?? "");
        cmd.Parameters.AddWithValue("@Quantity", entry.Quantity);
        cmd.Parameters.AddWithValue("@UnitPrice", entry.UnitPrice);
        cmd.Parameters.AddWithValue("@TotalPrice", entry.TotalPrice);
        cmd.Parameters.AddWithValue("@ProductionDate", (object?)NullIfBlank(entry.ProductionDate) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ExpiryDate", (object?)NullIfBlank(entry.ExpiryDate) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@OpenedDate", (object?)NullIfBlank(entry.OpenedDate) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@UsedDate", (object?)NullIfBlank(entry.UsedDate) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@FinishedDate", (object?)NullIfBlank(entry.FinishedDate) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@UseReason", (object?)NullIfBlank(entry.UseReason) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Supplier", (object?)NullIfBlank(entry.Supplier) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Note", (object?)NullIfBlank(entry.Note) ?? DBNull.Value);
    }

    private static IngredientEntry MapIngredient(DbDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        IngredientId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
        PurchaseDate = reader.IsDBNull(2) ? null : reader.GetString(2),
        ItemName = reader.GetString(3),
        Unit = reader.GetString(4),
        Quantity = reader.GetDecimal(5),
        UnitPrice = reader.GetDecimal(6),
        TotalPrice = reader.GetDecimal(7),
        ProductionDate = reader.IsDBNull(8) ? null : reader.GetString(8),
        ExpiryDate = reader.IsDBNull(9) ? null : reader.GetString(9),
        OpenedDate = reader.IsDBNull(10) ? null : reader.GetString(10),
        UsedDate = reader.IsDBNull(11) ? null : reader.GetString(11),
        FinishedDate = reader.IsDBNull(12) ? null : reader.GetString(12),
        UseReason = reader.IsDBNull(13) ? null : reader.GetString(13),
        Supplier = reader.IsDBNull(14) ? null : reader.GetString(14),
        Note = reader.IsDBNull(15) ? null : reader.GetString(15),
        CreatedAt = reader.ReadDateTime(16)
    };

    // ---- Daily sales log ------------------------------------------------
    public async Task<IReadOnlyList<DailySaleEntry>> GetDailySalesAsync(string? from, string? to, CancellationToken cancellationToken = default)
    {
        var list = new List<DailySaleEntry>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        var sql = "SELECT ds.id, ds.sale_date, ds.item_name, ds.quantity, COALESCE(ds.unit_price, 0), ds.note, ds.created_at, " +
            "COALESCE(ds.report_mode, 'auto'), " +
            "CASE WHEN EXISTS (SELECT 1 FROM orders o WHERE date(o.created_at, 'localtime') = ds.sale_date) THEN 1 ELSE 0 END " +
            "FROM daily_sales ds WHERE 1=1";
        if (!string.IsNullOrWhiteSpace(from)) sql += " AND ds.sale_date >= @From";
        if (!string.IsNullOrWhiteSpace(to)) sql += " AND ds.sale_date <= @To";
        sql += " ORDER BY ds.sale_date, ds.item_name";
        await using var cmd = conn.CreateTextCommand(sql);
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
                HasPosOrders = reader.GetInt32(8) != 0
            });
        }
        return list;
    }

    public async Task<DailySaleEntry> AddDailySaleAsync(DailySaleEntry entry, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "INSERT INTO daily_sales (sale_date, item_name, quantity, unit_price, note, report_mode) VALUES (@Date, @ItemName, @Quantity, @UnitPrice, @Note, @ReportMode) RETURNING id");
        cmd.Parameters.AddWithValue("@Date", entry.SaleDate);
        cmd.Parameters.AddWithValue("@ItemName", entry.ItemName);
        cmd.Parameters.AddWithValue("@Quantity", entry.Quantity);
        cmd.Parameters.AddWithValue("@UnitPrice", entry.UnitPrice);
        cmd.Parameters.AddWithValue("@Note", (object?)NullIfBlank(entry.Note) ?? DBNull.Value);
        entry.ReportMode = string.IsNullOrWhiteSpace(entry.ReportMode) ? "auto" : entry.ReportMode.Trim().ToLowerInvariant();
        cmd.Parameters.AddWithValue("@ReportMode", entry.ReportMode);
        entry.Id = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
        entry.CreatedAt = DateTime.Now;
        return entry;
    }

    public async Task<bool> UpdateDailySaleAsync(DailySaleEntry entry, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "UPDATE daily_sales SET sale_date = @Date, item_name = @ItemName, quantity = @Quantity, unit_price = @UnitPrice, note = @Note, report_mode = @ReportMode WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Date", entry.SaleDate);
        cmd.Parameters.AddWithValue("@ItemName", entry.ItemName);
        cmd.Parameters.AddWithValue("@Quantity", entry.Quantity);
        cmd.Parameters.AddWithValue("@UnitPrice", entry.UnitPrice);
        cmd.Parameters.AddWithValue("@Note", (object?)NullIfBlank(entry.Note) ?? DBNull.Value);
        entry.ReportMode = string.IsNullOrWhiteSpace(entry.ReportMode) ? "auto" : entry.ReportMode.Trim().ToLowerInvariant();
        cmd.Parameters.AddWithValue("@ReportMode", entry.ReportMode);
        cmd.Parameters.AddWithValue("@Id", entry.Id);
        return await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
    }

    public async Task DeleteDailySaleAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("DELETE FROM daily_sales WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    // ---- Recipes --------------------------------------------------------
    public async Task<IReadOnlyList<NotebookRecipe>> GetRecipesAsync(CancellationToken cancellationToken = default)
    {
        var list = new List<NotebookRecipe>();
        await using var conn = _factory.CreateConnection();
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
            "SELECT ri.id, ri.recipe_id, ri.ingredient_id, i.name, ri.quantity, COALESCE(ri.unit, ''), ri.note " +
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
                    Note = reader.IsDBNull(6) ? null : reader.GetString(6)
                });
            }
        }
        foreach (var recipe in list.Where(r => r.Items.Count > 0))
            recipe.Ingredients = string.Join("\n", recipe.Items.Select(FormatIngredientLine));
        return list;
    }

    public async Task<NotebookRecipe> AddRecipeAsync(NotebookRecipe recipe, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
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
        await using var conn = _factory.CreateConnection();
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
        await using var conn = _factory.CreateConnection();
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
                "INSERT INTO recipe_ingredients (recipe_id, ingredient_id, quantity, unit, note) VALUES (@RecipeId, @IngredientId, @Quantity, @Unit, @Note)");
            cmd.Parameters.AddWithValue("@RecipeId", recipe.Id);
            cmd.Parameters.AddWithValue("@IngredientId", item.IngredientId ?? 0);
            cmd.Parameters.AddWithValue("@Quantity", item.Quantity);
            cmd.Parameters.AddWithValue("@Unit", item.Unit ?? "");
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
        if (!string.IsNullOrWhiteSpace(item.Note)) line += $" ({item.Note.Trim()})";
        return line;
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

using System.Data.Common;
using POS.Application.Abstractions.Persistence;
using POS.Core.Contracts;
using POS.Core.Models;
using POS.Core.Services;

namespace POS.Data.Repositories;

public sealed class IngredientRepository(IDbConnectionFactory factory) : IIngredientRepository
{
    private const string IngredientSelect =
        "SELECT id, ingredient_id, purchase_date, item_name, COALESCE(unit, ''), COALESCE(quantity, 0), COALESCE(remaining_qty, quantity, 0), COALESCE(unit_price, 0), COALESCE(total_price, 0), production_date, expiry_date, opened_date, used_date, finished_date, use_reason, supplier, note, created_at, COALESCE(opened_shelf_life_days, 0), COALESCE(brand, '') FROM ingredient_tracking";

public async Task<IReadOnlyList<IngredientEntry>> GetIngredientsAsync(string? from, string? to, CancellationToken cancellationToken = default)
{
    var list = new List<IngredientEntry>();
    await using var conn = factory.CreateConnection();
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
    await using var conn = factory.CreateConnection();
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
        "WITH recipe_titles AS (" +
        "  SELECT ri.ingredient_id, GROUP_CONCAT(r.title, '|') AS titles " +
        "  FROM recipe_ingredients ri JOIN notebook_recipes r ON r.id = ri.recipe_id " +
        "  WHERE ri.ingredient_id IS NOT NULL GROUP BY ri.ingredient_id" +
        "), lot_stats AS (" +
        "  SELECT ingredient_id, MAX(purchase_date) AS last_purchase_date, COUNT(*) AS tracking_count, " +
        "    SUM(CASE WHEN (finished_date IS NULL OR TRIM(finished_date) = '') AND TRIM(COALESCE(opened_date, '')) <> '' THEN 1 ELSE 0 END) AS opened_count " +
        "  FROM ingredient_tracking WHERE ingredient_id IS NOT NULL GROUP BY ingredient_id" +
        "), active_expiry AS (" +
        "  SELECT ingredient_id, expiry_date FROM (" +
        "    SELECT ingredient_id, expiry_date, ROW_NUMBER() OVER (PARTITION BY ingredient_id ORDER BY COALESCE(purchase_date, '') DESC, id DESC) AS rn " +
        "    FROM ingredient_tracking WHERE ingredient_id IS NOT NULL AND finished_date IS NULL" +
        "  ) WHERE rn = 1" +
        "), latest_price AS (" +
        "  SELECT ingredient_id, unit_price, unit FROM (" +
        "    SELECT ingredient_id, unit_price, unit, ROW_NUMBER() OVER (PARTITION BY ingredient_id ORDER BY COALESCE(purchase_date, '') DESC, id DESC) AS rn " +
        "    FROM ingredient_tracking WHERE ingredient_id IS NOT NULL AND quantity > 0 AND unit_price >= 0 AND TRIM(COALESCE(unit, '')) <> ''" +
        "  ) WHERE rn = 1" +
        ") " +
        "SELECT i.id, i.name, COALESCE(i.unit, ''), COALESCE(rt.titles, ''), ls.last_purchase_date, ae.expiry_date, " +
        "COALESCE(ls.tracking_count, 0), lp.unit_price, lp.unit, COALESCE(i.sku, ''), COALESCE(i.brand, ''), " +
        "COALESCE(i.category, ''), COALESCE(i.storage, ''), COALESCE(i.note, ''), COALESCE(i.min_stock, 0), " +
        "COALESCE(i.opened_shelf_life_days, 0), COALESCE(ls.opened_count, 0) " +
        "FROM ingredients i " +
        "LEFT JOIN recipe_titles rt ON rt.ingredient_id = i.id " +
        "LEFT JOIN lot_stats ls ON ls.ingredient_id = i.id " +
        "LEFT JOIN active_expiry ae ON ae.ingredient_id = i.id " +
        "LEFT JOIN latest_price lp ON lp.ingredient_id = i.id " +
        "ORDER BY i.name COLLATE NOCASE";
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
            Sku = reader.IsDBNull(9) || string.IsNullOrWhiteSpace(reader.GetString(9)) ? null : reader.GetString(9).Trim(),
            Brand = reader.IsDBNull(10) || string.IsNullOrWhiteSpace(reader.GetString(10)) ? null : reader.GetString(10).Trim(),
            Category = reader.IsDBNull(11) || string.IsNullOrWhiteSpace(reader.GetString(11)) ? null : reader.GetString(11).Trim(),
            Storage = reader.IsDBNull(12) || string.IsNullOrWhiteSpace(reader.GetString(12)) ? null : reader.GetString(12).Trim(),
            Note = reader.IsDBNull(13) || string.IsNullOrWhiteSpace(reader.GetString(13)) ? null : reader.GetString(13).Trim(),
            MinStock = reader.IsDBNull(14) ? 0m : reader.GetDecimal(14),
            OpenedShelfLifeDays = reader.IsDBNull(15) ? 0m : reader.GetDecimal(15),
            OpenedCount = reader.IsDBNull(16) ? 0 : reader.GetInt32(16),
            Conversions = conversions.TryGetValue(reader.GetInt32(0), out var conv)
                ? conv
                : new List<IngredientConversion>()
        });
    }
    await reader.DisposeAsync().ConfigureAwait(false);
    await POS.Data.Services.IngredientCostAverager.ApplyAsync(conn, list, cancellationToken).ConfigureAwait(false);
    return list;
}

public async Task<int> CountAsync(CancellationToken cancellationToken = default)
{
    await using var conn = factory.CreateConnection();
    await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
    await using var cmd = conn.CreateTextCommand("SELECT COUNT(*) FROM ingredients");
    return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0);
}
public async Task<bool> ReplaceIngredientConversionsAsync(int ingredientId, IReadOnlyList<IngredientConversion> conversions, CancellationToken cancellationToken = default)
{
    await using var conn = factory.CreateConnection();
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
    await using var conn = factory.CreateConnection();
    await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
    entry.IngredientId = await ResolveIngredientIdAsync(conn, entry, cancellationToken).ConfigureAwait(false);
    await using var cmd = conn.CreateTextCommand(
        "INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, production_date, expiry_date, opened_date, opened_shelf_life_days, used_date, finished_date, use_reason, supplier, note, brand) " +
        "VALUES (@IngredientId, @PurchaseDate, @ItemName, @Unit, @Quantity, @RemainingQty, @UnitPrice, @TotalPrice, @ProductionDate, @ExpiryDate, @OpenedDate, @OpenedShelfLifeDays, @UsedDate, @FinishedDate, @UseReason, @Supplier, @Note, @Brand) RETURNING id");
    BindIngredient(cmd, entry);
    entry.Id = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
    entry.CreatedAt = DateTime.Now;
    return entry;
}

public async Task<bool> UpdateIngredientAsync(IngredientEntry entry, CancellationToken cancellationToken = default)
{
    await using var conn = factory.CreateConnection();
    await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
    entry.IngredientId = await ResolveIngredientIdAsync(conn, entry, cancellationToken).ConfigureAwait(false);
    await using var cmd = conn.CreateTextCommand(
        "UPDATE ingredient_tracking SET ingredient_id = @IngredientId, purchase_date = @PurchaseDate, item_name = @ItemName, unit = @Unit, quantity = @Quantity, remaining_qty = @RemainingQty, unit_price = @UnitPrice, total_price = @TotalPrice, production_date = @ProductionDate, expiry_date = @ExpiryDate, opened_date = @OpenedDate, opened_shelf_life_days = @OpenedShelfLifeDays, used_date = @UsedDate, finished_date = @FinishedDate, use_reason = @UseReason, supplier = @Supplier, note = @Note, brand = @Brand WHERE id = @Id");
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
    insert.Parameters.AddWithValue("@Unit", StandardizeUnit(entry.Unit));
    entry.IngredientId = Convert.ToInt32(await insert.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
    entry.ItemName = name;
    return entry.IngredientId.Value;
}

public async Task<bool> UpsertIngredientConversionAsync(int ingredientId, string fromUnit, string toUnit, decimal factor, CancellationToken cancellationToken = default)
{
    await using var conn = factory.CreateConnection();
    await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
    await using var tx = await conn.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
    await using (var del = conn.CreateTextCommand("DELETE FROM ingredient_conversions WHERE ingredient_id = @Id AND lower(trim(from_unit)) = lower(trim(@From))"))
    {
        del.Transaction = tx;
        del.Parameters.AddWithValue("@Id", ingredientId);
        del.Parameters.AddWithValue("@From", fromUnit);
        await del.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
    await using (var ins = conn.CreateTextCommand("INSERT INTO ingredient_conversions (ingredient_id, from_unit, to_unit, factor) VALUES (@Id, @From, @To, @Factor)"))
    {
        ins.Transaction = tx;
        ins.Parameters.AddWithValue("@Id", ingredientId);
        ins.Parameters.AddWithValue("@From", StandardizeUnit(fromUnit));
        ins.Parameters.AddWithValue("@To", StandardizeUnit(toUnit));
        ins.Parameters.AddWithValue("@Factor", factor);
        await ins.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
    await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
    return true;
}
public async Task<int?> OpenIngredientAsync(int id, decimal openQty, string openedDate, decimal shelfLifeDays, string? expiryDate, CancellationToken cancellationToken = default)
{
    await using var conn = factory.CreateConnection();
    await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
    await using var tx = await conn.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
    string? itemName, unit, purchaseDate, productionDate, oldExpiry, supplier, note;
    decimal quantity, remaining, unitPrice, totalPrice;
    await using (var read = conn.CreateTextCommand(
        "SELECT item_name, COALESCE(unit, ''), purchase_date, production_date, expiry_date, supplier, note, COALESCE(quantity, 0), COALESCE(remaining_qty, quantity, 0), COALESCE(unit_price, 0), COALESCE(total_price, 0) FROM ingredient_tracking WHERE id = @Id"))
    {
        read.Transaction = tx;
        read.Parameters.AddWithValue("@Id", id);
        await using var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) return null;
        itemName = reader.GetString(0);
        unit = reader.GetString(1);
        purchaseDate = reader.IsDBNull(2) ? null : reader.GetString(2);
        productionDate = reader.IsDBNull(3) ? null : reader.GetString(3);
        oldExpiry = reader.IsDBNull(4) ? null : reader.GetString(4);
        supplier = reader.IsDBNull(5) ? null : reader.GetString(5);
        note = reader.IsDBNull(6) ? null : reader.GetString(6);
        quantity = reader.GetDecimal(7);
        remaining = reader.IsDBNull(8) ? quantity : reader.GetDecimal(8);
        unitPrice = reader.GetDecimal(9);
        totalPrice = reader.GetDecimal(10);
    }
    if (openQty <= 0m || openQty > remaining) return null;
    var newExpiry = oldExpiry;
    var rest = remaining - openQty;
    if (rest <= 0m)
    {
        await using var convert = conn.CreateTextCommand(
            "UPDATE ingredient_tracking SET opened_date = @Opened, opened_shelf_life_days = @Days, expiry_date = @Expiry, quantity = @Qty, remaining_qty = @Qty, total_price = @Total WHERE id = @Id");
        convert.Transaction = tx;
        convert.Parameters.AddWithValue("@Opened", openedDate);
        convert.Parameters.AddWithValue("@Days", Math.Max(0m, shelfLifeDays));
        convert.Parameters.AddWithValue("@Expiry", (object?)NullIfBlank(newExpiry) ?? DBNull.Value);
        convert.Parameters.AddWithValue("@Qty", remaining);
        convert.Parameters.AddWithValue("@Total", Math.Max(0m, totalPrice));
        convert.Parameters.AddWithValue("@Id", id);
        await convert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
        return id;
    }
    await using (var shrink = conn.CreateTextCommand(
        "UPDATE ingredient_tracking SET quantity = @Qty, remaining_qty = @Qty, total_price = @Total, opened_date = NULL, opened_shelf_life_days = 0 WHERE id = @Id"))
    {
        shrink.Transaction = tx;
        shrink.Parameters.AddWithValue("@Qty", rest);
        shrink.Parameters.AddWithValue("@Total", Math.Round(rest * unitPrice, 0));
        shrink.Parameters.AddWithValue("@Id", id);
        await shrink.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
    await using var insert = conn.CreateTextCommand(
        "INSERT INTO ingredient_tracking (ingredient_id, purchase_date, item_name, unit, quantity, remaining_qty, unit_price, total_price, production_date, expiry_date, opened_date, opened_shelf_life_days, supplier, note, brand, created_at) " +
        "SELECT ingredient_id, @PurchaseDate, @ItemName, @Unit, @Qty, @Qty, @UnitPrice, @Total, @ProductionDate, @Expiry, @Opened, @Days, @Supplier, @Note, brand, datetime('now') FROM ingredient_tracking WHERE id = @Id RETURNING id");
    insert.Transaction = tx;
    insert.Parameters.AddWithValue("@PurchaseDate", (object?)NullIfBlank(purchaseDate) ?? DBNull.Value);
    insert.Parameters.AddWithValue("@ItemName", itemName);
    insert.Parameters.AddWithValue("@Unit", unit);
    insert.Parameters.AddWithValue("@Qty", openQty);
    insert.Parameters.AddWithValue("@UnitPrice", unitPrice);
    insert.Parameters.AddWithValue("@Total", Math.Round(openQty * unitPrice, 0));
    insert.Parameters.AddWithValue("@ProductionDate", (object?)NullIfBlank(productionDate) ?? DBNull.Value);
    insert.Parameters.AddWithValue("@Expiry", (object?)NullIfBlank(newExpiry) ?? DBNull.Value);
    insert.Parameters.AddWithValue("@Opened", openedDate);
    insert.Parameters.AddWithValue("@Days", Math.Max(0m, shelfLifeDays));
    insert.Parameters.AddWithValue("@Supplier", (object?)NullIfBlank(supplier) ?? DBNull.Value);
    insert.Parameters.AddWithValue("@Note", (object?)NullIfBlank(note) ?? DBNull.Value);
    insert.Parameters.AddWithValue("@Id", id);
    var newId = Convert.ToInt32(await insert.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
    await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
    return newId;
}
public async Task<int> CountLowStockAsync(string today, CancellationToken cancellationToken = default)
{
    await using var conn = factory.CreateConnection();
    await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
    await using var cmd = conn.CreateTextCommand(
        "SELECT COUNT(*) FROM ingredients i WHERE COALESCE(i.min_stock, 0) > 0 AND " +
        "(SELECT COALESCE(SUM(COALESCE(t.remaining_qty, t.quantity, 0)), 0) FROM ingredient_tracking t " +
        " WHERE t.ingredient_id = i.id AND (t.finished_date IS NULL OR TRIM(t.finished_date) = '') " +
        " AND (t.expiry_date IS NULL OR TRIM(t.expiry_date) = '' OR t.expiry_date >= @Today)) <= i.min_stock");
    cmd.Parameters.AddWithValue("@Today", today);
    return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0);
}
public async Task<bool> UpdateIngredientInfoAsync(int id, string name, string unit, string? sku, string? brand, string? category, string? storage, string? note, decimal minStock = 0, decimal openedShelfLifeDays = 0, CancellationToken cancellationToken = default)
{
    await using var conn = factory.CreateConnection();
    await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
    await using (var cmd = conn.CreateTextCommand("UPDATE ingredients SET name = @Name, unit = @Unit, sku = @Sku, brand = @Brand, category = @Category, storage = @Storage, note = @Note, min_stock = @MinStock, opened_shelf_life_days = @OpenedShelfLifeDays WHERE id = @Id"))
    {
        cmd.Parameters.AddWithValue("@OpenedShelfLifeDays", Math.Max(0m, openedShelfLifeDays));
        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@Unit", unit);
        cmd.Parameters.AddWithValue("@Sku", (object?)NullIfBlank(sku) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Brand", (object?)NullIfBlank(brand) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Category", (object?)NullIfBlank(category) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Storage", (object?)NullIfBlank(storage) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Note", (object?)NullIfBlank(note) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@MinStock", Math.Max(0m, minStock));
        cmd.Parameters.AddWithValue("@Id", id);
        if (await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0) return false;
    }
    await using (var sync = conn.CreateTextCommand("UPDATE ingredient_tracking SET item_name = @Name WHERE ingredient_id = @Id"))
    {
        sync.Parameters.AddWithValue("@Name", name);
        sync.Parameters.AddWithValue("@Id", id);
        await sync.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
    return true;
}
public async Task DeleteIngredientAsync(int id, CancellationToken cancellationToken = default)
{
    await using var conn = factory.CreateConnection();
    await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
    await using var cmd = conn.CreateTextCommand("DELETE FROM ingredient_tracking WHERE id = @Id");
    cmd.Parameters.AddWithValue("@Id", id);
    await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
}

public async Task<bool> FinishIngredientAsync(int id, string finishedDate, CancellationToken cancellationToken = default)
{
    await using var conn = factory.CreateConnection();
    await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
    await using var cmd = conn.CreateTextCommand(
        "UPDATE ingredient_tracking SET remaining_qty = 0, finished_date = @Finished, used_date = COALESCE(NULLIF(TRIM(COALESCE(used_date, '')), ''), @Finished) WHERE id = @Id");
    cmd.Parameters.AddWithValue("@Finished", finishedDate);
    cmd.Parameters.AddWithValue("@Id", id);
    return await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
}

public async Task<bool> DeleteCatalogIngredientAsync(int id, CancellationToken cancellationToken = default)
{
    await using var conn = factory.CreateConnection();
    await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
    await using var tx = await conn.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
    foreach (var sql in new[]
    {
        "DELETE FROM recipe_ingredients WHERE ingredient_id = @Id",
        "DELETE FROM ingredient_tracking WHERE ingredient_id = @Id",
        "DELETE FROM ingredient_conversions WHERE ingredient_id = @Id"
    })
    {
        await using var cleanup = conn.CreateTextCommand(sql);
        cleanup.Transaction = tx;
        cleanup.Parameters.AddWithValue("@Id", id);
        await cleanup.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
    int deleted;
    await using (var cmd = conn.CreateTextCommand("DELETE FROM ingredients WHERE id = @Id"))
    {
        cmd.Transaction = tx;
        cmd.Parameters.AddWithValue("@Id", id);
        deleted = await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
    await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
    return deleted > 0;
}

public async Task<bool> UpdateIngredientMasterAsync(int id, string name, string unit, string? sku, string? brand, string? category, string? storage, string? note, decimal? minStock, decimal? openedShelfLifeDays, CancellationToken cancellationToken = default)
{
    await using var conn = factory.CreateConnection();
    await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
    await using var tx = await conn.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
    await using (var cmd = conn.CreateTextCommand(
        "UPDATE ingredients SET name = @Name, unit = COALESCE(NULLIF(@Unit, ''), unit), " +
        "sku = COALESCE(NULLIF(@Sku, ''), sku), brand = COALESCE(NULLIF(@Brand, ''), brand), " +
        "category = COALESCE(NULLIF(@Category, ''), category), storage = COALESCE(NULLIF(@Storage, ''), storage), " +
        "note = COALESCE(NULLIF(@Note, ''), note), " +
        "min_stock = COALESCE(@MinStock, min_stock), opened_shelf_life_days = COALESCE(@OpenedDays, opened_shelf_life_days) WHERE id = @Id"))
    {
        cmd.Transaction = tx;
        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@Unit", unit);
        cmd.Parameters.AddWithValue("@Sku", (object?)NullIfBlank(sku) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Brand", (object?)NullIfBlank(brand) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Category", (object?)NullIfBlank(category) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Storage", (object?)NullIfBlank(storage) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Note", (object?)NullIfBlank(note) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@MinStock", (object?)minStock ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@OpenedDays", (object?)openedShelfLifeDays ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Id", id);
        if (await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 0) return false;
    }
    await using (var sync = conn.CreateTextCommand("UPDATE ingredient_tracking SET item_name = @Name WHERE ingredient_id = @Id"))
    {
        sync.Transaction = tx;
        sync.Parameters.AddWithValue("@Name", name);
        sync.Parameters.AddWithValue("@Id", id);
        await sync.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
    await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
    return true;
}

private static void BindIngredient(DbCommand cmd, IngredientEntry entry)
{
    cmd.Parameters.AddWithValue("@IngredientId", (object?)entry.IngredientId ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@PurchaseDate", (object?)NullIfBlank(entry.PurchaseDate) ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@ItemName", entry.ItemName ?? "");
    cmd.Parameters.AddWithValue("@Unit", StandardizeUnit(entry.Unit));
    cmd.Parameters.AddWithValue("@Quantity", entry.Quantity);
    cmd.Parameters.AddWithValue("@RemainingQty", entry.RemainingQty ?? entry.Quantity);
    cmd.Parameters.AddWithValue("@UnitPrice", entry.UnitPrice);
    cmd.Parameters.AddWithValue("@TotalPrice", entry.TotalPrice);
    cmd.Parameters.AddWithValue("@ProductionDate", (object?)NullIfBlank(entry.ProductionDate) ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@ExpiryDate", (object?)NullIfBlank(entry.ExpiryDate) ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@OpenedDate", (object?)NullIfBlank(entry.OpenedDate) ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@OpenedShelfLifeDays", Math.Max(0m, entry.OpenedShelfLifeDays));
    cmd.Parameters.AddWithValue("@UsedDate", (object?)NullIfBlank(entry.UsedDate) ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@FinishedDate", (object?)NullIfBlank(entry.FinishedDate) ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@UseReason", (object?)NullIfBlank(entry.UseReason) ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@Supplier", (object?)NullIfBlank(entry.Supplier) ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@Note", (object?)NullIfBlank(entry.Note) ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@Brand", (object?)NullIfBlank(entry.Brand) ?? DBNull.Value);
}

private static IngredientEntry MapIngredient(DbDataReader reader) => new()
{
    Id = reader.GetInt32(0),
    IngredientId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
    PurchaseDate = reader.IsDBNull(2) ? null : reader.GetString(2),
    ItemName = reader.GetString(3),
    Unit = reader.GetString(4),
    Quantity = reader.GetDecimal(5),
    RemainingQty = reader.IsDBNull(6) ? reader.GetDecimal(5) : reader.GetDecimal(6),
    UnitPrice = reader.GetDecimal(7),
    TotalPrice = reader.GetDecimal(8),
    ProductionDate = reader.IsDBNull(9) ? null : reader.GetString(9),
    ExpiryDate = reader.IsDBNull(10) ? null : reader.GetString(10),
    OpenedDate = reader.IsDBNull(11) ? null : reader.GetString(11),
    UsedDate = reader.IsDBNull(12) ? null : reader.GetString(12),
    FinishedDate = reader.IsDBNull(13) ? null : reader.GetString(13),
    UseReason = reader.IsDBNull(14) ? null : reader.GetString(14),
    Supplier = reader.IsDBNull(15) ? null : reader.GetString(15),
    Note = reader.IsDBNull(16) ? null : reader.GetString(16),
    CreatedAt = reader.ReadDateTime(17),
    OpenedShelfLifeDays = reader.FieldCount > 18 && !reader.IsDBNull(18) ? reader.GetDecimal(18) : 0m,
    Brand = reader.FieldCount > 19 && !reader.IsDBNull(19) && !string.IsNullOrWhiteSpace(reader.GetString(19)) ? reader.GetString(19).Trim() : null
};
    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string StandardizeUnit(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        return StandardMeasurement.TryStandardize(value, out var code) ? code : value.Trim();
    }
}

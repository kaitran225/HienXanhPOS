using System.Data.Common;
using POS.Data;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Data.Repositories;

public sealed class MenuItemRepository : IMenuItemRepository
{
    private readonly IDbConnectionFactory _factory;

    public MenuItemRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<IReadOnlyList<MenuItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = new List<MenuItem>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT id, name, sell_price, cost_price, image, category_id, cost_override, image_path FROM menu_items ORDER BY id ASC");
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(MapMenuItem(reader));
        return list;
    }

    public async Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT COUNT(*) FROM menu_items");
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0);
    }
    public async Task<MenuItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT id, name, sell_price, cost_price, image, category_id, cost_override, image_path FROM menu_items WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return MapMenuItem(reader);
        return null;
    }

    public async Task AddAsync(MenuItem menuItem, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "INSERT INTO menu_items (name, sell_price, image, category_id, cost_price, cost_override, image_path) VALUES (@Name, @SellPrice, @Image, @CategoryId, @CostPrice, @CostOverride, @ImagePath) RETURNING id");
        cmd.Parameters.AddWithValue("@Name", menuItem.Name ?? "");
        cmd.Parameters.AddWithValue("@SellPrice", menuItem.SellPrice);
        cmd.Parameters.AddWithValue("@CostPrice", (object?)menuItem.CostPrice ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CostOverride", (object?)menuItem.CostOverride ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Image", (object?)menuItem.Image ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CategoryId", menuItem.CategoryId);
        cmd.Parameters.AddWithValue("@ImagePath", string.IsNullOrWhiteSpace(menuItem.ImagePath) ? DBNull.Value : menuItem.ImagePath.Trim());
        menuItem.Id = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0);
        await using (var link = conn.CreateTextCommand("INSERT OR IGNORE INTO menu_item_option_groups (menu_item_id, option_group_id) SELECT @Id, id FROM product_option_groups"))
        {
            link.Parameters.AddWithValue("@Id", menuItem.Id);
            await link.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task UpdateAsync(MenuItem menuItem, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "UPDATE menu_items SET name = @Name, sell_price = @SellPrice, image = @Image, category_id = @CategoryId, cost_override = @CostOverride, image_path = @ImagePath WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Name", menuItem.Name ?? "");
        cmd.Parameters.AddWithValue("@SellPrice", menuItem.SellPrice);
        cmd.Parameters.AddWithValue("@CostOverride", (object?)menuItem.CostOverride ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Image", (object?)menuItem.Image ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CategoryId", menuItem.CategoryId);
        cmd.Parameters.AddWithValue("@ImagePath", string.IsNullOrWhiteSpace(menuItem.ImagePath) ? DBNull.Value : menuItem.ImagePath.Trim());
        cmd.Parameters.AddWithValue("@Id", menuItem.Id);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }


    public async Task DeleteAsync(int menuItemId, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("DELETE FROM menu_items WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Id", menuItemId);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static MenuItem MapMenuItem(DbDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        Name = reader.GetString(1),
        SellPrice = reader.GetDecimal(2),
        CostPrice = reader.IsDBNull(3) ? null : reader.GetDecimal(3),
        Image = reader.IsDBNull(4) ? null : (byte[]?)reader.GetValue(4),
        CategoryId = reader.GetInt32(5),
        CostOverride = reader.FieldCount > 6 && !reader.IsDBNull(6) ? reader.GetDecimal(6) : null,
        ImagePath = reader.FieldCount > 7 && !reader.IsDBNull(7) ? reader.GetString(7) : null
    };
}

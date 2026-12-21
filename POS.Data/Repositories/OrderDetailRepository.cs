using System.Data.Common;
using POS.Data;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Data.Repositories;

public sealed class OrderDetailRepository : IOrderDetailRepository
{
    private readonly IDbConnectionFactory _factory;

    public OrderDetailRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<IReadOnlyList<OrderDetail>> GetByOrderIdAsync(int orderId, CancellationToken cancellationToken = default)
    {
        var list = new List<OrderDetail>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT id, order_id, menu_item_id, quantity, price, is_combo, item_name FROM order_details WHERE order_id = @OrderId");
        cmd.Parameters.AddWithValue("@OrderId", orderId);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(new OrderDetail
            {
                Id = reader.GetInt32(0),
                OrderId = reader.GetInt32(1),
                MenuItemId = reader.GetInt32(2),
                Quantity = reader.GetInt32(3),
                Price = reader.GetDecimal(4),
                IsCombo = reader.GetBooleanCompat(5),
                ItemName = reader.FieldCount > 6 && !reader.IsDBNull(6) ? reader.GetString(6) : null
            });
        return list;
    }

    public async Task<IReadOnlyList<OrderDetail>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = new List<OrderDetail>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT id, order_id, menu_item_id, quantity, price, is_combo, item_name FROM order_details ORDER BY order_id, id");
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(new OrderDetail
            {
                Id = reader.GetInt32(0),
                OrderId = reader.GetInt32(1),
                MenuItemId = reader.GetInt32(2),
                Quantity = reader.GetInt32(3),
                Price = reader.GetDecimal(4),
                IsCombo = reader.GetBooleanCompat(5),
                ItemName = reader.FieldCount > 6 && !reader.IsDBNull(6) ? reader.GetString(6) : null
            });
        return list;
    }
}

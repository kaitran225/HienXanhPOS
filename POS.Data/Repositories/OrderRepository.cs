using System.Data.Common;
using POS.Data;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Data.Repositories;

public sealed class OrderRepository : IOrderRepository
{
    private readonly IDbConnectionFactory _factory;

    public OrderRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<IReadOnlyList<Order>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = new List<Order>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT id, total_price, phone_number, customer_id, created_at, note, COALESCE(kitchen_status, 'pending'), table_id, COALESCE(service_type, 'Dine-in'), delivery_address, COALESCE(delivery_fee, 0), COALESCE(subtotal, 0), COALESCE(discount_amount, 0), COALESCE(tax_amount, 0), COALESCE(payment_method, 'Cash'), COALESCE(amount_paid, 0), COALESCE(change_amount, 0), COALESCE(points_redeemed, 0), coupon_code FROM orders ORDER BY created_at DESC");
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(MapOrder(reader));
        return list;
    }

    public async Task<IReadOnlyList<Order>> GetByKitchenStatusAsync(string status, CancellationToken cancellationToken = default)
    {
        var list = new List<Order>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT id, total_price, phone_number, customer_id, created_at, note, COALESCE(kitchen_status, 'pending'), table_id, COALESCE(service_type, 'Dine-in'), delivery_address, COALESCE(delivery_fee, 0), COALESCE(subtotal, 0), COALESCE(discount_amount, 0), COALESCE(tax_amount, 0), COALESCE(payment_method, 'Cash'), COALESCE(amount_paid, 0), COALESCE(change_amount, 0), COALESCE(points_redeemed, 0), coupon_code FROM orders WHERE COALESCE(kitchen_status, 'pending') = @Status ORDER BY created_at ASC");
        cmd.Parameters.AddWithValue("@Status", status);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(MapOrder(reader));
        return list;
    }

    public async Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT id, total_price, phone_number, customer_id, created_at, note, COALESCE(kitchen_status, 'pending'), table_id, COALESCE(service_type, 'Dine-in'), delivery_address, COALESCE(delivery_fee, 0), COALESCE(subtotal, 0), COALESCE(discount_amount, 0), COALESCE(tax_amount, 0), COALESCE(payment_method, 'Cash'), COALESCE(amount_paid, 0), COALESCE(change_amount, 0), COALESCE(points_redeemed, 0), coupon_code FROM orders WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return MapOrder(reader);
        return null;
    }

    public async Task<int> AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "INSERT INTO orders (total_price, phone_number, customer_id, note, table_id, service_type, delivery_address, delivery_fee, created_at, kitchen_status) VALUES (@TotalPrice, @PhoneNumber, @CustomerId, @Note, @TableId, @ServiceType, @DeliveryAddress, @DeliveryFee, datetime('now'), 'pending') RETURNING id");
        cmd.Parameters.AddWithValue("@TotalPrice", order.TotalPrice);
        cmd.Parameters.AddWithValue("@PhoneNumber", (object?)order.PhoneNumber ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CustomerId", (object?)order.CustomerId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Note", (object?)order.Note ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@TableId", (object?)order.TableId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ServiceType", order.ServiceType ?? "Dine-in");
        cmd.Parameters.AddWithValue("@DeliveryAddress", (object?)order.DeliveryAddress ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@DeliveryFee", order.DeliveryFee);
        var id = await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt32(id);
    }

    public async Task UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "UPDATE orders SET total_price = @TotalPrice, phone_number = @PhoneNumber, customer_id = @CustomerId, note = @Note WHERE id = @Id");
        cmd.Parameters.AddWithValue("@TotalPrice", order.TotalPrice);
        cmd.Parameters.AddWithValue("@PhoneNumber", (object?)order.PhoneNumber ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CustomerId", (object?)order.CustomerId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Note", (object?)order.Note ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Id", order.Id);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task DeleteAsync(int orderId, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("DELETE FROM orders WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Id", orderId);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task UpdateKitchenStatusAsync(int orderId, string status, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("UPDATE orders SET kitchen_status = @Status WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Status", status);
        cmd.Parameters.AddWithValue("@Id", orderId);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static Order MapOrder(DbDataReader reader)
    {
        var o = new Order
        {
            Id = reader.GetInt32(0),
            TotalPrice = reader.GetDecimal(1),
            PhoneNumber = reader.IsDBNull(2) ? null : reader.GetString(2),
            CustomerId = reader.IsDBNull(3) ? null : reader.GetInt32(3),
            CreatedAt = reader.ReadDateTime(4),
            Note = reader.IsDBNull(5) ? null : reader.GetString(5),
            KitchenStatus = reader.IsDBNull(6) ? "pending" : reader.GetString(6)
        };
        if (reader.FieldCount > 7) o.TableId = reader.IsDBNull(7) ? null : reader.GetInt32(7);
        if (reader.FieldCount > 8) o.ServiceType = reader.IsDBNull(8) ? "Dine-in" : reader.GetString(8);
        if (reader.FieldCount > 9) o.DeliveryAddress = reader.IsDBNull(9) ? null : reader.GetString(9);
        if (reader.FieldCount > 10) o.DeliveryFee = reader.GetDecimal(10);
        if (reader.FieldCount > 11) o.Subtotal = reader.GetDecimal(11);
        if (reader.FieldCount > 12) o.DiscountAmount = reader.GetDecimal(12);
        if (reader.FieldCount > 13) o.TaxAmount = reader.GetDecimal(13);
        if (reader.FieldCount > 14) o.PaymentMethod = reader.IsDBNull(14) ? "Cash" : reader.GetString(14);
        if (reader.FieldCount > 15) o.AmountPaid = reader.GetDecimal(15);
        if (reader.FieldCount > 16) o.ChangeAmount = reader.GetDecimal(16);
        if (reader.FieldCount > 17) o.PointsRedeemed = reader.GetInt32(17);
        if (reader.FieldCount > 18) o.CouponCode = reader.IsDBNull(18) ? null : reader.GetString(18);
        return o;
    }
}

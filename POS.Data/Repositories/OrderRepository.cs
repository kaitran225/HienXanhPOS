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
        await using var cmd = conn.CreateTextCommand("SELECT id, total_price, phone_number, customer_id, created_at, note, COALESCE(kitchen_status, 'pending'), table_id, COALESCE(service_type, 'Dine-in'), delivery_address, COALESCE(delivery_fee, 0), COALESCE(subtotal, 0), COALESCE(discount_amount, 0), COALESCE(tax_amount, 0), COALESCE(payment_method, 'Cash'), COALESCE(amount_paid, 0), COALESCE(change_amount, 0), COALESCE(points_redeemed, 0), coupon_code, receipt_snapshot, client_request_id, request_fingerprint FROM orders ORDER BY created_at DESC");
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(MapOrder(reader));
        return list;
    }


    public async Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT id, total_price, phone_number, customer_id, created_at, note, COALESCE(kitchen_status, 'pending'), table_id, COALESCE(service_type, 'Dine-in'), delivery_address, COALESCE(delivery_fee, 0), COALESCE(subtotal, 0), COALESCE(discount_amount, 0), COALESCE(tax_amount, 0), COALESCE(payment_method, 'Cash'), COALESCE(amount_paid, 0), COALESCE(change_amount, 0), COALESCE(points_redeemed, 0), coupon_code, receipt_snapshot, client_request_id, request_fingerprint FROM orders WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return MapOrder(reader);
        return null;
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
        if (reader.FieldCount > 19) o.ReceiptSnapshot = reader.IsDBNull(19) ? null : reader.GetString(19);
        if (reader.FieldCount > 20) o.ClientRequestId = reader.IsDBNull(20) ? null : reader.GetString(20);
        if (reader.FieldCount > 21) o.RequestFingerprint = reader.IsDBNull(21) ? null : reader.GetString(21);
        return o;
    }
}

using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Data.Repositories;

/// <summary>
/// Atomic checkout used by the web/mobile surface. Writes the order, its lines,
/// options, stock decrement, table occupancy, customer loyalty and audit entry in
/// one SQLite transaction so a failed sale never leaves half a bill behind.
/// </summary>
public sealed class CheckoutRepository : ICheckoutRepository
{
    private readonly IDbConnectionFactory _factory;
    private readonly IConfiguration _config;

    public CheckoutRepository(IDbConnectionFactory factory, IConfiguration config)
    {
        _factory = factory;
        _config = config;
    }

    public async Task<CheckoutResult> CompleteSaleAsync(CheckoutRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Lines is null || request.Lines.Count == 0)
            throw new InvalidOperationException("Đơn hàng chưa có sản phẩm.");
        if (request.Lines.Any(l => l.Quantity <= 0))
            throw new InvalidOperationException("Số lượng sản phẩm phải lớn hơn 0.");

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var tx = await conn.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            // Resolve products and authoritative prices from the database.
            var items = new Dictionary<int, (string Name, decimal Price)>();
            foreach (var line in request.Lines)
            {
                if (items.ContainsKey(line.MenuItemId)) continue;
                await using var itemCmd = conn.CreateTextCommand("SELECT name, sell_price FROM menu_items WHERE id = @Id");
                itemCmd.Transaction = tx;
                itemCmd.Parameters.AddWithValue("@Id", line.MenuItemId);
                await using var reader = await itemCmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    throw new InvalidOperationException($"Không tìm thấy sản phẩm #{line.MenuItemId}.");
                items[line.MenuItemId] = (reader.GetString(0), reader.GetDecimal(1));
            }

            var subtotal = request.Lines.Sum(l => Math.Round(items[l.MenuItemId].Price * l.Quantity, 2));
            if (subtotal <= 0)
                throw new InvalidOperationException("Tổng tiền đơn hàng không hợp lệ.");

            // Customer lookup/creation.
            int? customerId = request.CustomerId;
            var customerPoint = 0;
            var phone = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();

            if (customerId.HasValue)
            {
                await using var cmd = conn.CreateTextCommand("SELECT id, phone_number, point FROM customer WHERE id = @Id");
                cmd.Transaction = tx;
                cmd.Parameters.AddWithValue("@Id", customerId.Value);
                await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    customerId = reader.GetInt32(0);
                    phone ??= reader.IsDBNull(1) ? null : reader.GetString(1);
                    customerPoint = reader.GetInt32(2);
                }
                else
                {
                    customerId = null;
                }
            }

            if (!customerId.HasValue && phone is not null)
            {
                await using (var cmd = conn.CreateTextCommand("SELECT id, point FROM customer WHERE phone_number = @P LIMIT 1"))
                {
                    cmd.Transaction = tx;
                    cmd.Parameters.AddWithValue("@P", phone);
                    await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                    if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        customerId = reader.GetInt32(0);
                        customerPoint = reader.GetInt32(1);
                    }
                }

                if (!customerId.HasValue && !string.IsNullOrWhiteSpace(request.CustomerName))
                {
                    await using var insert = conn.CreateTextCommand("INSERT INTO customer (name, phone_number, point) VALUES (@Name, @Phone, 0) RETURNING id");
                    insert.Transaction = tx;
                    insert.Parameters.AddWithValue("@Name", request.CustomerName!.Trim());
                    insert.Parameters.AddWithValue("@Phone", phone);
                    customerId = Convert.ToInt32(await insert.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
                    customerPoint = 0;
                }
            }

            // Coupon discount.
            var discountAmount = 0m;
            string? appliedCoupon = null;
            if (!string.IsNullOrWhiteSpace(request.CouponCode))
            {
                await using var cmd = conn.CreateTextCommand(
                    "SELECT name, percentage FROM discounts WHERE lower(trim(name)) = lower(trim(@Code)) AND is_disabled = 0 AND date(start_date) <= date('now', 'localtime') AND date(end_date) >= date('now', 'localtime') LIMIT 1");
                cmd.Transaction = tx;
                cmd.Parameters.AddWithValue("@Code", request.CouponCode!.Trim());
                await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    appliedCoupon = reader.GetString(0);
                    var pct = reader.GetDecimal(1);
                    discountAmount = Math.Round(subtotal * pct / 100m, 2);
                }
                else
                {
                    throw new InvalidOperationException("Mã giảm giá không hợp lệ hoặc đã hết hạn.");
                }
            }

            // Loyalty point redemption.
            var valuePerPoint = ParseDecimal(_config["Loyalty:ValuePerPoint"], 100m);
            var earnPerAmount = ParseDecimal(_config["Loyalty:EarnPerAmount"], 10000m);
            var earnPoints = ParseInt(_config["Loyalty:EarnPoints"], 1);
            var redeeming = 0;
            var pointsDiscount = 0m;
            if (request.RedeemPoints > 0 && customerId.HasValue && valuePerPoint > 0)
            {
                var remaining = Math.Max(0, subtotal - discountAmount);
                var maxByBill = (int)Math.Floor(remaining / valuePerPoint);
                redeeming = Math.Min(request.RedeemPoints, Math.Min(customerPoint, maxByBill));
                redeeming = Math.Max(0, redeeming);
                pointsDiscount = Math.Round(redeeming * valuePerPoint, 2);
                discountAmount += pointsDiscount;
            }

            discountAmount = Math.Min(discountAmount, subtotal);
            var taxRate = ParseDecimal(_config["Tax:Rate"], 0.1m);
            var taxAmount = Math.Round((subtotal - discountAmount) * taxRate, 2);
            var deliveryFee = Math.Max(0, request.DeliveryFee);
            var grandTotal = Math.Round(subtotal - discountAmount + taxAmount + deliveryFee, 2);
            var paymentMethod = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "Cash" : request.PaymentMethod.Trim();
            var amountPaid = request.AmountPaid > 0 ? request.AmountPaid : grandTotal;
            var changeAmount = Math.Max(0, Math.Round(amountPaid - grandTotal, 2));
            var serviceType = string.IsNullOrWhiteSpace(request.ServiceType) ? "Dine-in" : request.ServiceType.Trim();
            var earned = grandTotal > 0 && earnPerAmount > 0
                ? (int)Math.Floor(grandTotal / earnPerAmount) * earnPoints
                : 0;

            var orderId = 0;
            await using (var cmd = conn.CreateTextCommand(
                "INSERT INTO orders (total_price, phone_number, customer_id, note, table_id, service_type, delivery_address, delivery_fee, created_at, kitchen_status, subtotal, discount_amount, tax_amount, payment_method, amount_paid, change_amount, points_redeemed, coupon_code) " +
                "VALUES (@Total, @Phone, @CustomerId, @Note, @TableId, @ServiceType, @Address, @DeliveryFee, datetime('now'), 'sent', @Subtotal, @Discount, @Tax, @Method, @Paid, @Change, @Redeemed, @Coupon) RETURNING id"))
            {
                cmd.Transaction = tx;
                cmd.Parameters.AddWithValue("@Total", grandTotal);
                cmd.Parameters.AddWithValue("@Phone", (object?)phone ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@CustomerId", (object?)customerId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Note", (object?)(string.IsNullOrWhiteSpace(request.Note) ? null : request.Note!.Trim()) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TableId", (object?)request.TableId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ServiceType", serviceType);
                cmd.Parameters.AddWithValue("@Address", (object?)(string.IsNullOrWhiteSpace(request.DeliveryAddress) ? null : request.DeliveryAddress!.Trim()) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@DeliveryFee", deliveryFee);
                cmd.Parameters.AddWithValue("@Subtotal", subtotal);
                cmd.Parameters.AddWithValue("@Discount", discountAmount);
                cmd.Parameters.AddWithValue("@Tax", taxAmount);
                cmd.Parameters.AddWithValue("@Method", paymentMethod);
                cmd.Parameters.AddWithValue("@Paid", amountPaid);
                cmd.Parameters.AddWithValue("@Change", changeAmount);
                cmd.Parameters.AddWithValue("@Redeemed", redeeming);
                cmd.Parameters.AddWithValue("@Coupon", (object?)appliedCoupon ?? DBNull.Value);
                orderId = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
            }

            // Lines, options, stock decrement.
            foreach (var line in request.Lines)
            {
                var item = items[line.MenuItemId];
                var detailId = 0;
                await using (var cmd = conn.CreateTextCommand(
                    "INSERT INTO order_details (order_id, menu_item_id, quantity, price, is_combo) VALUES (@OrderId, @ItemId, @Qty, @Price, @IsCombo) RETURNING id"))
                {
                    cmd.Transaction = tx;
                    cmd.Parameters.AddWithValue("@OrderId", orderId);
                    cmd.Parameters.AddWithValue("@ItemId", line.MenuItemId);
                    cmd.Parameters.AddWithValue("@Qty", line.Quantity);
                    cmd.Parameters.AddWithValue("@Price", item.Price);
                    cmd.Parameters.AddWithValue("@IsCombo", line.IsCombo ? 1 : 0);
                    detailId = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
                }

                async Task AddOption(string type, string? value)
                {
                    if (string.IsNullOrWhiteSpace(value)) return;
                    await using var opt = conn.CreateTextCommand(
                        "INSERT INTO order_detail_options (order_detail_id, option_type, note) VALUES (@DetailId, @Type, @Note)");
                    opt.Transaction = tx;
                    opt.Parameters.AddWithValue("@DetailId", detailId);
                    opt.Parameters.AddWithValue("@Type", type);
                    opt.Parameters.AddWithValue("@Note", value!.Trim());
                    await opt.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                await AddOption("temperature", line.Temperature).ConfigureAwait(false);
                await AddOption("ice", line.Ice).ConfigureAwait(false);
                await AddOption("sugar", line.Sugar).ConfigureAwait(false);
                await AddOption("size", line.Size).ConfigureAwait(false);
                await AddOption("note", line.Note).ConfigureAwait(false);

                foreach (var optionValueId in line.OptionValueIds.Distinct())
                {
                    await using var opt = conn.CreateTextCommand(
                        "INSERT INTO order_detail_options (order_detail_id, option_type, option_value_id) VALUES (@DetailId, 'option', @ValueId)");
                    opt.Transaction = tx;
                    opt.Parameters.AddWithValue("@DetailId", detailId);
                    opt.Parameters.AddWithValue("@ValueId", optionValueId);
                    await opt.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                await using var stock = conn.CreateTextCommand(
                    "UPDATE menu_items SET quantity = CASE WHEN quantity - @Qty < 0 THEN 0 ELSE quantity - @Qty END WHERE id = @Id");
                stock.Transaction = tx;
                stock.Parameters.AddWithValue("@Qty", line.Quantity);
                stock.Parameters.AddWithValue("@Id", line.MenuItemId);
                await stock.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            if (request.TableId.HasValue)
            {
                await using var tableCmd = conn.CreateTextCommand("UPDATE tables SET status = 'occupied' WHERE id = @Id");
                tableCmd.Transaction = tx;
                tableCmd.Parameters.AddWithValue("@Id", request.TableId.Value);
                await tableCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            if (customerId.HasValue)
            {
                await using var pointsCmd = conn.CreateTextCommand(
                    "UPDATE customer SET point = MAX(0, point + @Earned - @Redeemed) WHERE id = @Id");
                pointsCmd.Transaction = tx;
                pointsCmd.Parameters.AddWithValue("@Earned", earned);
                pointsCmd.Parameters.AddWithValue("@Redeemed", redeeming);
                pointsCmd.Parameters.AddWithValue("@Id", customerId.Value);
                await pointsCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            var audit = JsonSerializer.Serialize(new
            {
                orderId,
                subtotal,
                discountAmount,
                taxAmount,
                deliveryFee,
                grandTotal,
                paymentMethod,
                serviceType,
                lineCount = request.Lines.Count,
                coupon = appliedCoupon,
                pointsRedeemed = redeeming
            });
            await using (var auditCmd = conn.CreateTextCommand(
                "INSERT INTO audit_log (username, action, entity_type, entity_id, details) VALUES (@User, 'Checkout', 'Order', @OrderId, @Details)"))
            {
                auditCmd.Transaction = tx;
                auditCmd.Parameters.AddWithValue("@User", string.IsNullOrWhiteSpace(request.Username) ? "Staff" : request.Username.Trim());
                auditCmd.Parameters.AddWithValue("@OrderId", orderId);
                auditCmd.Parameters.AddWithValue("@Details", audit);
                await auditCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await tx.CommitAsync(cancellationToken).ConfigureAwait(false);

            return new CheckoutResult
            {
                OrderId = orderId,
                Subtotal = subtotal,
                DiscountAmount = discountAmount,
                TaxAmount = taxAmount,
                DeliveryFee = deliveryFee,
                GrandTotal = grandTotal,
                AmountPaid = amountPaid,
                ChangeAmount = changeAmount,
                PaymentMethod = paymentMethod,
                PointsRedeemed = redeeming,
                PointsEarned = earned,
                CustomerId = customerId,
                CreatedAt = DateTime.Now
            };
        }
        catch
        {
            try { await tx.RollbackAsync(cancellationToken).ConfigureAwait(false); } catch { /* preserve original exception */ }
            throw;
        }
    }

    private static decimal ParseDecimal(string? raw, decimal fallback)
        => decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : fallback;

    private static int ParseInt(string? raw, int fallback)
        => int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;
}

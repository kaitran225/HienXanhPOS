using POS.Application.Abstractions;
using POS.Application.Common;
using POS.Application.Features.Checkout;
using POS.Application.Features.Orders;
using POS.Core.Contracts;
using POS.Core.Models;
using POS.Data.Persistence;

namespace POS.Data.Stores;

public sealed class SqliteOrderTransactionStore(IDbConnectionFactory factory, IBusinessClock clock) : IOrderTransactionStore
{
    public async Task<Result> UpdateAsync(EditOrderRequest request, CancellationToken ct = default)
    {
        return await SqliteTransactionRunner.ExecuteImmediateAsync(factory, async (ctx, token) =>
        {
            var payment = CheckoutPlanner.NormalizePayment(request.PaymentMethod);
            if (payment is null) return Result.Failure(new Error("validation", "Phương thức thanh toán không hợp lệ."));
            var serviceType = CheckoutPlanner.NormalizeServiceType(request.ServiceType);
            if (serviceType is null) return Result.Failure(new Error("validation", "Hình thức phục vụ không hợp lệ."));
            decimal oldSubtotal, oldDiscount, oldTax, deliveryFee;
            string? couponCode;
            int? tableId;
            await using (var orderCmd = ctx.CreateCommand("SELECT COALESCE(subtotal, 0), COALESCE(discount_amount, 0), COALESCE(tax_amount, 0), COALESCE(delivery_fee, 0), coupon_code, table_id FROM orders WHERE id = @Id"))
            {
                orderCmd.Parameters.AddWithValue("@Id", request.OrderId);
                await using var reader = await orderCmd.ExecuteReaderAsync(token).ConfigureAwait(false);
                if (!await reader.ReadAsync(token).ConfigureAwait(false))
                    return Result.Failure(new Error("not_found", "Không tìm thấy đơn hàng."));
                oldSubtotal = reader.GetDecimal(0);
                oldDiscount = reader.GetDecimal(1);
                oldTax = reader.GetDecimal(2);
                deliveryFee = reader.GetDecimal(3);
                couponCode = reader.IsDBNull(4) ? null : reader.GetString(4);
                tableId = reader.IsDBNull(5) ? null : reader.GetInt32(5);
            }
            var existing = new Dictionary<int, int>();
            await using (var linesCmd = ctx.CreateCommand("SELECT id, quantity FROM order_details WHERE order_id = @Id"))
            {
                linesCmd.Parameters.AddWithValue("@Id", request.OrderId);
                await using var reader = await linesCmd.ExecuteReaderAsync(token).ConfigureAwait(false);
                while (await reader.ReadAsync(token).ConfigureAwait(false))
                    existing[reader.GetInt32(0)] = reader.GetInt32(1);
            }
            var submitted = new Dictionary<int, OrderLineEditInput>();
            var newLines = new List<(int MenuItemId, int Quantity, decimal UnitPrice, string ItemName)>();
            foreach (var line in request.Lines ?? Array.Empty<OrderLineEditInput>())
            {
                if (line.Quantity < 0 || line.Quantity != decimal.Truncate(line.Quantity))
                    return Result.Failure(new Error("validation", "Số lượng món phải là số nguyên không âm."));
                if (line.UnitPrice < 0)
                    return Result.Failure(new Error("validation", "Đơn giá món không hợp lệ."));
                if (line.DetailId > 0)
                {
                    if (!existing.ContainsKey(line.DetailId))
                        return Result.Failure(new Error("validation", "Món trong đơn không hợp lệ."));
                    submitted[line.DetailId] = line;
                    continue;
                }
                if (line.MenuItemId <= 0 || line.Quantity <= 0)
                    return Result.Failure(new Error("validation", "Món thêm mới không hợp lệ."));
                string? itemName;
                await using (var itemCmd = ctx.CreateCommand("SELECT name FROM menu_items WHERE id = @Id"))
                {
                    itemCmd.Parameters.AddWithValue("@Id", line.MenuItemId);
                    itemName = await itemCmd.ExecuteScalarAsync(token).ConfigureAwait(false) as string;
                }
                if (string.IsNullOrWhiteSpace(itemName))
                    return Result.Failure(new Error("validation", "Không tìm thấy món thêm mới trong thực đơn."));
                newLines.Add((line.MenuItemId, (int)line.Quantity, line.UnitPrice, itemName.Trim()));
            }
            var merged = new Dictionary<int, (decimal Quantity, decimal UnitPrice)>();
            foreach (var id in existing.Keys)
            {
                var qty = existing[id];
                var price = await ReadDetailPriceAsync(ctx, id, token).ConfigureAwait(false);
                if (submitted.TryGetValue(id, out var edited)) { qty = (int)edited.Quantity; price = edited.UnitPrice; }
                if (qty > 0) merged[id] = (qty, price);
            }
            if (merged.Count == 0 && newLines.Count == 0)
                return Result.Failure(new Error("validation", "Đơn hàng phải còn ít nhất một món."));
            var subtotal = merged.Values.Sum(v => Round(v.Quantity * v.UnitPrice)) +
                newLines.Sum(l => Round(l.Quantity * l.UnitPrice));
            decimal discount = 0m;
            if (!string.IsNullOrWhiteSpace(couponCode))
            {
                var today = clock.BusinessToday().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                await using var pctCmd = ctx.CreateCommand(
                    "SELECT percentage FROM discounts WHERE lower(name) = lower(@Name) AND COALESCE(is_disabled, 0) = 0 " +
                    "AND substr(start_date, 1, 10) <= @Today AND substr(end_date, 1, 10) >= @Today LIMIT 1");
                pctCmd.Parameters.AddWithValue("@Name", couponCode.Trim());
                pctCmd.Parameters.AddWithValue("@Today", today);
                var pctValue = await pctCmd.ExecuteScalarAsync(token).ConfigureAwait(false);
                if (pctValue is null or DBNull)
                    return Result.Failure(new Error("conflict", "Mã giảm giá của đơn đã hết hiệu lực hoặc bị tắt."));
                discount = Math.Min(subtotal, Round(subtotal * Convert.ToDecimal(pctValue) / 100m));
            }
            var oldTaxable = Math.Max(0m, oldSubtotal - oldDiscount);
            var taxRate = oldTaxable > 0m ? oldTax / oldTaxable : 0m;
            var tax = Math.Max(0m, Round(Math.Max(0m, subtotal - discount) * taxRate));
            var total = Math.Max(0m, subtotal - discount + tax + deliveryFee);
            decimal refunded;
            await using (var refundedCmd = ctx.CreateCommand("SELECT COALESCE(SUM(amount), 0) FROM refunds WHERE order_id = @Id"))
            {
                refundedCmd.Parameters.AddWithValue("@Id", request.OrderId);
                refunded = Convert.ToDecimal(await refundedCmd.ExecuteScalarAsync(token).ConfigureAwait(false));
            }
            if (total < refunded)
                return Result.Failure(new Error("conflict", "Tổng đơn mới nhỏ hơn số tiền đã hoàn."));
            decimal amountPaid;
            decimal change;
            if (payment == "Cash")
            {
                amountPaid = Round(request.AmountPaid);
                if (amountPaid < total)
                    return Result.Failure(new Error("insufficient_payment", "Tiền khách đưa chưa đủ."));
                change = amountPaid - total;
            }
            else
            {
                amountPaid = total;
                change = 0m;
            }
            foreach (var pair in merged)
            {
                await using var upd = ctx.CreateCommand("UPDATE order_details SET quantity = @Q, price = @P WHERE id = @Id");
                upd.Parameters.AddWithValue("@Q", (int)pair.Value.Quantity);
                upd.Parameters.AddWithValue("@P", pair.Value.UnitPrice);
                upd.Parameters.AddWithValue("@Id", pair.Key);
                await upd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            foreach (var id in existing.Keys.Where(id => !merged.ContainsKey(id)).ToList())
            {
                await using var delOpts = ctx.CreateCommand("DELETE FROM order_detail_options WHERE order_detail_id = @Id");
                delOpts.Parameters.AddWithValue("@Id", id);
                await delOpts.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                await using var delLine = ctx.CreateCommand("DELETE FROM order_details WHERE id = @Id");
                delLine.Parameters.AddWithValue("@Id", id);
                await delLine.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            foreach (var line in newLines)
            {
                await using var insert = ctx.CreateCommand(
                    "INSERT INTO order_details (order_id, menu_item_id, quantity, price, is_combo, item_name) VALUES (@OrderId, @MenuItemId, @Qty, @Price, 0, @ItemName)");
                insert.Parameters.AddWithValue("@OrderId", request.OrderId);
                insert.Parameters.AddWithValue("@MenuItemId", line.MenuItemId);
                insert.Parameters.AddWithValue("@Qty", line.Quantity);
                insert.Parameters.AddWithValue("@Price", line.UnitPrice);
                insert.Parameters.AddWithValue("@ItemName", line.ItemName);
                await insert.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            await using (var update = ctx.CreateCommand(
                "UPDATE orders SET subtotal = @Subtotal, discount_amount = @Discount, tax_amount = @Tax, total_price = @Total, payment_method = @Payment, service_type = @Service, note = @Note, amount_paid = @Paid, change_amount = @Change, receipt_snapshot = NULL WHERE id = @Id"))
            {
                update.Parameters.AddWithValue("@Subtotal", subtotal);
                update.Parameters.AddWithValue("@Discount", discount);
                update.Parameters.AddWithValue("@Tax", tax);
                update.Parameters.AddWithValue("@Total", total);
                update.Parameters.AddWithValue("@Payment", payment);
                update.Parameters.AddWithValue("@Service", serviceType);
                update.Parameters.AddWithValue("@Note", (object?)NormalizeOptional(request.Note) ?? DBNull.Value);
                update.Parameters.AddWithValue("@Paid", amountPaid);
                update.Parameters.AddWithValue("@Change", change);
                update.Parameters.AddWithValue("@Id", request.OrderId);
                await update.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            await using (var audit = ctx.CreateCommand(
                "INSERT INTO audit_log (username, action, entity_type, entity_id, details) VALUES (@User, 'order_edit', 'order', @OrderId, @Details)"))
            {
                audit.Parameters.AddWithValue("@User", string.IsNullOrWhiteSpace(request.ActorUsername) ? "system" : request.ActorUsername);
                audit.Parameters.AddWithValue("@OrderId", request.OrderId);
                audit.Parameters.AddWithValue("@Details", $"total={total};lines={merged.Count + newLines.Count}");
                await audit.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            return Result.Success();
        }, ct).ConfigureAwait(false);
    }
    public async Task<Result> DeleteAsync(int orderId, string actorUsername, CancellationToken ct = default)
    {
        return await SqliteTransactionRunner.ExecuteImmediateAsync(factory, async (ctx, token) =>
        {
            int? tableId = null;
            await using (var orderCmd = ctx.CreateCommand("SELECT table_id FROM orders WHERE id = @Id"))
            {
                orderCmd.Parameters.AddWithValue("@Id", orderId);
                await using var reader = await orderCmd.ExecuteReaderAsync(token).ConfigureAwait(false);
                if (!await reader.ReadAsync(token).ConfigureAwait(false))
                    return Result.Failure(new Error("not_found", "Không tìm thấy đơn hàng."));
                tableId = reader.IsDBNull(0) ? null : reader.GetInt32(0);
            }
            await using (var refundCmd = ctx.CreateCommand("SELECT COUNT(*) FROM refunds WHERE order_id = @Id"))
            {
                refundCmd.Parameters.AddWithValue("@Id", orderId);
                var refunds = Convert.ToInt32(await refundCmd.ExecuteScalarAsync(token).ConfigureAwait(false));
                if (refunds > 0)
                    return Result.Failure(new Error("conflict", "Đơn hàng đã hoàn tiền, không thể xoá."));
            }
            await using (var delOpts = ctx.CreateCommand("DELETE FROM order_detail_options WHERE order_detail_id IN (SELECT id FROM order_details WHERE order_id = @Id)"))
            {
                delOpts.Parameters.AddWithValue("@Id", orderId);
                await delOpts.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            await using (var delLines = ctx.CreateCommand("DELETE FROM order_details WHERE order_id = @Id"))
            {
                delLines.Parameters.AddWithValue("@Id", orderId);
                await delLines.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            await using (var delOrder = ctx.CreateCommand("DELETE FROM orders WHERE id = @Id"))
            {
                delOrder.Parameters.AddWithValue("@Id", orderId);
                await delOrder.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            if (tableId.HasValue)
            {
                await using var tableCmd = ctx.CreateCommand("UPDATE tables SET status = 'available' WHERE id = @TableId AND NOT EXISTS (SELECT 1 FROM orders WHERE table_id = @TableId)");
                tableCmd.Parameters.AddWithValue("@TableId", tableId.Value);
                await tableCmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            await using (var audit = ctx.CreateCommand(
                "INSERT INTO audit_log (username, action, entity_type, entity_id, details) VALUES (@User, 'order_delete', 'order', @OrderId, 'deleted')"))
            {
                audit.Parameters.AddWithValue("@User", string.IsNullOrWhiteSpace(actorUsername) ? "system" : actorUsername);
                audit.Parameters.AddWithValue("@OrderId", orderId);
                await audit.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            return Result.Success();
        }, ct).ConfigureAwait(false);
    }
    private static async Task<decimal> ReadDetailPriceAsync(SqliteTransactionContext ctx, int detailId, CancellationToken token)
    {
        await using var cmd = ctx.CreateCommand("SELECT COALESCE(price, 0) FROM order_details WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Id", detailId);
        var value = await cmd.ExecuteScalarAsync(token).ConfigureAwait(false);
        return value is null or DBNull ? 0m : Convert.ToDecimal(value);
    }
    private static decimal Round(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    public async Task<Result<Refund>> RefundAsync(int orderId, decimal amount, string? method, string? reason, string actorUsername, CancellationToken ct = default)
    {
        var refunded = await SqliteTransactionRunner.ExecuteImmediateAsync(factory, async (ctx, token) =>
        {
            decimal total;
            await using (var orderCmd = ctx.CreateCommand("SELECT total_price FROM orders WHERE id = @Id"))
            {
                orderCmd.Parameters.AddWithValue("@Id", orderId);
                var value = await orderCmd.ExecuteScalarAsync(token).ConfigureAwait(false);
                if (value is null or DBNull)
                    return Result<Refund>.Failure(new Error("not_found", "Không tìm thấy đơn hàng."));
                total = Convert.ToDecimal(value);
            }
            decimal alreadyRefunded;
            await using (var sumCmd = ctx.CreateCommand("SELECT COALESCE(SUM(amount), 0) FROM refunds WHERE order_id = @Id"))
            {
                sumCmd.Parameters.AddWithValue("@Id", orderId);
                alreadyRefunded = Convert.ToDecimal(await sumCmd.ExecuteScalarAsync(token).ConfigureAwait(false));
            }
            var remaining = Math.Max(0m, total - alreadyRefunded);
            if (amount > remaining)
                return Result<Refund>.Failure(new Error("over_refund", "Số tiền hoàn vượt quá số tiền còn lại của đơn."));

            var refund = new Refund { OrderId = orderId, Amount = amount, Method = method ?? "Cash", Reason = reason, CreatedAt = clock.UtcNow };
            await using (var insert = ctx.CreateCommand(
                "INSERT INTO refunds (order_id, amount, method, reason) VALUES (@OrderId, @Amount, @Method, @Reason) RETURNING id"))
            {
                insert.Parameters.AddWithValue("@OrderId", orderId);
                insert.Parameters.AddWithValue("@Amount", amount);
                insert.Parameters.AddWithValue("@Method", refund.Method);
                insert.Parameters.AddWithValue("@Reason", (object?)reason ?? DBNull.Value);
                refund.Id = Convert.ToInt32(await insert.ExecuteScalarAsync(token).ConfigureAwait(false));
            }
            await using (var audit = ctx.CreateCommand(
                "INSERT INTO audit_log (username, action, entity_type, entity_id, details) VALUES (@User, 'refund', 'order', @OrderId, @Details)"))
            {
                audit.Parameters.AddWithValue("@User", string.IsNullOrWhiteSpace(actorUsername) ? "system" : actorUsername);
                audit.Parameters.AddWithValue("@OrderId", orderId);
                audit.Parameters.AddWithValue("@Details", $"amount={amount}");
                await audit.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            return Result<Refund>.Success(refund);
        }, ct).ConfigureAwait(false);
        return refunded;
    }
}

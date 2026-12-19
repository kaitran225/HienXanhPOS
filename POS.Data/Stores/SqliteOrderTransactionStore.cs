using POS.Application.Abstractions;
using POS.Application.Common;
using POS.Application.Features.Orders;
using POS.Core.Contracts;
using POS.Core.Models;
using POS.Data.Persistence;

namespace POS.Data.Stores;

public sealed class SqliteOrderTransactionStore(IDbConnectionFactory factory, IBusinessClock clock) : IOrderTransactionStore
{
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

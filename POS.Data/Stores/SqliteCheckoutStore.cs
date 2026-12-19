using System.Globalization;
using System.Text;
using System.Text.Json;
using POS.Application.Abstractions;
using POS.Application.Common;
using POS.Application.Features.Checkout;
using POS.Core.Contracts;
using POS.Core.Models;
using POS.Data.Persistence;

namespace POS.Data.Stores;

public sealed class SqliteCheckoutStore(
    IDbConnectionFactory factory,
    ICheckoutPlanner planner,
    IBusinessClock clock,
    CheckoutPricingSettings pricingSettings,
    CheckoutReceiptSettings receiptSettings) : ICheckoutStore
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    public async Task<Result<CheckoutExecutionResult>> ExecuteAsync(
        CheckoutRequestDto request, string actorUsername, string fingerprint, CancellationToken ct = default)
    {
        return await SqliteTransactionRunner.ExecuteImmediateAsync(factory, async (ctx, token) =>
        {
            await using (var existing = ctx.CreateCommand("SELECT request_fingerprint, receipt_snapshot FROM orders WHERE client_request_id = @Key LIMIT 1"))
            {
                existing.Parameters.AddWithValue("@Key", request.ClientRequestId!);
                await using var reader = await existing.ExecuteReaderAsync(token).ConfigureAwait(false);
                if (await reader.ReadAsync(token).ConfigureAwait(false))
                {
                    var storedFingerprint = reader.IsDBNull(0) ? null : reader.GetString(0);
                    var snapshot = reader.IsDBNull(1) ? null : reader.GetString(1);
                    await reader.DisposeAsync().ConfigureAwait(false);
                    if (!string.Equals(storedFingerprint, fingerprint, StringComparison.Ordinal))
                        return Result<CheckoutExecutionResult>.Failure(new Error("idempotency_conflict", "Mã yêu cầu đã được dùng cho đơn hàng khác."));
                    if (string.IsNullOrWhiteSpace(snapshot))
                        return Result<CheckoutExecutionResult>.Failure(new Error("idempotency_conflict", "Không thể đọc lại hoá đơn đã lưu."));
                    var saved = JsonSerializer.Deserialize<CheckoutSnapshotDto>(snapshot, WebJson)!;
                    saved.Result.OrderId = saved.Result.OrderId == 0 ? saved.Receipt.OrderId : saved.Result.OrderId;
                    return Result<CheckoutExecutionResult>.Success(new CheckoutExecutionResult(saved.Result.OrderId, true, saved.Result, saved.Receipt));
                }
            }

            var items = await LoadItemsAsync(ctx, token).ConfigureAwait(false);
            var optionGroups = await LoadOptionGroupsAsync(ctx, token).ConfigureAwait(false);
            var linkMap = await LoadOptionLinksAsync(ctx, token).ConfigureAwait(false);
            var discounts = await LoadDiscountsAsync(ctx, token).ConfigureAwait(false);
            var stock = items.ToDictionary(i => i.Id, i => i.Quantity);
            var tableNames = new Dictionary<int, string>();
            if (request.TableId is <= 0) return Result<CheckoutExecutionResult>.Failure(new Error("validation", "Bàn không hợp lệ."));
            if (request.TableId.HasValue)
            {
                await using var tableCmd = ctx.CreateCommand("SELECT name FROM tables WHERE id = @Id");
                tableCmd.Parameters.AddWithValue("@Id", request.TableId.Value);
                var tableName = await tableCmd.ExecuteScalarAsync(token).ConfigureAwait(false);
                if (tableName is null or DBNull)
                    return Result<CheckoutExecutionResult>.Failure(new Error("validation", "Bàn không tồn tại."));
                tableNames[request.TableId.Value] = Convert.ToString(tableName) ?? string.Empty;
            }

            var customer = await ResolveCustomerAsync(ctx, request, token).ConfigureAwait(false);
            if (customer is not null) request.CustomerId ??= customer.Id;
            var context = new CheckoutPricingContext(
                items, linkMap, optionGroups, discounts, customer, stock, tableNames,
                clock.BusinessToday().ToDateTime(TimeOnly.MinValue), pricingSettings);
            var plan = planner.Plan(request, actorUsername, context);
            if (!plan.IsSuccess) return Result<CheckoutExecutionResult>.Failure(plan.Error!);
            var totals = plan.Value!;

            var nowUtc = clock.UtcNow;
            var nowUtcText = nowUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            var note = CheckoutPlanner.NormalizeOptional(request.Note);
            int orderId;
            await using (var insert = ctx.CreateCommand(
                "INSERT INTO orders (total_price, phone_number, customer_id, note, table_id, service_type, delivery_address, delivery_fee, created_at, kitchen_status, subtotal, discount_amount, tax_amount, payment_method, amount_paid, change_amount, points_redeemed, coupon_code, client_request_id, request_fingerprint) " +
                "VALUES (@Total, @Phone, @CustomerId, @Note, @TableId, @ServiceType, @Address, @DeliveryFee, @Created, 'sent', @Subtotal, @Discount, @Tax, @Method, @Paid, @Change, @Redeemed, @Coupon, @Key, @Fingerprint) RETURNING id"))
            {
                insert.Parameters.AddWithValue("@Total", Money.ToDb(totals.GrandTotal));
                insert.Parameters.AddWithValue("@Phone", (object?)CheckoutPlanner.NormalizeOptional(request.PhoneNumber) ?? DBNull.Value);
                insert.Parameters.AddWithValue("@CustomerId", (object?)request.CustomerId ?? DBNull.Value);
                insert.Parameters.AddWithValue("@Note", (object?)note ?? DBNull.Value);
                insert.Parameters.AddWithValue("@TableId", (object?)request.TableId ?? DBNull.Value);
                insert.Parameters.AddWithValue("@ServiceType", CheckoutPlanner.NormalizeServiceType(request.ServiceType) ?? "Dine-in");
                insert.Parameters.AddWithValue("@Address", (object?)CheckoutPlanner.NormalizeOptional(request.DeliveryAddress) ?? DBNull.Value);
                insert.Parameters.AddWithValue("@DeliveryFee", Money.ToDb(totals.DeliveryFee));
                insert.Parameters.AddWithValue("@Created", nowUtcText);
                insert.Parameters.AddWithValue("@Subtotal", Money.ToDb(totals.Subtotal));
                insert.Parameters.AddWithValue("@Discount", Money.ToDb(totals.DiscountAmount));
                insert.Parameters.AddWithValue("@Tax", Money.ToDb(totals.TaxAmount));
                insert.Parameters.AddWithValue("@Method", totals.PaymentMethod);
                insert.Parameters.AddWithValue("@Paid", Money.ToDb(totals.AmountPaid));
                insert.Parameters.AddWithValue("@Change", Money.ToDb(totals.ChangeAmount));
                insert.Parameters.AddWithValue("@Redeemed", totals.PointsRedeemed);
                insert.Parameters.AddWithValue("@Coupon", (object?)totals.CouponName ?? DBNull.Value);
                insert.Parameters.AddWithValue("@Key", request.ClientRequestId!);
                insert.Parameters.AddWithValue("@Fingerprint", fingerprint);
                orderId = Convert.ToInt32(await insert.ExecuteScalarAsync(token).ConfigureAwait(false));
            }

            foreach (var line in totals.Lines)
            {
                int detailId;
                await using (var detail = ctx.CreateCommand(
                    "INSERT INTO order_details (order_id, menu_item_id, quantity, price, is_combo, item_name) VALUES (@OrderId, @ItemId, @Qty, @Price, @IsCombo, @ItemName) RETURNING id"))
                {
                    detail.Parameters.AddWithValue("@OrderId", orderId);
                    detail.Parameters.AddWithValue("@ItemId", line.MenuItemId);
                    detail.Parameters.AddWithValue("@Qty", line.Quantity);
                    detail.Parameters.AddWithValue("@Price", Money.ToDb(line.UnitPrice));
                    detail.Parameters.AddWithValue("@IsCombo", line.IsCombo ? 1 : 0);
                    detail.Parameters.AddWithValue("@ItemName", line.Name);
                    detailId = Convert.ToInt32(await detail.ExecuteScalarAsync(token).ConfigureAwait(false));
                }
                foreach (var opt in line.Options)
                {
                    await using var optCmd = ctx.CreateCommand(
                        "INSERT INTO order_detail_options (order_detail_id, option_type, option_value_id, option_label, option_value_label, extra_price) " +
                        "VALUES (@DetailId, 'option', @ValueId, @Label, @ValueLabel, @Extra)");
                    optCmd.Parameters.AddWithValue("@DetailId", detailId);
                    optCmd.Parameters.AddWithValue("@ValueId", (object?)opt.OptionValueId ?? DBNull.Value);
                    optCmd.Parameters.AddWithValue("@Label", opt.Label);
                    optCmd.Parameters.AddWithValue("@ValueLabel", opt.Value);
                    optCmd.Parameters.AddWithValue("@Extra", Money.ToDb(opt.ExtraPrice));
                    await optCmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }
                if (!string.IsNullOrWhiteSpace(line.Note))
                {
                    await using var noteCmd = ctx.CreateCommand(
                        "INSERT INTO order_detail_options (order_detail_id, option_type, note) VALUES (@DetailId, 'note', @Note)");
                    noteCmd.Parameters.AddWithValue("@DetailId", detailId);
                    noteCmd.Parameters.AddWithValue("@Note", line.Note);
                    await noteCmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }
            }

            foreach (var group in request.Lines.GroupBy(l => l.MenuItemId))
            {
                var qty = group.Sum(l => l.Quantity);
                await using var stockCmd = ctx.CreateCommand(
                    "UPDATE menu_items SET quantity = quantity - @Qty WHERE id = @Id AND quantity >= @Qty");
                stockCmd.Parameters.AddWithValue("@Qty", qty);
                stockCmd.Parameters.AddWithValue("@Id", group.Key);
                if (await stockCmd.ExecuteNonQueryAsync(token).ConfigureAwait(false) != 1)
                    return Result<CheckoutExecutionResult>.Failure(new Error("out_of_stock", "Sản phẩm không đủ tồn kho."));
            }
            if (request.TableId.HasValue)
            {
                await using var tableCmd = ctx.CreateCommand("UPDATE tables SET status = 'occupied' WHERE id = @Id");
                tableCmd.Parameters.AddWithValue("@Id", request.TableId.Value);
                await tableCmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            if (request.CustomerId.HasValue)
            {
                await using var pointsCmd = ctx.CreateCommand(
                    "UPDATE customer SET point = MAX(0, point + @Earned - @Redeemed) WHERE id = @Id");
                pointsCmd.Parameters.AddWithValue("@Earned", totals.PointsEarned);
                pointsCmd.Parameters.AddWithValue("@Redeemed", totals.PointsRedeemed);
                pointsCmd.Parameters.AddWithValue("@Id", request.CustomerId.Value);
                await pointsCmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            await using (var audit = ctx.CreateCommand(
                "INSERT INTO audit_log (username, action, entity_type, entity_id, details) VALUES (@User, 'checkout', 'order', @OrderId, @Details)"))
            {
                audit.Parameters.AddWithValue("@User", actorUsername);
                audit.Parameters.AddWithValue("@OrderId", orderId);
                audit.Parameters.AddWithValue("@Details", JsonSerializer.Serialize(new { orderId, total = totals.GrandTotal }));
                await audit.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }

            var result = new CheckoutResult
            {
                OrderId = orderId,
                Subtotal = totals.Subtotal,
                DiscountAmount = totals.DiscountAmount,
                TaxAmount = totals.TaxAmount,
                DeliveryFee = totals.DeliveryFee,
                GrandTotal = totals.GrandTotal,
                AmountPaid = totals.AmountPaid,
                ChangeAmount = totals.ChangeAmount,
                PaymentMethod = totals.PaymentMethod,
                PointsRedeemed = totals.PointsRedeemed,
                PointsEarned = totals.PointsEarned,
                CustomerId = request.CustomerId,
                CreatedAt = nowUtc
            };
            var localTime = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, clock.TimeZone);
            var receipt = BuildReceipt(result, totals, request, actorUsername, tableNames, localTime);
            var snapshotJson = JsonSerializer.Serialize(new CheckoutSnapshotDto { Result = result, Receipt = receipt }, WebJson);
            await using (var snap = ctx.CreateCommand("UPDATE orders SET receipt_snapshot = @Snapshot WHERE id = @Id"))
            {
                snap.Parameters.AddWithValue("@Snapshot", snapshotJson);
                snap.Parameters.AddWithValue("@Id", orderId);
                await snap.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            return Result<CheckoutExecutionResult>.Success(new CheckoutExecutionResult(orderId, false, result, receipt));
        }, ct).ConfigureAwait(false);
    }

    private static async Task<List<MenuItem>> LoadItemsAsync(SqliteTransactionContext ctx, CancellationToken ct)
    {
        var list = new List<MenuItem>();
        await using var cmd = ctx.CreateCommand("SELECT id, name, sell_price, quantity FROM menu_items ORDER BY id");
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
            list.Add(new MenuItem { Id = reader.GetInt32(0), Name = reader.GetString(1), SellPrice = reader.GetDecimal(2), Quantity = reader.GetInt32(3) });
        return list;
    }

    private static async Task<IReadOnlyList<ProductOptionGroup>> LoadOptionGroupsAsync(SqliteTransactionContext ctx, CancellationToken ct)
    {
        var groups = new List<ProductOptionGroup>();
        await using (var cmd = ctx.CreateCommand("SELECT id, name, option_type FROM product_option_groups ORDER BY id"))
        await using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
                groups.Add(new ProductOptionGroup { Id = reader.GetInt32(0), Name = reader.GetString(1), OptionType = reader.GetString(2) });
        }
        var byId = groups.ToDictionary(g => g.Id);
        await using (var cmd = ctx.CreateCommand("SELECT id, option_group_id, name, extra_price FROM product_option_values ORDER BY id"))
        await using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                var value = new ProductOptionValue
                {
                    Id = reader.GetInt32(0), OptionGroupId = reader.GetInt32(1), Name = reader.GetString(2),
                    ExtraPrice = reader.IsDBNull(3) ? null : reader.GetDecimal(3)
                };
                if (byId.TryGetValue(value.OptionGroupId, out var group)) group.Values.Add(value);
            }
        }
        return groups;
    }

    private static async Task<IReadOnlyDictionary<int, IReadOnlyList<int>>> LoadOptionLinksAsync(SqliteTransactionContext ctx, CancellationToken ct)
    {
        var map = new Dictionary<int, List<int>>();
        await using var cmd = ctx.CreateCommand("SELECT menu_item_id, option_group_id FROM menu_item_option_groups");
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            var item = reader.GetInt32(0);
            if (!map.TryGetValue(item, out var list)) map[item] = list = new List<int>();
            list.Add(reader.GetInt32(1));
        }
        return map.ToDictionary(k => k.Key, v => (IReadOnlyList<int>)v.Value);
    }

    private static async Task<IReadOnlyList<Discount>> LoadDiscountsAsync(SqliteTransactionContext ctx, CancellationToken ct)
    {
        var list = new List<Discount>();
        await using var cmd = ctx.CreateCommand("SELECT id, name, COALESCE(description, ''), percentage, is_disabled, start_date, end_date FROM discounts");
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            list.Add(new Discount
            {
                Id = reader.GetInt32(0), Name = reader.GetString(1), Description = reader.GetString(2),
                Percentage = reader.GetDecimal(3), IsDisabled = reader.GetInt32(4) != 0,
                StartDate = reader.ReadDateTime(5), EndDate = reader.ReadDateTime(6)
            });
        }
        return list;
    }

    private static async Task<Customer?> ResolveCustomerAsync(SqliteTransactionContext ctx, CheckoutRequestDto request, CancellationToken ct)
    {
        if (request.CustomerId.HasValue)
        {
            await using var cmd = ctx.CreateCommand("SELECT id, name, phone_number, email, address, point FROM customer WHERE id = @Id");
            cmd.Parameters.AddWithValue("@Id", request.CustomerId.Value);
            await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (await reader.ReadAsync(ct).ConfigureAwait(false))
                return new Customer
                {
                    Id = reader.GetInt32(0), Name = reader.IsDBNull(1) ? null : reader.GetString(1),
                    PhoneNumber = reader.GetString(2), Email = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Address = reader.IsDBNull(4) ? null : reader.GetString(4), Point = reader.GetInt32(5)
                };
        }
        var phone = CheckoutPlanner.NormalizeOptional(request.PhoneNumber);
        if (phone is null) return null;
        await using (var byPhone = ctx.CreateCommand("SELECT id, name, phone_number, email, address, point FROM customer WHERE phone_number = @P LIMIT 1"))
        {
            byPhone.Parameters.AddWithValue("@P", phone);
            await using var reader = await byPhone.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (await reader.ReadAsync(ct).ConfigureAwait(false))
                return new Customer
                {
                    Id = reader.GetInt32(0), Name = reader.IsDBNull(1) ? null : reader.GetString(1),
                    PhoneNumber = reader.GetString(2), Email = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Address = reader.IsDBNull(4) ? null : reader.GetString(4), Point = reader.GetInt32(5)
                };
        }
        var name = CheckoutPlanner.NormalizeOptional(request.CustomerName);
        if (name is null) return null;
        await using var insert = ctx.CreateCommand("INSERT INTO customer (name, phone_number, point) VALUES (@Name, @Phone, 0) RETURNING id");
        insert.Parameters.AddWithValue("@Name", name);
        insert.Parameters.AddWithValue("@Phone", phone);
        var id = Convert.ToInt32(await insert.ExecuteScalarAsync(ct).ConfigureAwait(false));
        return new Customer { Id = id, Name = name, PhoneNumber = phone, Point = 0 };
    }

    private CheckoutReceiptDto BuildReceipt(
        CheckoutResult result, OrderTotals totals, CheckoutRequestDto request, string actorUsername,
        IReadOnlyDictionary<int, string> tableNames, DateTime localTime)
    {
        var receipt = new CheckoutReceiptDto
        {
            OrderId = result.OrderId,
            CreatedAt = localTime,
            BusinessName = receiptSettings.BusinessName,
            Address = receiptSettings.Address,
            TaxId = receiptSettings.TaxId,
            ThankYou = receiptSettings.ThankYou,
            TableName = request.TableId.HasValue && tableNames.TryGetValue(request.TableId.Value, out var tn) ? tn : null,
            ServiceType = CheckoutPlanner.NormalizeServiceType(request.ServiceType) ?? "Dine-in",
            CustomerPhone = CheckoutPlanner.NormalizeOptional(request.PhoneNumber),
            Note = CheckoutPlanner.NormalizeOptional(request.Note),
            CouponCode = totals.CouponName,
            PaymentMethod = totals.PaymentMethod,
            Subtotal = totals.Subtotal,
            DiscountAmount = totals.DiscountAmount,
            TaxAmount = totals.TaxAmount,
            DeliveryFee = totals.DeliveryFee,
            GrandTotal = totals.GrandTotal,
            AmountPaid = totals.AmountPaid,
            ChangeAmount = totals.ChangeAmount,
            Lines = totals.Lines.Select(l => new CheckoutReceiptLineDto
            {
                Name = l.Name, Quantity = l.Quantity, UnitPrice = l.UnitPrice, LineTotal = l.LineTotal, OptionsSummary = l.OptionsSummary
            }).ToList()
        };
        var sb = new StringBuilder();
        sb.AppendLine(receipt.BusinessName);
        if (!string.IsNullOrWhiteSpace(receipt.Address)) sb.AppendLine(receipt.Address);
        if (!string.IsNullOrWhiteSpace(receipt.TaxId)) sb.AppendLine("MST: " + receipt.TaxId);
        sb.AppendLine("--------------------------------");
        sb.AppendLine($"Đơn #{receipt.OrderId}  {localTime:dd/MM/yyyy HH:mm}");
        if (!string.IsNullOrWhiteSpace(receipt.TableName)) sb.AppendLine($"Bàn: {receipt.TableName}");
        sb.AppendLine($"Hình thức: {ServiceLabel(receipt.ServiceType)}");
        if (!string.IsNullOrWhiteSpace(receipt.CustomerPhone)) sb.AppendLine($"Khách: {receipt.CustomerPhone}");
        sb.AppendLine("--------------------------------");
        foreach (var line in receipt.Lines)
        {
            sb.AppendLine($"{line.Name} x{line.Quantity} @ {line.UnitPrice.ToString("N0", CultureInfo.InvariantCulture)} = {line.LineTotal.ToString("N0", CultureInfo.InvariantCulture)}");
            if (!string.IsNullOrWhiteSpace(line.OptionsSummary)) sb.AppendLine("  " + line.OptionsSummary);
        }
        sb.AppendLine("--------------------------------");
        sb.AppendLine($"Tạm tính:     {receipt.Subtotal.ToString("N0", CultureInfo.InvariantCulture)} ₫");
        if (receipt.DiscountAmount > 0) sb.AppendLine($"Giảm giá:     -{receipt.DiscountAmount.ToString("N0", CultureInfo.InvariantCulture)} ₫");
        if (receipt.TaxAmount > 0) sb.AppendLine($"VAT:          {receipt.TaxAmount.ToString("N0", CultureInfo.InvariantCulture)} ₫");
        if (receipt.DeliveryFee > 0) sb.AppendLine($"Phí giao:     {receipt.DeliveryFee.ToString("N0", CultureInfo.InvariantCulture)} ₫");
        sb.AppendLine($"Tổng cộng:    {receipt.GrandTotal.ToString("N0", CultureInfo.InvariantCulture)} ₫");
        sb.AppendLine($"Thanh toán:   {PaymentLabel(receipt.PaymentMethod)}");
        if (receipt.AmountPaid > receipt.GrandTotal) sb.AppendLine($"Khách đưa:    {receipt.AmountPaid.ToString("N0", CultureInfo.InvariantCulture)} ₫");
        if (receipt.ChangeAmount > 0) sb.AppendLine($"Tiền thừa:    {receipt.ChangeAmount.ToString("N0", CultureInfo.InvariantCulture)} ₫");
        if (!string.IsNullOrWhiteSpace(receipt.Note)) sb.AppendLine($"Ghi chú:      {receipt.Note}");
        sb.AppendLine("--------------------------------");
        sb.AppendLine(receipt.ThankYou);
        receipt.Text = sb.ToString();
        return receipt;
    }

    private static string ServiceLabel(string serviceType) => serviceType switch
    {
        "Takeaway" => "Mang đi",
        "Delivery" => "Giao hàng",
        _ => "Tại quán"
    };

    private static string PaymentLabel(string method) => method switch
    {
        "Cash" => "Tiền mặt",
        "Card" => "Thẻ",
        "Transfer" => "Chuyển khoản",
        "QR" => "QR",
        _ => method
    };
}

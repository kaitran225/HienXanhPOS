using POS.Application.Common;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Application.Features.Orders;

public interface IOrderTransactionStore
{
    Task<Result<Refund>> RefundAsync(int orderId, decimal amount, string? method, string? reason, string actorUsername, CancellationToken ct = default);
    Task<Result> UpdateAsync(EditOrderRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(int orderId, string actorUsername, CancellationToken ct = default);
}
public sealed class OrderLineEditInput
{
    public int DetailId { get; set; }
    public int MenuItemId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
public sealed record EditOrderRequest(
    int OrderId,
    string? PaymentMethod,
    string? ServiceType,
    string? Note,
    decimal AmountPaid,
    IReadOnlyList<OrderLineEditInput> Lines,
    string ActorUsername);
public sealed class EditOrderHandler(IOrderTransactionStore store)
{
    public Task<Result> HandleAsync(EditOrderRequest request, CancellationToken ct = default) => store.UpdateAsync(request, ct);
}
public sealed class DeleteOrderHandler(IOrderTransactionStore store)
{
    public Task<Result> HandleAsync(int orderId, string actorUsername, CancellationToken ct = default) => store.DeleteAsync(orderId, actorUsername, ct);
}

public sealed record OrderSummaryDto(
    int Id, decimal TotalPrice, DateTime CreatedAt, string KitchenStatus, string ServiceType,
    string PaymentMethod, int LineCount, string? TableName);

public sealed record OrderLineOptionDto(string Label, string Value, decimal? ExtraPrice);
public sealed record OrderLineDto(int Id, int MenuItemId, string ItemName, int Quantity, decimal UnitPrice, bool IsCombo, string? Note, IReadOnlyList<OrderLineOptionDto> Options);
public sealed record OrderDetailDto(Order Order, IReadOnlyList<OrderLineDto> Lines, IReadOnlyList<Refund> Refunds, decimal RefundedTotal, string? TableName);

public sealed class GetOrdersHandler(IOrderRepository orders, IOrderDetailRepository details, ITableRepository tables)
{
    public async Task<Result<IReadOnlyList<OrderSummaryDto>>> HandleAsync(int limit, string? q, CancellationToken ct = default)
    {
        var all = await orders.GetAllAsync(ct).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            all = all.Where(o =>
                o.Id.ToString().Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (o.PhoneNumber ?? "").Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (o.ServiceType ?? "").Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (o.PaymentMethod ?? "").Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        var tableNames = (await tables.GetAllAsync(ct).ConfigureAwait(false)).ToDictionary(t => t.Id, t => t.Name);
        var lineCounts = (await details.GetAllAsync(ct).ConfigureAwait(false)).GroupBy(d => d.OrderId).ToDictionary(g => g.Key, g => g.Count());
        var take = Math.Clamp(limit <= 0 ? 80 : limit, 1, 200);
        var result = new List<OrderSummaryDto>();
        foreach (var o in all.Take(take))
        {
            result.Add(new OrderSummaryDto(
                o.Id, o.TotalPrice, o.CreatedAt, o.KitchenStatus, o.ServiceType, o.PaymentMethod,
                lineCounts.GetValueOrDefault(o.Id), o.TableId.HasValue && tableNames.TryGetValue(o.TableId.Value, out var name) ? name : null));
        }
        return Result<IReadOnlyList<OrderSummaryDto>>.Success(result);
    }
}

public sealed class GetOrderDetailHandler(
    IOrderRepository orders,
    IOrderDetailRepository details,
    IOrderDetailOptionRepository options,
    IMenuItemRepository items,
    IProductOptionRepository productOptions,
    ITableRepository tables,
    IRefundRepository refunds)
{
    public async Task<Result<OrderDetailDto>> HandleAsync(int id, CancellationToken ct = default)
    {
        var order = await orders.GetByIdAsync(id, ct).ConfigureAwait(false);
        if (order is null) return Result<OrderDetailDto>.Failure(new Error("not_found", "Không tìm thấy đơn hàng."));
        var tableName = order.TableId.HasValue ? (await tables.GetByIdAsync(order.TableId.Value, ct).ConfigureAwait(false))?.Name : null;
        var optionLookup = POS.Core.Services.OrderOptionLabels.BuildLookup(await productOptions.GetOptionGroupsAsync(ct).ConfigureAwait(false));
        var lineDtos = new List<OrderLineDto>();
        foreach (var d in await details.GetByOrderIdAsync(id, ct).ConfigureAwait(false))
        {
            var item = await items.GetByIdAsync(d.MenuItemId, ct).ConfigureAwait(false);
            var opts = await options.GetByOrderDetailIdAsync(d.Id, ct).ConfigureAwait(false);
            var optDtos = new List<OrderLineOptionDto>();
            foreach (var opt in opts)
            {
                if (!string.IsNullOrWhiteSpace(opt.OptionLabel))
                    optDtos.Add(new OrderLineOptionDto(opt.OptionLabel!, opt.OptionValueLabel ?? opt.Note ?? string.Empty, opt.ExtraPrice));
                else
                {
                    var (label, value) = POS.Core.Services.OrderOptionLabels.Resolve(opt, optionLookup);
                    if (!string.IsNullOrWhiteSpace(value)) optDtos.Add(new OrderLineOptionDto(label, value, opt.ExtraPrice));
                }
            }
            lineDtos.Add(new OrderLineDto(d.Id, d.MenuItemId, d.ItemName ?? item?.Name ?? $"Sản phẩm #{d.MenuItemId}", d.Quantity, d.Price, d.IsCombo, null, optDtos));
        }
        var refundList = (await refunds.GetByOrderIdAsync(id, ct).ConfigureAwait(false)).ToList();
        return Result<OrderDetailDto>.Success(new OrderDetailDto(order, lineDtos, refundList, refundList.Sum(r => r.Amount), tableName));
    }
}

public sealed class UpdateKitchenStatusHandler(IOrderRepository orders)
{
    private static readonly string[] Allowed = { "pending", "sent", "done" };
    public async Task<Result> HandleAsync(int id, string status, CancellationToken ct = default)
    {
        if (!Allowed.Contains(status)) return Result.Failure(new Error("validation", "Trạng thái bếp không hợp lệ."));
        if (await orders.GetByIdAsync(id, ct).ConfigureAwait(false) is null)
            return Result.Failure(new Error("not_found", "Không tìm thấy đơn hàng."));
        await orders.UpdateKitchenStatusAsync(id, status, ct).ConfigureAwait(false);
        return Result.Success();
    }
}

public sealed record RefundOrderRequest(int OrderId, decimal Amount, string? Method, string? Reason, string ActorUsername);

public sealed class RefundOrderHandler(IOrderTransactionStore store)
{
    public async Task<Result<Refund>> HandleAsync(RefundOrderRequest request, CancellationToken ct = default)
    {
        if (request.Amount <= 0) return Result<Refund>.Failure(new Error("validation", "Số tiền hoàn phải lớn hơn 0."));
        if (request.Amount != decimal.Truncate(request.Amount))
            return Result<Refund>.Failure(new Error("validation", "Số tiền hoàn phải là số nguyên đồng."));
        var method = (request.Method ?? "Cash").Trim();
        if (method is not ("Cash" or "Card" or "Transfer" or "QR"))
            return Result<Refund>.Failure(new Error("validation", "Phương thức hoàn tiền không hợp lệ."));
        return await store.RefundAsync(request.OrderId, request.Amount, method, request.Reason, request.ActorUsername, ct).ConfigureAwait(false);
    }
}

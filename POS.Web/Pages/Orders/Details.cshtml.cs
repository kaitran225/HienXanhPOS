using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Application.Features.Orders;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Web.Pages.Orders;

public sealed class DetailsModel(
    GetOrderDetailHandler getHandler,
    UpdateKitchenStatusHandler kitchenHandler,
    RefundOrderHandler refundHandler,
    EditOrderHandler editHandler,
    DeleteOrderHandler deleteHandler,
    IBusinessClock clock,
    IMenuItemRepository menuItems) : PageModel
{
    public OrderDetailDto? View { get; private set; }
    public IReadOnlyList<MenuItem> MenuItems { get; private set; } = Array.Empty<MenuItem>();
    public DateTime LocalTime(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), clock.TimeZone);
    public bool EditMode { get; private set; }
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }

    public async Task<IActionResult> OnGetAsync(int id, bool? edit, CancellationToken ct)
    {
        var result = await getHandler.HandleAsync(id, ct);
        if (!result.IsSuccess) return NotFound();
        View = result.Value;
        EditMode = edit == true;
        if (EditMode) MenuItems = await menuItems.GetAllAsync(ct).ConfigureAwait(false);
        return Page();
    }
    public async Task<IActionResult> OnPostEditAsync(int id, string? paymentMethod, string? serviceType, string? note, decimal amountPaid, List<OrderLineEditInput>? lines, CancellationToken ct)
    {
        var result = await editHandler.HandleAsync(new EditOrderRequest(
            id, paymentMethod, serviceType, note, amountPaid, lines ?? new List<OrderLineEditInput>(), User.Identity?.Name ?? "Staff"), ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã cập nhật đơn hàng";
        return RedirectToPage(new { id });
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(id, User.Identity?.Name ?? "Staff", ct);
        if (!result.IsSuccess) { Error = result.Error!.Message; return RedirectToPage(new { id }); }
        Toast = "Đã xoá đơn hàng";
        return RedirectToPage("Index");
    }

    public async Task<IActionResult> OnPostKitchenAsync(int id, string status, CancellationToken ct)
    {
        var result = await kitchenHandler.HandleAsync(id, status, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRefundAsync(int id, decimal amount, string? method, string? reason, CancellationToken ct)
    {
        var result = await refundHandler.HandleAsync(new RefundOrderRequest(id, amount, method, reason, User.Identity?.Name ?? "Staff"), ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã hoàn tiền";
        return RedirectToPage(new { id });
    }
}

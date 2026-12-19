using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Orders;

namespace POS.Web.Pages.Orders;

public sealed class DetailsModel(
    GetOrderDetailHandler getHandler,
    UpdateKitchenStatusHandler kitchenHandler,
    RefundOrderHandler refundHandler,
    IAuthorizationService authorization) : PageModel
{
    public OrderDetailDto? View { get; private set; }
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        var result = await getHandler.HandleAsync(id, ct);
        if (!result.IsSuccess) return NotFound();
        View = result.Value;
        return Page();
    }

    public async Task<IActionResult> OnPostKitchenAsync(int id, string status, CancellationToken ct)
    {
        var result = await kitchenHandler.HandleAsync(id, status, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRefundAsync(int id, decimal amount, string? method, string? reason, CancellationToken ct)
    {
        var auth = await authorization.AuthorizeAsync(User, "ManagerOrAdmin");
        if (!auth.Succeeded) return Forbid();
        var result = await refundHandler.HandleAsync(new RefundOrderRequest(id, amount, method, reason, User.Identity?.Name ?? "system"), ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã hoàn tiền";
        return RedirectToPage(new { id });
    }
}

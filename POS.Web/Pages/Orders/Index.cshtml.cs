using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Application.Features.Orders;
namespace POS.Web.Pages.Orders;
public sealed class IndexModel(GetOrdersHandler handler, DeleteOrderHandler deleteHandler, IBusinessClock clock) : PageModel
{
    public IReadOnlyList<OrderSummaryDto> Orders { get; private set; } = Array.Empty<OrderSummaryDto>();
    public string? Q { get; private set; }
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }
    public DateTime LocalTime(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), clock.TimeZone);
    public async Task OnGetAsync(string? q, CancellationToken ct)
    {
        Q = q;
        var result = await handler.HandleAsync(100, q, ct);
        Orders = result.Value ?? Array.Empty<OrderSummaryDto>();
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(id, User.Identity?.Name ?? "Staff", ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã xoá đơn hàng";
        return RedirectToPage();
    }
}

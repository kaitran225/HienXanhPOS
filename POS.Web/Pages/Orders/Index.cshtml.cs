using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Application.Features.Orders;
using POS.Web.ViewModels;
namespace POS.Web.Pages.Orders;
public sealed class IndexModel(GetOrdersHandler handler, DeleteOrderHandler deleteHandler, IBusinessClock clock) : PageModel
{
    public IReadOnlyList<OrderSummaryDto> Orders { get; private set; } = Array.Empty<OrderSummaryDto>();
    public IReadOnlyList<OrderSummaryDto> PagedOrders { get; private set; } = Array.Empty<OrderSummaryDto>();
    public PagerModel Pager { get; private set; } = new();
    public string? Q { get; private set; }
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }
    public DateTime LocalTime(DateTime utc) => POS.Core.Services.BusinessTime.FromUtc(utc, clock.TimeZone);
    public async Task OnGetAsync(string? q, int orderPage = 1, CancellationToken ct = default)
    {
        Q = q;
        var result = await handler.HandleAsync(200, q, ct);
        Orders = (result.Value ?? Array.Empty<OrderSummaryDto>()).OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id).ToList();
        var slice = PagerModel.Slice(Orders, orderPage, 10);
        PagedOrders = slice.Items;
        var baseUrl = "/orders" + (string.IsNullOrWhiteSpace(Q) ? "" : $"?q={Uri.EscapeDataString(Q)}");
        Pager = new PagerModel { Page = slice.Page, PageSize = 10, TotalCount = slice.TotalCount, BaseUrl = baseUrl, ParamName = "orderPage", Label = "Phân trang đơn hàng" };
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(id, User.Identity?.Name ?? "Staff", ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã xoá đơn hàng";
        return RedirectToPage();
    }
}

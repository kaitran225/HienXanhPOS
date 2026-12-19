using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Application.Features.Orders;

namespace POS.Web.Pages.Barista;

public sealed class IndexModel(
    GetOrdersHandler ordersHandler,
    GetOrderDetailHandler detailHandler,
    UpdateKitchenStatusHandler statusHandler,
    IBusinessClock clock) : PageModel
{
    public sealed record KitchenOrder(OrderSummaryDto Summary, IReadOnlyList<OrderLineDto> Lines, int ElapsedSeconds);

    public IReadOnlyList<KitchenOrder> Pending { get; private set; } = Array.Empty<KitchenOrder>();
    public IReadOnlyList<KitchenOrder> Sent { get; private set; } = Array.Empty<KitchenOrder>();
    public int DoneToday { get; private set; }
    [TempData] public string? Toast { get; set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        var result = await ordersHandler.HandleAsync(200, null, ct).ConfigureAwait(false);
        var pending = new List<KitchenOrder>();
        var sent = new List<KitchenOrder>();
        foreach (var order in result.Value ?? Array.Empty<OrderSummaryDto>())
        {
            if (string.Equals(order.KitchenStatus, "done", StringComparison.OrdinalIgnoreCase))
            {
                if (order.CreatedAt.Date == DateTime.Today) DoneToday++;
                continue;
            }
            var detail = await detailHandler.HandleAsync(order.Id, ct).ConfigureAwait(false);
            var elapsed = (int)Math.Max(0, (clock.UtcNow - order.CreatedAt).TotalSeconds);
            var entry = new KitchenOrder(order, detail.Value?.Lines ?? Array.Empty<OrderLineDto>(), elapsed);
            if (string.Equals(order.KitchenStatus, "sent", StringComparison.OrdinalIgnoreCase)) sent.Add(entry);
            else pending.Add(entry);
        }
        Pending = pending.OrderBy(o => o.Summary.CreatedAt).ToList();
        Sent = sent.OrderBy(o => o.Summary.CreatedAt).ToList();
    }

    public async Task<IActionResult> OnPostStatusAsync(int id, string status, CancellationToken ct)
    {
        var result = await statusHandler.HandleAsync(id, status, ct).ConfigureAwait(false);
        Toast = result.IsSuccess
            ? (status == "done" ? $"Đơn #{id} đã hoàn tất" : $"Đơn #{id} đang pha chế")
            : result.Error!.Message;
        return RedirectToPage();
    }
}

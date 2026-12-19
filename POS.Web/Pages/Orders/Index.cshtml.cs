using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Orders;

namespace POS.Web.Pages.Orders;

public sealed class IndexModel(GetOrdersHandler handler) : PageModel
{
    public IReadOnlyList<OrderSummaryDto> Orders { get; private set; } = Array.Empty<OrderSummaryDto>();
    public string? Q { get; private set; }

    public async Task OnGetAsync(string? q, CancellationToken ct)
    {
        Q = q;
        var result = await handler.HandleAsync(100, q, ct);
        Orders = result.Value ?? Array.Empty<OrderSummaryDto>();
    }
}

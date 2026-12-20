using Microsoft.AspNetCore.Mvc;
using POS.Core.Contracts;

namespace POS.Web.Controllers.Api;

[ApiController]
[Route("api/home")]
public sealed class HomeController(IOrderRepository orders) : ControllerBase
{
    [HttpGet("recent")]
    public async Task<IActionResult> Recent(CancellationToken ct)
    {
        var all = await orders.GetAllAsync(ct).ConfigureAwait(false);
        var recent = all.OrderByDescending(o => o.CreatedAt).Take(5)
            .Select(o => new { o.Id, createdAt = o.CreatedAt, totalPrice = o.TotalPrice, serviceType = o.ServiceType ?? "Dine-in", kitchenStatus = o.KitchenStatus });
        var preparing = all.Count(o => !string.Equals(o.KitchenStatus, "done", StringComparison.OrdinalIgnoreCase));
        return Ok(new { recent, preparing });
    }
}

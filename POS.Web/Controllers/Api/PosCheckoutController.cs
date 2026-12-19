using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Application.Features.Checkout;

namespace POS.Web.Controllers.Api;

[ApiController]
[Route("api/pos")]
public sealed class PosCheckoutController(CheckoutHandler handler) : ControllerBase
{
    [HttpPost("checkout")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout([FromBody] CheckoutRequestDto request, CancellationToken ct)
    {
        var actor = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(actor)) return Unauthorized(new { error = "Chưa đăng nhập.", code = "unauthorized" });
        var result = await handler.HandleAsync(request, actor, ct);
        if (!result.IsSuccess)
        {
            var err = result.Error!;
            var status = err.Code switch
            {
                "validation" or "insufficient_payment" => StatusCodes.Status400BadRequest,
                "idempotency_conflict" or "out_of_stock" => StatusCodes.Status409Conflict,
                "busy" => StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status400BadRequest
            };
            return StatusCode(status, new { error = err.Message, code = err.Code });
        }
        var exec = result.Value!;
        return Ok(new { result = exec.Result, receipt = exec.Receipt });
    }
}

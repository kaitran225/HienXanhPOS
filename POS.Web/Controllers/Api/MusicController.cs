using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using POS.Application.Features.Music;

namespace POS.Web.Controllers.Api;

public sealed record YoutubeConvertRequest(string? Url);

[ApiController]
[Route("api/music")]
[Authorize]
public sealed class MusicController(ConvertYoutubeHandler handler) : ControllerBase
{
    [HttpPost("youtube")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("music")]
    public async Task<IActionResult> Convert([FromBody] YoutubeConvertRequest request, CancellationToken ct)
    {
        var result = await handler.HandleAsync(request.Url, ct);
        if (!result.IsSuccess)
        {
            var status = result.Error!.Code == "invalid_url" ? StatusCodes.Status400BadRequest : StatusCodes.Status503ServiceUnavailable;
            return StatusCode(status, new { error = result.Error.Message, code = result.Error.Code });
        }
        var file = result.Value!;
        Response.Headers["X-Track-Name"] = Uri.EscapeDataString(file.FileName);
        return File(file.Bytes, "audio/mpeg", file.FileName);
    }
}

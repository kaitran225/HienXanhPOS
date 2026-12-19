using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using POS.Application.Features.Admin;
using POS.Web.Infrastructure.Authorization;

namespace POS.Web.Controllers.Api;

public sealed record SqlQueryRequest(string? Sql);

[ApiController]
[Route("api/admin")]
[Authorize(Policy = PageAuthorizationConvention.AdminPolicy)]
public sealed class AdminController(AdminQueryService service) : ControllerBase
{
    [HttpGet("schema")]
    public async Task<IActionResult> Schema(CancellationToken ct)
    {
        var result = await service.GetSchemaAsync(ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { error = result.Error!.Message, code = result.Error.Code });
    }

    [HttpPost("query")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("admin")]
    public async Task<IActionResult> Query([FromBody] SqlQueryRequest request, CancellationToken ct)
    {
        var result = await service.RunReadOnlyAsync(request.Sql ?? string.Empty, ct);
        if (!result.IsSuccess)
        {
            var status = result.Error!.Code == "forbidden" ? StatusCodes.Status403Forbidden : StatusCodes.Status400BadRequest;
            return StatusCode(status, new { error = result.Error.Message, code = result.Error.Code });
        }
        var value = result.Value!;
        return Ok(new { columns = value.Columns, rows = value.Rows, rowCount = value.RowCount, truncated = value.Truncated, truncationReason = value.TruncationReason });
    }
}

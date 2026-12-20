using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using POS.Web.Services;

namespace POS.Web.Controllers.Api;

[ApiController]
[Route("api/settings")]
public sealed class SettingsController(SettingsBackupService backup) : ControllerBase
{
    [HttpGet("backup")]
    public async Task<IActionResult> Backup(CancellationToken ct)
    {
        var json = await backup.ExportAsync(ct).ConfigureAwait(false);
        var bytes = Encoding.UTF8.GetBytes(json);
        return File(bytes, "application/json", $"hienxanh-backup-{DateTime.Now:yyyyMMdd-HHmm}.json");
    }

    [HttpPost("restore")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore([FromBody] JsonElement payload, CancellationToken ct)
    {
        var (ok, message) = await backup.RestoreAsync(payload, ct).ConfigureAwait(false);
        return ok ? Ok(new { message }) : BadRequest(new { error = message });
    }
}

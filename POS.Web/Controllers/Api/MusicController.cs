using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using POS.Web.Options;
using POS.Application.Features.Music;
using POS.Web.Services;

namespace POS.Web.Controllers.Api;

public sealed record YoutubeConvertRequest(string? Url);
public sealed record YoutubeBatchRequest(List<string>? Urls);
public sealed record RenameTrackRequest(string? FileName, string? Name);

[ApiController]
[Route("api/music")]
public sealed class MusicController(ConvertYoutubeHandler handler, MusicConversionJobStore jobs, IWebHostEnvironment env, IOptions<MusicOptions> options) : ControllerBase
{
    [HttpGet("tracks")]
    public IActionResult Tracks() => Ok(MusicLibrary.List(env, options.Value));

    [HttpPost("tracks/rename")]
    [ValidateAntiForgeryToken]
    public IActionResult RenameTrack([FromBody] RenameTrackRequest request)
    {
        var result = MusicLibrary.Rename(env, options.Value, request.FileName, request.Name);
        return result.Ok
            ? Ok(result.Track)
            : StatusCode(result.StatusCode, new { error = result.Error, code = result.StatusCode == 409 ? "duplicate" : "invalid" });
    }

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

    [HttpPost("youtube/jobs")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("music")]
    public IActionResult StartJobs([FromBody] YoutubeBatchRequest request)
    {
        var urls = (request.Urls ?? new List<string>()).Select(u => (u ?? string.Empty).Trim()).Where(u => u.Length > 0).ToList();
        if (urls.Count == 0 || urls.Count > 20)
            return BadRequest(new { error = "Nhập từ 1 đến 20 link YouTube.", code = "validation" });
        foreach (var url in urls)
        {
            if (ConvertYoutubeHandler.Normalize(url, out _) is null)
                return BadRequest(new { error = "Link YouTube không hợp lệ: " + url, code = "invalid_url" });
        }
        var ids = jobs.Enqueue(urls);
        return Ok(new { jobs = ids });
    }

    [HttpGet("youtube/jobs")]
    public IActionResult ListJobs() => Ok(jobs.List());

    [HttpGet("youtube/jobs/{id}")]
    public IActionResult GetJob(string id)
    {
        var job = jobs.Get(id);
        return job is null ? NotFound(new { error = "Không tìm thấy tác vụ chuyển nhạc." }) : Ok(job);
    }
}

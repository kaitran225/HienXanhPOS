using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using POS.Core.Contracts;
using POS.Web.Options;
using POS.Application.Features.Music;
using POS.Web.Services;

namespace POS.Web.Controllers.Api;

public sealed record YoutubeConvertRequest(string? Url);
public sealed record YoutubeBatchRequest(List<string>? Urls);
public sealed record RenameTrackRequest(string? FileName, string? Name);
public sealed record MusicTagRequest(string? Name);
public sealed record TrackTagsRequest(string? FileName, List<int>? TagIds);
public sealed record TrackDeleteRequest(string? FileName, bool All);

[ApiController]
[Route("api/music")]
public sealed class MusicController(
    ConvertYoutubeHandler handler,
    MusicConversionJobStore jobs,
    IWebHostEnvironment env,
    IOptions<MusicOptions> options,
    IMusicTagRepository tagRepository) : ControllerBase
{
    [HttpGet("tracks")]
    public async Task<IActionResult> Tracks(CancellationToken ct)
    {
        var tracks = MusicLibrary.List(env, options.Value);
        var map = await tagRepository.GetTrackTagsAsync(ct);
        return Ok(tracks.Select(t => t with { TagIds = map.TryGetValue(t.Id, out var ids) ? ids : Array.Empty<int>() }));
    }

    [HttpPost("tracks/rename")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RenameTrack([FromBody] RenameTrackRequest request, CancellationToken ct)
    {
        var original = MusicLibrary.List(env, options.Value)
            .FirstOrDefault(t => string.Equals(t.Id, request.FileName, StringComparison.OrdinalIgnoreCase));
        var result = MusicLibrary.Rename(env, options.Value, request.FileName, request.Name);
        if (!result.Ok) return StatusCode(result.StatusCode, new { error = result.Error, code = result.StatusCode == 409 ? "duplicate" : "invalid" });
        if (result.Track is not null && original is not null && !string.Equals(original.Id, result.Track.Id, StringComparison.Ordinal))
            await tagRepository.RenameTrackAsync(original.Id, result.Track.Id, ct);
        var ids = result.Track is null ? Array.Empty<int>() : await tagRepository.GetTrackTagIdsAsync(result.Track.Id, ct);
        return Ok(result.Track is null ? null : result.Track with { TagIds = ids });
    }
    [HttpDelete("tracks")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTrack([FromBody] TrackDeleteRequest request, CancellationToken ct)
    {
        if (request.All)
        {
            var all = MusicLibrary.List(env, options.Value);
            var removed = 0;
            foreach (var track in all)
            {
                var result = MusicLibrary.Remove(env, options.Value, track.Id);
                if (!result.Ok) continue;
                await tagRepository.SetTrackTagsAsync(track.Id, Array.Empty<int>(), ct);
                removed++;
            }
            return Ok(new { ok = true, removed });
        }
        var existing = MusicLibrary.List(env, options.Value)
            .FirstOrDefault(t => string.Equals(t.Id, request.FileName, StringComparison.OrdinalIgnoreCase));
        if (existing is null) return NotFound(new { error = "Không tìm thấy bài hát.", code = "not_found" });
        var delete = MusicLibrary.Remove(env, options.Value, existing.Id);
        if (!delete.Ok) return StatusCode(delete.StatusCode, new { error = delete.Error, code = "delete_failed" });
        await tagRepository.SetTrackTagsAsync(existing.Id, Array.Empty<int>(), ct);
        return Ok(new { ok = true, fileName = existing.Id, removed = 1 });
    }
    [HttpGet("tags")]
    public async Task<IActionResult> Tags(CancellationToken ct) => Ok(await tagRepository.GetAllAsync(ct));
    [HttpPost("tags")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTag([FromBody] MusicTagRequest request, CancellationToken ct)
    {
        var name = NormalizeTagName(request.Name);
        if (name is null) return BadRequest(new { error = "Nhập tên thẻ (tối đa 40 ký tự).", code = "validation" });
        if ((await tagRepository.GetAllAsync(ct)).Any(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)))
            return Conflict(new { error = "Thẻ này đã tồn tại.", code = "duplicate" });
        var created = await tagRepository.AddAsync(name, ct);
        return Ok(created);
    }
    [HttpPut("tags/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RenameTag(int id, [FromBody] MusicTagRequest request, CancellationToken ct)
    {
        var name = NormalizeTagName(request.Name);
        if (name is null) return BadRequest(new { error = "Nhập tên thẻ (tối đa 40 ký tự).", code = "validation" });
        if (await tagRepository.GetByIdAsync(id, ct) is null)
            return NotFound(new { error = "Không tìm thấy thẻ.", code = "not_found" });
        if ((await tagRepository.GetAllAsync(ct)).Any(t => t.Id != id && string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)))
            return Conflict(new { error = "Thẻ này đã tồn tại.", code = "duplicate" });
        if (!await tagRepository.RenameAsync(id, name, ct))
            return NotFound(new { error = "Không tìm thấy thẻ.", code = "not_found" });
        return Ok(new { id, name });
    }
    [HttpDelete("tags/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTag(int id, CancellationToken ct) =>
        await tagRepository.DeleteAsync(id, ct)
            ? Ok(new { ok = true })
            : NotFound(new { error = "Không tìm thấy thẻ.", code = "not_found" });
    [HttpPut("tracks/tags")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetTrackTags([FromBody] TrackTagsRequest request, CancellationToken ct)
    {
        var track = MusicLibrary.List(env, options.Value)
            .FirstOrDefault(t => string.Equals(t.Id, request.FileName, StringComparison.OrdinalIgnoreCase));
        if (track is null) return NotFound(new { error = "Không tìm thấy bài hát.", code = "not_found" });
        var ids = (request.TagIds ?? new List<int>()).Where(id => id > 0).Distinct().ToList();
        await tagRepository.SetTrackTagsAsync(track.Id, ids, ct);
        var saved = await tagRepository.GetTrackTagIdsAsync(track.Id, ct);
        return Ok(new { fileName = track.Id, tagIds = saved });
    }
    private static string? NormalizeTagName(string? raw)
    {
        var name = System.Text.RegularExpressions.Regex.Replace((raw ?? string.Empty).Trim(), @"\s+", " ");
        return name.Length is > 0 and <= 40 ? name : null;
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

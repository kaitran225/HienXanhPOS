using POS.Web.Services;

namespace POS.Web;

public sealed record YoutubeConvertRequest(string? Url);

public static class MusicEndpoints
{
    public static void MapMusicEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api");
        api.MapPost("/music/youtube", async (YoutubeConvertRequest body, YoutubeMp3Service service, HttpContext http, CancellationToken ct) =>
        {
            var url = (body.Url ?? "").Trim();
            if (!YoutubeMp3Service.IsValidYoutubeUrl(url))
                return Results.BadRequest(new { error = "Link YouTube không hợp lệ. Hỗ trợ link watch, shorts, live hoặc youtu.be." });
            try
            {
                var result = await service.ConvertAsync(url, ct);
                if (!result.Success || result.Bytes is null)
                    return Results.BadRequest(new { error = result.Error ?? "Không chuyển được sang MP3." });
                http.Response.Headers["X-Track-Name"] = Uri.EscapeDataString(result.FileName ?? "youtube.mp3");
                return Results.File(result.Bytes, "audio/mpeg", result.FileName ?? "youtube.mp3");
            }
            catch (OperationCanceledException)
            {
                return Results.BadRequest(new { error = "Đã huỷ chuyển đổi." });
            }
        });
    }
}

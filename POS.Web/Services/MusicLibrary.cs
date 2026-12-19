using Microsoft.AspNetCore.Hosting;
using POS.Web.Options;

namespace POS.Web.Services;

public sealed record MusicTrackDto(string Id, string Name, string Url, bool IsLocal);

public static class MusicLibrary
{
    private static readonly string[] Extensions = [".mp3", ".wav", ".m4a"];

    public static IReadOnlyList<MusicTrackDto> List(IWebHostEnvironment env, MusicOptions options)
    {
        var configured = options.OutputPath;
        var output = Path.IsPathRooted(configured) ? configured : Path.Combine(env.ContentRootPath, configured);
        var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
        var tracks = new List<MusicTrackDto>();
        if (!Directory.Exists(output)) return tracks;
        foreach (var file in Directory.GetFiles(output)
                     .Where(f => Extensions.Any(e => f.EndsWith(e, StringComparison.OrdinalIgnoreCase)))
                     .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            var full = Path.GetFullPath(file);
            string url;
            if (full.StartsWith(Path.GetFullPath(webRoot) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                var rel = Path.GetRelativePath(webRoot, full).Replace(Path.DirectorySeparatorChar, '/');
                url = "/" + Uri.EscapeDataString(rel).Replace("%2F", "/");
            }
            else
            {
                url = "/music-files/" + Uri.EscapeDataString(Path.GetFileName(full));
            }
            tracks.Add(new MusicTrackDto(Path.GetFileName(full), Path.GetFileNameWithoutExtension(full), url, true));
        }
        return tracks;
    }
}

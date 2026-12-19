using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using POS.Web.Options;

namespace POS.Web.Pages.Music;

public sealed class IndexModel(IWebHostEnvironment env, IOptions<MusicOptions> options) : PageModel
{
    public string TracksJson { get; private set; } = "[]";
    public string ActiveTab { get; private set; } = "player";

    public void OnGet(string? tab)
    {
        ActiveTab = tab == "import" ? "import" : "player";
        var configured = options.Value.OutputPath;
        var output = Path.IsPathRooted(configured) ? configured : Path.Combine(env.ContentRootPath, configured);
        var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
        var tracks = new List<object>();
        if (Directory.Exists(output))
        {
            foreach (var file in Directory.GetFiles(output).Where(f =>
                         f.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) ||
                         f.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) ||
                         f.EndsWith(".m4a", StringComparison.OrdinalIgnoreCase)).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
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
                tracks.Add(new { id = Path.GetFileName(full), name = Path.GetFileNameWithoutExtension(full), url, isLocal = true });
            }
        }
        TracksJson = JsonSerializer.Serialize(tracks, new JsonSerializerOptions(JsonSerializerDefaults.Web)).Replace("</", "<\\/", StringComparison.Ordinal);
    }
}

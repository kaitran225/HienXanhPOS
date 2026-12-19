using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using POS.Web.Options;
using POS.Web.Services;

namespace POS.Web.Pages.Music;

public sealed class IndexModel(IWebHostEnvironment env, IOptions<MusicOptions> options) : PageModel
{
    public string TracksJson { get; private set; } = "[]";
    public string ActiveTab { get; private set; } = "player";

    public void OnGet(string? tab)
    {
        ActiveTab = tab == "import" ? "import" : "player";
        var tracks = MusicLibrary.List(env, options.Value);
        TracksJson = JsonSerializer.Serialize(tracks, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            .Replace("</", "<\\/", StringComparison.Ordinal);
    }
}

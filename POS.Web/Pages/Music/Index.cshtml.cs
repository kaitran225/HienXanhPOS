using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using POS.Core.Contracts;
using POS.Web.Options;
using POS.Web.Services;

namespace POS.Web.Pages.Music;

public sealed class IndexModel(IWebHostEnvironment env, IOptions<MusicOptions> options, IMusicTagRepository tagRepository) : PageModel
{
    public string TracksJson { get; private set; } = "[]";
    public string TagsJson { get; private set; } = "[]";
    public string ActiveTab { get; private set; } = "player";

    public async Task OnGetAsync(string? tab, CancellationToken ct = default)
    {
        ActiveTab = tab == "import" ? "import" : "player";
        var tracks = MusicLibrary.List(env, options.Value);
        var map = await tagRepository.GetTrackTagsAsync(ct);
        var tags = await tagRepository.GetAllAsync(ct);
        var withTags = tracks
            .Select(t => t with { TagIds = map.TryGetValue(t.Id, out var ids) ? ids : Array.Empty<int>() })
            .ToList();
        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        TracksJson = JsonSerializer.Serialize(withTags, jsonOptions).Replace("</", "<\\/", StringComparison.Ordinal);
        TagsJson = JsonSerializer.Serialize(tags, jsonOptions).Replace("</", "<\\/", StringComparison.Ordinal);
    }
}

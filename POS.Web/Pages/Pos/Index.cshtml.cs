using System.Text.Json;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Core.Contracts;

namespace POS.Web.Pages.Pos;

public sealed class IndexModel(IMenuItemRepository items, ICategoryRepository categories) : PageModel
{
    public string DataJson { get; private set; } = "{}";

    public async Task OnGetAsync(CancellationToken ct)
    {
        var allItems = await items.GetAllAsync(ct);
        var allCategories = await categories.GetAllAsync(ct);
        var payload = new
        {
            items = allItems.Select(i => new { i.Id, i.Name, i.SellPrice, i.CategoryId }),
            categories = allCategories.Select(c => new { c.Id, c.Name })
        };
        DataJson = JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            .Replace("</", "<\\/", StringComparison.Ordinal);
    }
}

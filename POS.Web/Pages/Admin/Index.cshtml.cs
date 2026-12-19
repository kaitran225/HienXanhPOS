using System.Text.Json;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Admin;
using POS.Web.Services;

namespace POS.Web.Pages.Admin;

public sealed class IndexModel(AdminQueryService service, AdminErdService erdService) : PageModel
{
    public IReadOnlyList<AdminSchemaTable> Tables { get; private set; } = Array.Empty<AdminSchemaTable>();
    public string SchemaJson { get; private set; } = "[]";
    public string ErdSvg { get; private set; } = string.Empty;
    public string ActiveTab { get; private set; } = "query";

    public async Task OnGetAsync(string? tab, CancellationToken ct)
    {
        ActiveTab = tab is "erd" or "data" ? tab : "query";
        var result = await service.GetSchemaAsync(ct);
        Tables = result.Value ?? Array.Empty<AdminSchemaTable>();
        SchemaJson = JsonSerializer.Serialize(Tables, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            .Replace("</", "<\\/", StringComparison.Ordinal);
        ErdSvg = Tables.Count > 0 ? erdService.GetErd(Tables).Svg : string.Empty;
    }
}

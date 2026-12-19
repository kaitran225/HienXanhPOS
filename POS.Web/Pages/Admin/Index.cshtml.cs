using System.Text.Json;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Admin;

namespace POS.Web.Pages.Admin;

public sealed class IndexModel(AdminQueryService service) : PageModel
{
    public IReadOnlyList<AdminSchemaTable> Tables { get; private set; } = Array.Empty<AdminSchemaTable>();
    public string SchemaJson { get; private set; } = "[]";

    public async Task OnGetAsync(CancellationToken ct)
    {
        var result = await service.GetSchemaAsync(ct);
        Tables = result.Value ?? Array.Empty<AdminSchemaTable>();
        SchemaJson = JsonSerializer.Serialize(Tables, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            .Replace("</", "<\\/", StringComparison.Ordinal);
    }
}

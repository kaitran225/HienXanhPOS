using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Admin;

namespace POS.Web.Pages.Admin;

public sealed class IndexModel(AdminQueryService service) : PageModel
{
    public IReadOnlyList<AdminSchemaTable> Tables { get; private set; } = Array.Empty<AdminSchemaTable>();

    public async Task OnGetAsync(CancellationToken ct)
    {
        var result = await service.GetSchemaAsync(ct);
        Tables = result.Value ?? Array.Empty<AdminSchemaTable>();
    }
}

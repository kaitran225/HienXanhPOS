using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Menu;

namespace POS.Web.Pages.Menu;

public sealed class CategoriesModel(GetMenuCatalogHandler getHandler, SaveCategoryHandler saveHandler, DeleteCategoryHandler deleteHandler) : PageModel
{
    public IReadOnlyList<POS.Core.Models.Category> Categories { get; private set; } = Array.Empty<POS.Core.Models.Category>();
    public int? EditId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }

    public async Task OnGetAsync(int? editId, CancellationToken ct)
    {
        var result = await getHandler.HandleAsync(ct);
        Categories = result.Value?.Categories ?? Array.Empty<POS.Core.Models.Category>();
        if (editId.HasValue)
        {
            var c = Categories.FirstOrDefault(x => x.Id == editId.Value);
            if (c is not null) { EditId = c.Id; Name = c.Name; }
        }
    }

    public async Task<IActionResult> OnPostSaveAsync(int? Id, string? Name, CancellationToken ct)
    {
        var result = await saveHandler.HandleAsync(new SaveCategoryRequest(Id, Name), ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã lưu danh mục";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(id, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã xoá danh mục";
        return RedirectToPage();
    }
}

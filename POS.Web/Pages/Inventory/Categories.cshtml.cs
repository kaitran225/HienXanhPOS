using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Inventory;

namespace POS.Web.Pages.Inventory;

public sealed class CategoriesModel(GetIngredientCategoriesHandler getHandler, SaveIngredientCategoryHandler saveHandler, DeleteIngredientCategoryHandler deleteHandler) : PageModel
{
    public IReadOnlyList<POS.Core.Models.IngredientCategory> Categories { get; private set; } = Array.Empty<POS.Core.Models.IngredientCategory>();
    public int? EditId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }

    public async Task OnGetAsync(int? editId, CancellationToken ct)
    {
        var result = await getHandler.HandleAsync(ct);
        Categories = result.Value ?? Array.Empty<POS.Core.Models.IngredientCategory>();
        if (editId.HasValue)
        {
            var category = Categories.FirstOrDefault(x => x.Id == editId.Value);
            if (category is not null) { EditId = category.Id; Name = category.Name; }
        }
    }

    public async Task<IActionResult> OnPostSaveAsync(int? Id, string? Name, CancellationToken ct)
    {
        var result = await saveHandler.HandleAsync(new SaveIngredientCategoryRequest(Id, Name), ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã lưu nhóm nguyên liệu";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(id, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã xoá nhóm nguyên liệu";
        return RedirectToPage();
    }
}

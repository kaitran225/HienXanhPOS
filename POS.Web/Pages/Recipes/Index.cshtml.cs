using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Menu;
using POS.Application.Features.Recipes;
using POS.Core.Models;

namespace POS.Web.Pages.Recipes;

public sealed class IndexModel(GetRecipesHandler getHandler, SaveRecipeHandler saveHandler, DeleteRecipeHandler deleteHandler, GetMenuCatalogHandler menuHandler) : PageModel
{
    public RecipeCatalogDto View { get; private set; } = new(Array.Empty<POS.Core.Models.NotebookRecipe>(), Array.Empty<POS.Core.Models.IngredientCatalogItem>());
    public string ActiveTab { get; private set; } = "list";
    public IReadOnlyList<MenuItem> MenuItems { get; private set; } = Array.Empty<MenuItem>();
    public IReadOnlyList<Category> Categories { get; private set; } = Array.Empty<Category>();
    [BindProperty] public int? EditId { get; set; }
    [BindProperty] public string Title { get; set; } = string.Empty;
    [BindProperty] public int? MenuItemId { get; set; }
    [BindProperty] public string? Steps { get; set; }
    [BindProperty] public string? Note { get; set; }
    [BindProperty] public List<RecipeItemInput> Items { get; set; } = new();
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }

    public async Task OnGetAsync(string? tab, int? editId, CancellationToken ct)
    {
        ActiveTab = tab == "entry" || editId.HasValue ? "entry" : "list";
        await LoadAsync(ct);
        if (editId.HasValue)
        {
            var r = View.Recipes.FirstOrDefault(x => x.Id == editId.Value);
            if (r is not null)
            {
                EditId = r.Id; Title = r.Title; MenuItemId = r.MenuItemId; Steps = r.Steps; Note = r.Note;
                Items = r.Items.Select(i => new RecipeItemInput { IngredientId = i.IngredientId, IngredientName = i.IngredientName, Quantity = i.Quantity, Unit = i.Unit, AltQuantity = i.AltQuantity, AltUnit = i.AltUnit, Note = i.Note }).ToList();
            }
        }
        if (Items.Count == 0) Items.Add(new RecipeItemInput());
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken ct)
    {
        var result = await saveHandler.HandleAsync(new SaveRecipeRequest(EditId, Title, MenuItemId, Steps, Note, Items), ct);
        if (!result.IsSuccess) { Error = result.Error!.Message; return RedirectToPage(new { tab = "entry", editId = EditId }); }
        Toast = "Đã lưu công thức";
        return RedirectToPage(new { tab = "list" });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(id, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã xoá công thức";
        return RedirectToPage(new { tab = "list" });
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        var result = await getHandler.HandleAsync(ct);
        if (result.Value is not null) View = result.Value;
        var menu = await menuHandler.HandleAsync(ct);
        if (menu.Value is not null)
        {
            MenuItems = menu.Value.Products;
            Categories = menu.Value.Categories;
        }
    }
}

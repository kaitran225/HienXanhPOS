using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Menu;

namespace POS.Web.Pages.Menu;

public sealed class ProductsModel(GetMenuCatalogHandler getHandler, SaveProductHandler saveHandler, DeleteProductHandler deleteHandler) : PageModel
{
    public MenuCatalogDto View { get; private set; } = new(Array.Empty<POS.Core.Models.MenuItem>(), Array.Empty<POS.Core.Models.Category>(), Array.Empty<POS.Core.Models.Discount>());
    public string ActiveTab { get; private set; } = "list";
    public int? Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public decimal SellPrice { get; private set; }
    public int CategoryId { get; private set; }
    public int Quantity { get; private set; }
    public int ReorderLevel { get; private set; }
    public decimal? CostOverride { get; private set; }
    public string? ImagePath { get; private set; }
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }

    public async Task OnGetAsync(string? tab, int? editId, CancellationToken ct)
    {
        ActiveTab = tab == "entry" || editId.HasValue ? "entry" : "list";
        await LoadAsync(ct);
        if (editId.HasValue)
        {
            var p = View.Products.FirstOrDefault(x => x.Id == editId.Value);
            if (p is not null)
            {
                Id = p.Id; Name = p.Name; SellPrice = p.SellPrice; CategoryId = p.CategoryId;
                Quantity = p.Quantity; ReorderLevel = p.ReorderLevel; CostOverride = p.CostOverride; ImagePath = p.ImagePath;
            }
        }
        if (CategoryId == 0 && View.Categories.Count > 0) CategoryId = View.Categories[0].Id;
    }

    public async Task<IActionResult> OnPostSaveAsync(int? Id, string? Name, decimal SellPrice, int CategoryId, int Quantity, int ReorderLevel, decimal? CostOverride, string? ImagePath, CancellationToken ct)
    {
        var result = await saveHandler.HandleAsync(new SaveProductRequest(Id, Name, SellPrice, CategoryId, Quantity, ReorderLevel, CostOverride, ImagePath), ct);
        if (!result.IsSuccess) { Error = result.Error!.Message; return RedirectToPage(new { tab = "entry", editId = Id }); }
        Toast = "Đã lưu sản phẩm";
        return RedirectToPage(new { tab = "list" });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(id, ct);
        Toast = result.IsSuccess ? "Đã xoá sản phẩm" : null;
        Error = result.IsSuccess ? null : result.Error!.Message;
        return RedirectToPage(new { tab = "list" });
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        var result = await getHandler.HandleAsync(ct);
        if (result.Value is not null) View = result.Value;
    }
}

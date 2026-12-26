using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Menu;
using POS.Web.Services;

namespace POS.Web.Pages.Menu;

public sealed class ProductsModel(GetMenuCatalogHandler getHandler, SaveProductHandler saveHandler, DeleteProductHandler deleteHandler, CostBreakdownService costs, IPriceChangePolicy pricePolicy) : PageModel
{
    public MenuCatalogDto View { get; private set; } = new(Array.Empty<POS.Core.Models.MenuItem>(), Array.Empty<POS.Core.Models.Category>(), Array.Empty<POS.Core.Models.Discount>(), new Dictionary<int, int>());
    public string? PriceChangeBlockedMessage { get; private set; }
    public string BusinessHoursLabel { get; private set; } = string.Empty;
    public string ActiveTab { get; private set; } = "list";
    public int? Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public decimal SellPrice { get; private set; }
    public int CategoryId { get; private set; }
    public decimal? CostOverride { get; private set; }
    public string? ImagePath { get; private set; }
    public string? Description { get; private set; }
    public string? EnglishName { get; private set; }
    public string? Code { get; private set; }
    public string? Barcode { get; private set; }
    public bool IsFeatured { get; private set; }
    public bool IsAvailable { get; private set; } = true;
    public IReadOnlyDictionary<int, CostBreakdown> Breakdowns { get; private set; } = new Dictionary<int, CostBreakdown>();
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
                CostOverride = p.CostOverride; ImagePath = p.ImagePath;
                Description = p.Description; EnglishName = p.EnglishName; Code = p.Code; Barcode = p.Barcode;
                IsFeatured = p.IsFeatured; IsAvailable = p.IsAvailable;
            }
        }
        if (CategoryId == 0 && View.Categories.Count > 0) CategoryId = View.Categories[0].Id;
        BusinessHoursLabel = pricePolicy.BusinessHoursLabel;
        if (!pricePolicy.CanChangePrice(out var blocked)) PriceChangeBlockedMessage = blocked;
    }

    public async Task<IActionResult> OnPostSaveAsync(int? Id, string? Name, decimal SellPrice, int CategoryId, decimal? CostOverride, string? ImagePath,
        string? Description, string? EnglishName, string? Code, string? Barcode, bool? IsFeatured, bool? IsAvailable, CancellationToken ct)
    {
        var result = await saveHandler.HandleAsync(new SaveProductRequest(Id, Name, SellPrice, CategoryId, CostOverride, ImagePath,
            Description, EnglishName, Code, Barcode, IsFeatured ?? false, IsAvailable ?? true, User.Identity?.Name ?? "Staff"), ct);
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
        Breakdowns = View.Products.ToDictionary(p => p.Id, p => costs.For(p.CostPrice is > 0m ? p.CostPrice : null, p.SellPrice));
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Application.Features.Inventory;
using POS.Web.ViewModels.Inventory;

namespace POS.Web.Pages.Inventory;

public sealed class IndexModel(GetInventoryHandler getHandler, SaveIngredientHandler saveHandler, DeleteIngredientHandler deleteHandler, SaveIngredientInfoHandler infoHandler, OpenIngredientHandler openHandler, IBusinessClock clock) : PageModel
{
    public InventoryPageViewModel View { get; private set; } = new();
    public string ActiveTab { get; private set; } = "monitor";
    public string Today { get; private set; } = string.Empty;
    public string Soon { get; private set; } = string.Empty;

    [BindProperty] public string ItemName { get; set; } = string.Empty;
    [BindProperty] public string Unit { get; set; } = string.Empty;
    [BindProperty] public decimal Quantity { get; set; }
    [BindProperty] public decimal UnitPrice { get; set; }
    [BindProperty] public decimal TotalPrice { get; set; }
    [BindProperty] public string? PurchaseDate { get; set; }
    [BindProperty] public string? ExpiryDate { get; set; }
    [BindProperty] public string? Note { get; set; }
    [BindProperty] public string? SubUnit { get; set; }
    [BindProperty] public decimal? SubFactor { get; set; }
    [BindProperty] public string? ProductionDate { get; set; }
    [BindProperty] public string? OpenedDate { get; set; }
    [BindProperty] public string? UsedDate { get; set; }
    [BindProperty] public string? FinishedDate { get; set; }
    [BindProperty] public string? UseReason { get; set; }
    [BindProperty] public string? Supplier { get; set; }
    [BindProperty] public int? EditId { get; set; }
    [BindProperty] public decimal? RemainingQty { get; set; }
    [BindProperty] public decimal? OpenedShelfLifeDays { get; set; }
    [BindProperty] public int InfoId { get; set; }
    [BindProperty] public string InfoName { get; set; } = string.Empty;
    [BindProperty] public string InfoUnit { get; set; } = string.Empty;
    [BindProperty] public string? InfoSku { get; set; }
    [BindProperty] public string? InfoBrand { get; set; }
    [BindProperty] public string? InfoCategory { get; set; }
    [BindProperty] public string? InfoStorage { get; set; }
    [BindProperty] public string? InfoNote { get; set; }
    [BindProperty] public string? InfoSubUnit { get; set; }
    [BindProperty] public decimal? InfoSubFactor { get; set; }
    [BindProperty] public decimal InfoMinStock { get; set; }
    [BindProperty] public decimal InfoOpenedShelfLifeDays { get; set; }
    [BindProperty] public List<IngredientConversionInput>? InfoConversions { get; set; }
    [BindProperty] public bool InfoConversionsEdited { get; set; }
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }

    public async Task OnGetAsync(string? tab, int? editId, CancellationToken ct)
    {
        ActiveTab = tab == "imports" || editId.HasValue ? "imports" : "monitor";
        await LoadAsync(ct);
        if (!editId.HasValue) return;
        var entry = View.Ingredients.FirstOrDefault(x => x.Id == editId.Value);
        if (entry is null) return;
        EditId = entry.Id;
        ItemName = entry.ItemName;
        Unit = entry.Unit;
        Quantity = entry.Quantity;
        RemainingQty = entry.RemainingQty ?? entry.Quantity;
        UnitPrice = entry.UnitPrice;
        TotalPrice = entry.TotalPrice;
        PurchaseDate = entry.PurchaseDate;
        ExpiryDate = entry.ExpiryDate;
        ProductionDate = entry.ProductionDate;
        OpenedDate = entry.OpenedDate;
        UsedDate = entry.UsedDate;
        FinishedDate = entry.FinishedDate;
        UseReason = entry.UseReason;
        Supplier = entry.Supplier;
        Note = entry.Note;
        var conv = View.Catalog.FirstOrDefault(c => string.Equals(c.Name, entry.ItemName, StringComparison.OrdinalIgnoreCase))?
            .Conversions.FirstOrDefault(c => string.Equals(c.FromUnit, entry.Unit, StringComparison.OrdinalIgnoreCase));
        if (conv is not null)
        {
            SubUnit = conv.ToUnit;
            SubFactor = conv.Factor;
        }
        var catalogItem = entry.IngredientId.HasValue ? View.Catalog.FirstOrDefault(c => c.Id == entry.IngredientId.Value) : null;
        OpenedShelfLifeDays = entry.OpenedShelfLifeDays > 0m ? entry.OpenedShelfLifeDays : catalogItem?.OpenedShelfLifeDays ?? 0m;
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken ct)
    {
        var result = await saveHandler.HandleAsync(new SaveIngredientRequest(
            EditId, ItemName, Unit, Quantity, UnitPrice, TotalPrice, PurchaseDate, ExpiryDate, Note,
            ProductionDate, OpenedDate, UsedDate, FinishedDate, UseReason, Supplier, SubUnit, SubFactor, RemainingQty, OpenedShelfLifeDays), ct);
        if (!result.IsSuccess)
        {
            Error = result.Error!.Message;
            ActiveTab = "imports";
            await LoadAsync(ct);
            return Page();
        }
        Toast = EditId.HasValue ? "Đã cập nhật lần nhập" : "Đã lưu nguyên liệu";
        return RedirectToPage(new { tab = "imports" });
    }

    public async Task<IActionResult> OnPostOpenAsync(int id, decimal openQty, string? openedDate, decimal? openedShelfLifeDays, CancellationToken ct)
    {
        var result = await openHandler.HandleAsync(id, openQty, openedDate, openedShelfLifeDays, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã mở bao bì: tách thành thẻ đã mở và phần chưa mở riêng.";
        return RedirectToPage(new { tab = "imports" });
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(id, ct);
        Toast = result.IsSuccess ? "Đã xoá nguyên liệu" : null;
        Error = result.IsSuccess ? null : result.Error!.Message;
        return RedirectToPage(new { tab = "imports" });
    }

    public async Task<IActionResult> OnPostInfoAsync(CancellationToken ct)
    {
        var result = await infoHandler.HandleAsync(new SaveIngredientInfoRequest(InfoId, InfoName, InfoUnit, InfoSku, InfoBrand, InfoCategory, InfoStorage, InfoNote, InfoSubUnit, InfoSubFactor, InfoMinStock, InfoConversions, InfoConversionsEdited, InfoOpenedShelfLifeDays), ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã cập nhật thông tin nguyên liệu";
        return RedirectToPage(new { tab = "monitor" });
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        var businessToday = clock.BusinessToday();
        Today = businessToday.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        Soon = businessToday.AddDays(7).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var result = await getHandler.HandleAsync(null, null, ct);
        View = new InventoryPageViewModel
        {
            Ingredients = result.Value?.Ingredients ?? Array.Empty<POS.Core.Models.IngredientEntry>(),
            Catalog = result.Value?.Catalog ?? Array.Empty<POS.Core.Models.IngredientCatalogItem>(),
            ErrorMessage = Error
        };
    }
}

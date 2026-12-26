using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Application.Features.Inventory;
using POS.Web.ViewModels.Inventory;

namespace POS.Web.Pages.Inventory;

public sealed class IndexModel(GetInventoryHandler getHandler, GetIngredientCategoriesHandler categoryHandler, GetIngredientSchedulesHandler scheduleHandler, SaveIngredientHandler saveHandler, SaveIngredientScheduleHandler saveScheduleHandler, DeleteIngredientScheduleHandler deleteScheduleHandler, SaveDueImportsHandler dueImportsHandler, FinishIngredientHandler finishHandler, DeleteIngredientHandler deleteHandler, DeleteCatalogIngredientHandler deleteCatalogHandler, SaveIngredientInfoHandler infoHandler, OpenIngredientHandler openHandler, IFinanceRepository financeRepo, IBusinessClock clock) : PageModel
{
    public sealed class BulkImportRow
    {
        public string? ItemName { get; set; }
        public string? Unit { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
        public string? ExpiryDate { get; set; }
        public string? Note { get; set; }
    }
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
    [BindProperty] public string? Sku { get; set; }
    [BindProperty] public string? Brand { get; set; }
    [BindProperty] public string? Category { get; set; }
    [BindProperty] public string? Storage { get; set; }
    [BindProperty] public string? CatalogNote { get; set; }
    [BindProperty] public decimal? MinStock { get; set; }
    [BindProperty] public int? EditId { get; set; }
    public string EditReturnUrl => Uri.EscapeDataString(HttpContext.Request.Path + HttpContext.Request.QueryString);
    [BindProperty] public string? ReturnUrl { get; set; }
    public int? PreviousEditId { get; private set; }
    public int? NextEditId { get; private set; }
    [BindProperty] public bool PostToFinance { get; set; } = true;
    [BindProperty] public decimal? RemainingQty { get; set; }
    [BindProperty] public decimal? OpenedShelfLifeDays { get; set; }
    [BindProperty] public bool BulkPostToFinance { get; set; } = true;
    [BindProperty] public string? BulkPurchaseDate { get; set; }
    [BindProperty] public string? BulkSupplier { get; set; }
    public IReadOnlySet<int> FinanceLinkedIds { get; private set; } = new HashSet<int>();
    [BindProperty] public List<BulkImportRow> BulkRows { get; set; } = new();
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

    public async Task OnGetAsync(string? tab, int? editId, string? returnUrl, CancellationToken ct)
    {
        ActiveTab = tab == "bulk" ? "bulk" : tab == "imports" || editId.HasValue ? "imports" : "monitor";
        ReturnUrl = NormalizeReturnUrl(returnUrl);
        await LoadAsync(ct);
        if (ActiveTab == "bulk" && BulkRows.Count == 0) BulkRows.Add(new BulkImportRow());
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
        var catalogItem = entry.IngredientId.HasValue
            ? View.Catalog.FirstOrDefault(c => c.Id == entry.IngredientId.Value)
            : View.Catalog.FirstOrDefault(c => string.Equals(c.Name, entry.ItemName, StringComparison.OrdinalIgnoreCase));
        var conv = catalogItem?.Conversions.FirstOrDefault(c => string.Equals(c.FromUnit, entry.Unit, StringComparison.OrdinalIgnoreCase));
        if (conv is not null)
        {
            SubUnit = conv.ToUnit;
            SubFactor = conv.Factor;
        }
        OpenedShelfLifeDays = entry.OpenedShelfLifeDays > 0m ? entry.OpenedShelfLifeDays : catalogItem?.OpenedShelfLifeDays ?? 0m;
        Sku = catalogItem?.Sku;
        Brand = !string.IsNullOrWhiteSpace(entry.Brand) ? entry.Brand : catalogItem?.Brand;
        Category = catalogItem?.Category;
        Storage = catalogItem?.Storage;
        CatalogNote = catalogItem?.Note;
        MinStock = catalogItem?.MinStock ?? 0m;
        PostToFinance = FinanceLinkedIds.Contains(entry.Id);
        var nav = await GetNavIdsAsync(entry.Id, ct);
        PreviousEditId = nav.Previous;
        NextEditId = nav.Next;
    }

    public async Task<IActionResult> OnPostSaveAsync(string? editNav, CancellationToken ct)
    {
        var result = await saveHandler.HandleAsync(new SaveIngredientRequest(
            EditId, ItemName, Unit, Quantity, UnitPrice, TotalPrice, PurchaseDate, ExpiryDate, Note,
            ProductionDate, OpenedDate, UsedDate, FinishedDate, UseReason, Supplier, SubUnit, SubFactor, RemainingQty, OpenedShelfLifeDays,
            PostToFinance: PostToFinance, Sku: Sku, Brand: Brand, Category: Category, Storage: Storage, CatalogNote: CatalogNote, MinStock: MinStock), ct);
        if (!result.IsSuccess)
        {
            Error = result.Error!.Message;
            ActiveTab = "imports";
            await LoadAsync(ct);
            if (EditId.HasValue)
            {
                var nav = await GetNavIdsAsync(EditId.Value, ct);
                PreviousEditId = nav.Previous;
                NextEditId = nav.Next;
            }
            return Page();
        }
        Toast = EditId.HasValue ? "Đã cập nhật lần nhập" : "Đã lưu nguyên liệu";
        if (EditId.HasValue && !string.IsNullOrWhiteSpace(editNav))
        {
            var nav = await GetNavIdsAsync(EditId.Value, ct);
            PreviousEditId = nav.Previous;
            NextEditId = nav.Next;
            int? target = editNav == "prev" ? PreviousEditId : editNav == "next" ? NextEditId : null;
            if (target.HasValue)
            {
                var route = new Dictionary<string, object?> { ["tab"] = "imports", ["editId"] = target.Value };
                if (!string.IsNullOrWhiteSpace(ReturnUrl)) route["returnUrl"] = ReturnUrl;
                return RedirectToPage(route);
            }
        }
        var safeReturn = NormalizeReturnUrl(ReturnUrl);
        if (!string.IsNullOrWhiteSpace(safeReturn)) return Redirect(safeReturn);
        return RedirectToPage(new { tab = "imports" });
    }

    public async Task<IActionResult> OnPostBulkImportAsync(CancellationToken ct)
    {
        ActiveTab = "bulk";
        await LoadAsync(ct);
        var rows = (BulkRows ?? new()).Where(r =>
            !string.IsNullOrWhiteSpace(r.ItemName) || r.Quantity > 0m || r.UnitPrice > 0m || r.TotalPrice > 0m).ToList();
        if (rows.Count == 0)
        {
            Error = "Vui lòng nhập ít nhất một nguyên liệu.";
            BulkRows = new List<BulkImportRow> { new() };
            return Page();
        }
        var purchaseDate = string.IsNullOrWhiteSpace(BulkPurchaseDate) ? Today : BulkPurchaseDate.Trim();
        var errors = new List<string>();
        var saved = 0;
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var catalogItem = View.Catalog.FirstOrDefault(c => string.Equals(c.Name, (row.ItemName ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase));
            var unit = string.IsNullOrWhiteSpace(row.Unit) ? catalogItem?.Unit ?? string.Empty : row.Unit.Trim();
            string? subUnit = null;
            decimal? subFactor = null;
            if (POS.Core.Services.StandardMeasurement.IsPackaging(unit))
            {
                var conv = catalogItem?.Conversions.FirstOrDefault(c => string.Equals(c.FromUnit, unit, StringComparison.OrdinalIgnoreCase))
                    ?? catalogItem?.Conversions.FirstOrDefault(c => string.Equals(c.FromUnit, catalogItem.Unit, StringComparison.OrdinalIgnoreCase));
                if (conv is not null)
                {
                    subUnit = conv.ToUnit;
                    subFactor = conv.Factor;
                }
            }
            var result = await saveHandler.HandleAsync(new SaveIngredientRequest(
                null, row.ItemName, unit, row.Quantity, row.UnitPrice, row.TotalPrice, purchaseDate, row.ExpiryDate, row.Note,
                Supplier: BulkSupplier, SubUnit: subUnit, SubFactor: subFactor, PostToFinance: BulkPostToFinance), ct);
            if (result.IsSuccess) saved++;
            else errors.Add($"Dòng {i + 1} ({row.ItemName ?? "?"}): {result.Error!.Message}");
        }
        if (errors.Count > 0)
        {
            Error = saved > 0
                ? $"Đã nhập {saved}/{rows.Count} dòng. " + string.Join(" ", errors.Take(4))
                : string.Join(" ", errors.Take(4));
            BulkRows = rows;
            return Page();
        }
        Toast = $"Đã nhập {saved} nguyên liệu (mỗi nguyên liệu là một thẻ riêng).";
        return RedirectToPage(new { tab = "imports" });
    }
    public async Task<IActionResult> OnPostOpenAsync(int id, decimal openQty, string? openedDate, decimal? openedShelfLifeDays, CancellationToken ct)
    {
        var result = await openHandler.HandleAsync(id, openQty, openedDate, openedShelfLifeDays, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã mở bao bì: tách thành thẻ đã mở và phần chưa mở riêng.";
        return RedirectToPage(new { tab = "imports" });
    }
    public async Task<IActionResult> OnPostFinishAsync(int id, CancellationToken ct)
    {
        var result = await finishHandler.HandleAsync(id, ct);
        if (result.IsSuccess) Toast = "Đã đánh dấu lô đã dùng hết";
        else Error = result.Error!.Message;
        return RedirectToPage(new { tab = "monitor" });
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(id, ct);
        Toast = result.IsSuccess ? "Đã xoá nguyên liệu" : null;
        Error = result.IsSuccess ? null : result.Error!.Message;
        return RedirectToPage(new { tab = "imports" });
    }

    public async Task<IActionResult> OnPostDeleteCatalogAsync(int id, CancellationToken ct)
    {
        var result = await deleteCatalogHandler.HandleAsync(id, ct);
        Toast = result.IsSuccess ? "Đã xoá nguyên liệu" : null;
        Error = result.IsSuccess ? null : result.Error!.Message;
        return RedirectToPage(new { tab = "monitor" });
    }
    public async Task<IActionResult> OnPostSaveScheduleAsync(int id, CancellationToken ct)
    {
        var result = await saveScheduleHandler.HandleAsync(id, ct);
        Toast = result.IsSuccess ? "Đã bật lặp lại hằng ngày cho nguyên liệu" : null;
        Error = result.IsSuccess ? null : result.Error!.Message;
        return RedirectToPage(new { tab = "imports" });
    }
    public async Task<IActionResult> OnPostDeleteScheduleAsync(int ingredientId, CancellationToken ct)
    {
        var result = await deleteScheduleHandler.HandleAsync(ingredientId, ct);
        Toast = result.IsSuccess ? "Đã tắt lặp lại hằng ngày" : null;
        Error = result.IsSuccess ? null : result.Error!.Message;
        return RedirectToPage(new { tab = "imports" });
    }
    public async Task<IActionResult> OnPostSaveDueImportsAsync(CancellationToken ct)
    {
        var result = await dueImportsHandler.HandleAsync(ct);
        if (result.IsSuccess)
        {
            var value = result.Value!;
            Toast = value.Saved > 0 ? $"Đã lưu {value.Saved} lần nhập cho hôm nay" : "Hôm nay không có lần nhập định kỳ nào cần lưu.";
            if (value.Errors.Count > 0) Error = string.Join(" ", value.Errors);
        }
        else Error = result.Error!.Message;
        return RedirectToPage(new { tab = "imports" });
    }
    public async Task<IActionResult> OnGetInfoModalAsync(int id, CancellationToken ct)
    {
        var inventoryTask = getHandler.HandleAsync(null, null, ct);
        var categoriesTask = categoryHandler.HandleAsync(ct);
        await Task.WhenAll(inventoryTask, categoriesTask).ConfigureAwait(false);
        var result = await inventoryTask.ConfigureAwait(false);
        var categories = await categoriesTask.ConfigureAwait(false);
        var cat = result.Value?.Catalog.FirstOrDefault(c => c.Id == id);
        if (cat is null) return NotFound();
        return Partial("_IngredientInfoModal", new POS.Web.ViewModels.Inventory.IngredientInfoModalModel
        {
            Item = cat,
            Categories = categories.Value ?? Array.Empty<POS.Core.Models.IngredientCategory>()
        });
    }

    public async Task<IActionResult> OnPostInfoAsync(CancellationToken ct)
    {
        var result = await infoHandler.HandleAsync(new SaveIngredientInfoRequest(InfoId, InfoName, InfoUnit, InfoSku, InfoBrand, InfoCategory, InfoStorage, InfoNote, InfoSubUnit, InfoSubFactor, InfoMinStock, InfoConversions, InfoConversionsEdited, InfoOpenedShelfLifeDays), ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã cập nhật thông tin nguyên liệu";
        return RedirectToPage(new { tab = "monitor" });
    }

    private static string? NormalizeReturnUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        var value = url.Trim();
        if (!string.Equals(value, "/inventory", StringComparison.OrdinalIgnoreCase)
            && !value.StartsWith("/inventory/", StringComparison.OrdinalIgnoreCase)
            && !value.StartsWith("/inventory?", StringComparison.OrdinalIgnoreCase)) return null;
        if (value.StartsWith("//", StringComparison.Ordinal)) return null;
        if (value.Any(char.IsControl)) return null;
        return value;
    }
    private async Task<(int? Previous, int? Next)> GetNavIdsAsync(int currentId, CancellationToken ct)
    {
        var result = await getHandler.HandleAsync(null, null, ct).ConfigureAwait(false);
        var entries = result.Value?.Ingredients ?? Array.Empty<POS.Core.Models.IngredientEntry>();
        var catalogNames = (result.Value?.Catalog ?? Array.Empty<POS.Core.Models.IngredientCatalogItem>()).ToDictionary(c => c.Id, c => c.Name);
        string MasterName(POS.Core.Models.IngredientEntry e) =>
            e.IngredientId.HasValue && catalogNames.TryGetValue(e.IngredientId.Value, out var masterName)
                ? masterName
                : string.IsNullOrWhiteSpace(e.ItemName) ? "Khác" : e.ItemName.Trim();
        var ordered = entries
            .GroupBy(MasterName, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .SelectMany(g => g.OrderByDescending(x => x.PurchaseDate, StringComparer.Ordinal).ThenByDescending(x => x.Id))
            .Select(x => x.Id).ToList();
        var index = ordered.IndexOf(currentId);
        if (index < 0) return (null, null);
        return (index > 0 ? ordered[index - 1] : null, index < ordered.Count - 1 ? ordered[index + 1] : null);
    }
    private async Task LoadAsync(CancellationToken ct)
    {
        var businessToday = clock.BusinessToday();
        Today = businessToday.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        Soon = businessToday.AddDays(7).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var inventoryTask = getHandler.HandleAsync(null, null, ct);
        var categoriesTask = categoryHandler.HandleAsync(ct);
        var schedulesTask = scheduleHandler.HandleAsync(ct);
        var financeTask = financeRepo.GetFinanceAsync(null, null, ct);
        await Task.WhenAll(inventoryTask, categoriesTask, schedulesTask, financeTask).ConfigureAwait(false);
        var result = await inventoryTask.ConfigureAwait(false);
        var categoriesResult = await categoriesTask.ConfigureAwait(false);
        var schedulesResult = await schedulesTask.ConfigureAwait(false);
        var ingredientEntries = result.Value?.Ingredients ?? Array.Empty<POS.Core.Models.IngredientEntry>();
        var financeEntries = await financeTask.ConfigureAwait(false);
        FinanceLinkedIds = financeEntries.Where(e => e.IngredientEntryId.HasValue).Select(e => e.IngredientEntryId!.Value).ToHashSet();
        var batchesByIngredient = ingredientEntries
            .Where(e => e.IngredientId.HasValue)
            .GroupBy(e => e.IngredientId!.Value)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<POS.Core.Models.IngredientEntry>)g
                    .OrderBy(e => string.IsNullOrWhiteSpace(e.FinishedDate) ? 0 : 1)
                    .ThenBy(e => string.IsNullOrWhiteSpace(e.OpenedDate) ? 1 : 0)
                    .ThenBy(e => string.IsNullOrWhiteSpace(e.ExpiryDate) ? "9999-12-31" : e.ExpiryDate, StringComparer.Ordinal)
                    .ThenBy(e => e.Id)
                    .ToList());
        View = new InventoryPageViewModel
        {
            Ingredients = ingredientEntries,
            Catalog = result.Value?.Catalog ?? Array.Empty<POS.Core.Models.IngredientCatalogItem>(),
            ErrorMessage = Error,
            BatchesByIngredient = batchesByIngredient,
            IngredientCategories = categoriesResult.Value ?? Array.Empty<POS.Core.Models.IngredientCategory>(),
            Schedules = schedulesResult.Value ?? Array.Empty<POS.Core.Models.IngredientImportSchedule>()
        };
    }
}

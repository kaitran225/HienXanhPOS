using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Application.Features.Inventory;
using POS.Web.ViewModels.Inventory;

namespace POS.Web.Pages.Inventory;

public sealed class HistoryModel(
    GetInventoryHandler getHandler,
    GetIngredientSchedulesHandler scheduleHandler,
    SaveIngredientScheduleHandler saveScheduleHandler,
    DeleteIngredientScheduleHandler deleteScheduleHandler,
    SaveDueImportsHandler dueImportsHandler,
    DeleteIngredientHandler deleteHandler,
    FinishIngredientHandler finishHandler,
    OpenIngredientHandler openHandler,
    IFinanceRepository financeRepo,
    IBusinessClock clock) : PageModel
{
    public InventoryPageViewModel View { get; private set; } = new();
    public string Today { get; private set; } = string.Empty;
    public string Soon { get; private set; } = string.Empty;
    public IReadOnlySet<int> FinanceLinkedIds { get; private set; } = new HashSet<int>();
    [TempData] public string? Toast { get; set; }
    public string EditReturnUrl => Uri.EscapeDataString(HttpContext.Request.Path + HttpContext.Request.QueryString);
    [TempData] public string? Error { get; set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        var businessToday = clock.BusinessToday();
        Today = businessToday.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        Soon = businessToday.AddDays(7).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var inventoryTask = getHandler.HandleAsync(null, null, ct);
        var schedulesTask = scheduleHandler.HandleAsync(ct);
        var financeTask = financeRepo.GetFinanceAsync(null, null, ct);
        await Task.WhenAll(inventoryTask, schedulesTask, financeTask).ConfigureAwait(false);
        var result = await inventoryTask.ConfigureAwait(false);
        var schedules = await schedulesTask.ConfigureAwait(false);
        var financeEntries = await financeTask.ConfigureAwait(false);
        FinanceLinkedIds = financeEntries.Where(e => e.IngredientEntryId.HasValue).Select(e => e.IngredientEntryId!.Value).ToHashSet();
        View = new InventoryPageViewModel
        {
            Ingredients = result.Value?.Ingredients ?? Array.Empty<POS.Core.Models.IngredientEntry>(),
            Catalog = result.Value?.Catalog ?? Array.Empty<POS.Core.Models.IngredientCatalogItem>(),
            Schedules = schedules.Value ?? Array.Empty<POS.Core.Models.IngredientImportSchedule>()
        };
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
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveScheduleAsync(int id, CancellationToken ct)
    {
        var result = await saveScheduleHandler.HandleAsync(id, ct);
        Toast = result.IsSuccess ? "Đã bật lặp lại hằng ngày cho nguyên liệu" : null;
        Error = result.IsSuccess ? null : result.Error!.Message;
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteScheduleAsync(int ingredientId, CancellationToken ct)
    {
        var result = await deleteScheduleHandler.HandleAsync(ingredientId, ct);
        Toast = result.IsSuccess ? "Đã tắt lặp lại hằng ngày" : null;
        Error = result.IsSuccess ? null : result.Error!.Message;
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostFinishAsync(int id, CancellationToken ct)
    {
        var result = await finishHandler.HandleAsync(id, ct);
        if (result.IsSuccess) Toast = "Đã đánh dấu lô đã dùng hết";
        else Error = result.Error!.Message;
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(id, ct);
        Toast = result.IsSuccess ? "Đã xoá nguyên liệu" : null;
        Error = result.IsSuccess ? null : result.Error!.Message;
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostOpenAsync(int id, decimal openQty, string? openedDate, decimal? openedShelfLifeDays, CancellationToken ct)
    {
        var result = await openHandler.HandleAsync(id, openQty, openedDate, openedShelfLifeDays, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã mở bao bì: tách thành thẻ đã mở và phần chưa mở riêng.";
        return RedirectToPage();
    }
}

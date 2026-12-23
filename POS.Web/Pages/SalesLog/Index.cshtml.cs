using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Menu;
using POS.Application.Features.SalesLog;
using POS.Web.ViewModels;

namespace POS.Web.Pages.SalesLog;

public sealed class IndexModel(GetSalesLogHandler getHandler, SaveSalesLogHandler saveHandler, DeleteSalesLogHandler deleteHandler, GetMenuCatalogHandler menuHandler) : PageModel
{
    public SalesLogPageDto View { get; private set; } = new(Array.Empty<POS.Core.Models.DailySaleEntry>(),
        new SalesLogSummary(0m, 0m, 0, 0, 0, 0, 0, 0), Array.Empty<PosSalesLineDto>());
    public string ActiveTab { get; private set; } = "list";
    public IReadOnlyList<string> PagedDates { get; private set; } = Array.Empty<string>();
    public PagerModel Pager { get; private set; } = new();
    public IReadOnlyList<POS.Core.Models.MenuItem> MenuItems { get; private set; } = Array.Empty<POS.Core.Models.MenuItem>();
    [BindProperty] public int? EditId { get; set; }
    [BindProperty] public string? SaleDate { get; set; }
    [BindProperty] public string? ItemName { get; set; }
    [BindProperty] public int Quantity { get; set; } = 1;
    [BindProperty] public decimal UnitPrice { get; set; }
    [BindProperty] public string? Note { get; set; }
    [BindProperty] public string? ReportMode { get; set; } = "auto";
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }

    public async Task OnGetAsync(string? tab, int? editId, int salesPage = 1, CancellationToken ct = default)
    {
        ActiveTab = tab == "entry" || editId.HasValue ? "entry" : "list";
        await LoadAsync(ct);
        var allDates = View.Entries.Select(e => e.SaleDate).Concat(View.PosLines.Select(p => p.SaleDate)).Distinct().OrderByDescending(d => d).ToList();
        var slice = PagerModel.Slice(allDates, salesPage, 5);
        PagedDates = slice.Items;
        Pager = new PagerModel { Page = slice.Page, PageSize = 5, TotalCount = slice.TotalCount, BaseUrl = "/saleslog?tab=list", ParamName = "salesPage", Label = "Phân trang sổ bán hàng" };
        if (SaleDate is null) SaleDate = DateTime.Today.ToString("yyyy-MM-dd");
        if (editId.HasValue)
        {
            var e = View.Entries.FirstOrDefault(x => x.Id == editId.Value);
            if (e is not null)
            {
                EditId = e.Id; SaleDate = e.SaleDate; ItemName = e.ItemName; Quantity = e.Quantity;
                UnitPrice = e.UnitPrice; Note = e.Note; ReportMode = e.ReportMode;
            }
        }
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken ct)
    {
        var result = await saveHandler.HandleAsync(new SaveSalesLogRequest(EditId, SaleDate, ItemName, Quantity, UnitPrice, Note, ReportMode), ct);
        if (!result.IsSuccess) { Error = result.Error!.Message; return RedirectToPage(new { tab = "entry", editId = EditId }); }
        Toast = "Đã lưu số liệu bán hàng";
        return RedirectToPage(new { tab = "list" });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(id, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã xoá số liệu";
        return RedirectToPage(new { tab = "list" });
    }

    public decimal? EffectiveCost(POS.Core.Models.DailySaleEntry e)
    {
        if (e.LineCost.HasValue) return e.LineCost;
        var item = MenuItems.FirstOrDefault(m => string.Equals(m.Name?.Trim(), e.ItemName?.Trim(), StringComparison.OrdinalIgnoreCase));
        return item?.CostPrice is > 0m ? item.CostPrice.Value * e.Quantity : null;
    }
    public decimal? EffectiveProfit(POS.Core.Models.DailySaleEntry e) => EffectiveCost(e) is decimal cost ? e.LineTotal - cost : null;
    public bool CostIsSnapshot(POS.Core.Models.DailySaleEntry e) => e.LineCost.HasValue;
    public string ModeBadge(POS.Core.Models.DailySaleEntry e)
    {
        if (e.ReportMode == "exclude") return "badge-muted|Không tính";
        if (e.ReportMode == "include") return "badge-success|Luôn tính";
        return "badge-success|Tính vào BC";
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        var result = await getHandler.HandleAsync(null, null, ct);
        if (result.Value is not null) View = result.Value;
        var menu = await menuHandler.HandleAsync(ct);
        if (menu.Value is not null) MenuItems = menu.Value.Products;
    }
}

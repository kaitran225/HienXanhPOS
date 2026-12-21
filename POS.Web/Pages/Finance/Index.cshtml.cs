using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Application.Features.Finance;
using POS.Application.Features.Menu;
using POS.Core.Contracts;
using POS.Web.Options;
using POS.Web.Services;

namespace POS.Web.Pages.Finance;

public sealed class IndexModel(
    GetFinanceHandler getHandler,
    SaveFinanceHandler saveHandler,
    DeleteFinanceHandler deleteHandler,
    GetMenuCatalogHandler menuHandler,
    CostBreakdownService costBreakdown,
    ISalesReportService reportService,
    IBusinessClock clock) : PageModel
{
    public sealed record CostRow(string Name, decimal SellPrice, decimal? IngredientCost, decimal Supplies, decimal Operating, decimal Labor, decimal? TotalCost, decimal? CostRatio, decimal? Profit);
    public FinancePageDto View { get; private set; } = new(Array.Empty<POS.Core.Models.FinanceEntry>(), 0m, 0m, 0m);
    public decimal SalesRevenue { get; private set; }
    public decimal TotalIncome => View.Income + SalesRevenue;
    public decimal Balance => TotalIncome - View.Expense;
    public IReadOnlyList<CostRow> CostRows { get; private set; } = Array.Empty<CostRow>();
    public CostOptions CostSettings => costBreakdown.Options;
    public decimal SuppliesPerCup => costBreakdown.SuppliesPerCup;
    public decimal OperatingPerCup => costBreakdown.OperatingPerCup;
    public decimal LaborPerCup => costBreakdown.LaborPerCup;
    public string ActiveTab { get; private set; } = "list";
    [BindProperty] public int? EditId { get; set; }
    [BindProperty] public string? EntryDate { get; set; }
    [BindProperty] public string? Description { get; set; }
    [BindProperty] public string EntryType { get; set; } = "income";
    [BindProperty] public decimal Amount { get; set; }
    [BindProperty] public string? Note { get; set; }
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }

    public async Task OnGetAsync(string? tab, int? editId, string? type, CancellationToken ct)
    {
        ActiveTab = tab == "entry" || editId.HasValue ? "entry" : "list";
        EntryType = string.Equals(type, "expense", StringComparison.OrdinalIgnoreCase) ? "expense" : "income";
        await LoadAsync(ct);
        if (editId.HasValue)
        {
            var e = View.Entries.FirstOrDefault(x => x.Id == editId.Value);
            if (e is not null)
            {
                EditId = e.Id; EntryDate = e.EntryDate; Description = e.Description; Note = e.Note;
                EntryType = e.Income > 0m ? "income" : "expense";
                Amount = e.Income > 0m ? e.Income : e.Expense;
            }
        }
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken ct)
    {
        var isExpense = string.Equals(EntryType, "expense", StringComparison.OrdinalIgnoreCase);
        var income = isExpense ? 0m : Amount;
        var expense = isExpense ? Amount : 0m;
        var result = await saveHandler.HandleAsync(new SaveFinanceRequest(EditId, EntryDate, Description, income, expense, Note), ct);
        if (!result.IsSuccess) { Error = result.Error!.Message; return RedirectToPage(new { tab = "entry", type = isExpense ? "expense" : "income", editId = EditId }); }
        Toast = isExpense ? "Đã lưu khoản chi" : "Đã lưu khoản thu";
        return RedirectToPage(new { tab = "list" });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(id, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã xoá khoản thu/chi";
        return RedirectToPage(new { tab = "list" });
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        var result = await getHandler.HandleAsync(null, null, ct);
        if (result.Value is not null) View = result.Value;
        var today = clock.BusinessToday().ToDateTime(TimeOnly.MinValue);
        var report = await reportService.GetReportAsync(new DateTime(2000, 1, 1), today, ct);
        SalesRevenue = report.Summary.TotalRevenue;
        var menu = await menuHandler.HandleAsync(ct);
        if (menu.Value is null) return;
        CostRows = menu.Value.Products.Select(p =>
        {
            var b = costBreakdown.For(p.CostPrice is > 0m ? p.CostPrice : null, p.SellPrice);
            return new CostRow(p.Name, p.SellPrice, b.IngredientCost, b.SuppliesPerCup, b.OperatingPerCup, b.LaborPerCup, b.TotalCost, b.CostRatioPercent, b.Profit);
        }).Where(r => r.TotalCost.HasValue).ToList();
    }
}

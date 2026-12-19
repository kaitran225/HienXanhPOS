using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Finance;

namespace POS.Web.Pages.Finance;

public sealed class IndexModel(GetFinanceHandler getHandler, SaveFinanceHandler saveHandler, DeleteFinanceHandler deleteHandler) : PageModel
{
    public FinancePageDto View { get; private set; } = new(Array.Empty<POS.Core.Models.FinanceEntry>(), 0m, 0m, 0m);
    public string ActiveTab { get; private set; } = "list";
    [BindProperty] public int? EditId { get; set; }
    [BindProperty] public string? EntryDate { get; set; }
    [BindProperty] public string? Description { get; set; }
    [BindProperty] public decimal Income { get; set; }
    [BindProperty] public decimal Expense { get; set; }
    [BindProperty] public string? Note { get; set; }
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }

    public async Task OnGetAsync(string? tab, int? editId, CancellationToken ct)
    {
        ActiveTab = tab == "entry" || editId.HasValue ? "entry" : "list";
        await LoadAsync(ct);
        if (editId.HasValue)
        {
            var e = View.Entries.FirstOrDefault(x => x.Id == editId.Value);
            if (e is not null) { EditId = e.Id; EntryDate = e.EntryDate; Description = e.Description; Income = e.Income; Expense = e.Expense; Note = e.Note; }
        }
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken ct)
    {
        var result = await saveHandler.HandleAsync(new SaveFinanceRequest(EditId, EntryDate, Description, Income, Expense, Note), ct);
        if (!result.IsSuccess) { Error = result.Error!.Message; return RedirectToPage(new { tab = "entry", editId = EditId }); }
        Toast = "Đã lưu thu chi";
        return RedirectToPage(new { tab = "list" });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(id, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã xoá thu chi";
        return RedirectToPage(new { tab = "list" });
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        var result = await getHandler.HandleAsync(null, null, ct);
        if (result.Value is not null) View = result.Value;
    }
}

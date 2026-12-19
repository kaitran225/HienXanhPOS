using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Shifts;
using POS.Core.Contracts;

namespace POS.Web.Pages.Shift;

public sealed class IndexModel(
    GetCurrentShiftHandler currentHandler,
    StartShiftHandler startHandler,
    EndShiftHandler endHandler,
    IShiftSessionRepository repo) : PageModel
{
    public POS.Core.Models.ShiftSession? Current { get; private set; }
    public IReadOnlyList<POS.Core.Models.ShiftSession> TodayShifts { get; private set; } = Array.Empty<POS.Core.Models.ShiftSession>();
    public string ActiveTab { get; private set; } = "list";
    [BindProperty] public decimal OpeningCash { get; set; }
    [BindProperty] public decimal ClosingCash { get; set; }
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }

    public async Task OnGetAsync(string? tab, CancellationToken ct)
    {
        ActiveTab = tab == "entry" ? "entry" : "list";
        var username = User.Identity?.Name ?? "Staff";
        Current = (await currentHandler.HandleAsync(username, ct)).Value;
        TodayShifts = await repo.GetByDateAsync(DateTime.Today, ct);
    }

    public async Task<IActionResult> OnPostStartAsync(CancellationToken ct)
    {
        var result = await startHandler.HandleAsync(User.Identity?.Name ?? "Staff", OpeningCash, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã mở ca làm việc";
        return RedirectToPage(new { tab = "list" });
    }

    public async Task<IActionResult> OnPostEndAsync(int id, CancellationToken ct)
    {
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "Admin";
        var result = await endHandler.HandleAsync(id, ClosingCash, User.Identity?.Name ?? "Staff", role, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã đóng ca làm việc";
        return RedirectToPage(new { tab = "list" });
    }
}

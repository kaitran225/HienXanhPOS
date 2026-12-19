using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Application.Features.Shifts;
using POS.Core.Contracts;

namespace POS.Web.Pages.Shift;

public sealed class IndexModel(
    GetCurrentShiftHandler currentHandler,
    StartShiftHandler startHandler,
    EndShiftHandler endHandler,
    IShiftSessionRepository repo,
    IOrderRepository orders,
    IBusinessClock clock) : PageModel
{
    public sealed record ShiftReconciliation(int ShiftId, int OrderCount, decimal CashSales, decimal NonCashSales, decimal ExpectedCash, decimal? Variance);
    public POS.Core.Models.ShiftSession? Current { get; private set; }
    public IReadOnlyList<POS.Core.Models.ShiftSession> TodayShifts { get; private set; } = Array.Empty<POS.Core.Models.ShiftSession>();
    public string ActiveTab { get; private set; } = "list";
    public IReadOnlyDictionary<int, ShiftReconciliation> Reconciliation { get; private set; } = new Dictionary<int, ShiftReconciliation>();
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
        var allOrders = await orders.GetAllAsync(ct).ConfigureAwait(false);
        var now = clock.UtcNow;
        var map = new Dictionary<int, ShiftReconciliation>();
        foreach (var shift in TodayShifts)
        {
            var end = shift.EndAt ?? now;
            var scoped = allOrders.Where(o => o.CreatedAt >= shift.StartAt && o.CreatedAt <= end).ToList();
            var cash = scoped.Where(o => string.Equals(o.PaymentMethod, "Cash", StringComparison.OrdinalIgnoreCase)).Sum(o => o.TotalPrice);
            var nonCash = scoped.Where(o => !string.Equals(o.PaymentMethod, "Cash", StringComparison.OrdinalIgnoreCase)).Sum(o => o.TotalPrice);
            var expected = shift.OpeningCash + cash;
            map[shift.Id] = new ShiftReconciliation(
                shift.Id, scoped.Count, cash, nonCash, expected,
                shift.ClosingCash.HasValue ? shift.ClosingCash.Value - expected : null);
        }
        Reconciliation = map;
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

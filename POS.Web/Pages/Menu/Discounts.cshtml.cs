using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Menu;

namespace POS.Web.Pages.Menu;

public sealed class DiscountsModel(GetMenuCatalogHandler getHandler, SaveDiscountHandler saveHandler, DeleteDiscountHandler deleteHandler) : PageModel
{
    public IReadOnlyList<POS.Core.Models.Discount> Discounts { get; private set; } = Array.Empty<POS.Core.Models.Discount>();
    public int? EditId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public decimal Percentage { get; private set; } = 10m;
    public bool IsDisabled { get; private set; }
    public DateTime? StartDate { get; private set; }
    public DateTime? EndDate { get; private set; }
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }

    public async Task OnGetAsync(int? editId, CancellationToken ct)
    {
        var result = await getHandler.HandleAsync(ct);
        Discounts = result.Value?.Discounts ?? Array.Empty<POS.Core.Models.Discount>();
        if (editId.HasValue)
        {
            var d = Discounts.FirstOrDefault(x => x.Id == editId.Value);
            if (d is not null) { EditId = d.Id; Name = d.Name; Description = d.Description; Percentage = d.Percentage; IsDisabled = d.IsDisabled; StartDate = d.StartDate; EndDate = d.EndDate; }
        }
    }

    public async Task<IActionResult> OnPostSaveAsync(int? Id, string? Name, string? Description, decimal Percentage, bool IsDisabled, DateTime? StartDate, DateTime? EndDate, CancellationToken ct)
    {
        var result = await saveHandler.HandleAsync(new SaveDiscountRequest(Id, Name, Description, Percentage, IsDisabled, StartDate, EndDate), ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã lưu giảm giá";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(id, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã xoá giảm giá";
        return RedirectToPage();
    }
}

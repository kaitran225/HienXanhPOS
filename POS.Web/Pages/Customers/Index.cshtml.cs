using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Customers;
using POS.Web.ViewModels;

namespace POS.Web.Pages.Customers;

public sealed class IndexModel(SearchCustomersHandler searchHandler, SaveCustomerHandler saveHandler, DeleteCustomerHandler deleteHandler) : PageModel
{
    public IReadOnlyList<POS.Core.Models.Customer> Customers { get; private set; } = Array.Empty<POS.Core.Models.Customer>();
    public IReadOnlyList<POS.Core.Models.Customer> PagedCustomers { get; private set; } = Array.Empty<POS.Core.Models.Customer>();
    public PagerModel Pager { get; private set; } = new();
    public string? Q { get; private set; }
    public string ActiveTab { get; private set; } = "list";
    [BindProperty] public string? EditPhone { get; set; }
    [BindProperty] public string? Name { get; set; }
    [BindProperty] public string? PhoneNumber { get; set; }
    [BindProperty] public string? Email { get; set; }
    [BindProperty] public string? Address { get; set; }
    [BindProperty] public int? Point { get; set; }
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }

    public async Task OnGetAsync(string? tab, string? q, string? editPhone, int customerPage = 1, CancellationToken ct = default)
    {
        Q = q;
        ActiveTab = tab == "entry" || !string.IsNullOrWhiteSpace(editPhone) ? "entry" : "list";
        await LoadAsync(ct);
        var ordered = Customers.OrderByDescending(c => c.Id).ToList();
        var slice = PagerModel.Slice(ordered, customerPage, 12);
        PagedCustomers = slice.Items;
        var baseUrl = "/customers?tab=list" + (string.IsNullOrWhiteSpace(Q) ? "" : $"&q={Uri.EscapeDataString(Q)}");
        Pager = new PagerModel { Page = slice.Page, PageSize = 12, TotalCount = slice.TotalCount, BaseUrl = baseUrl, ParamName = "customerPage", Label = "Phân trang khách hàng" };
        if (!string.IsNullOrWhiteSpace(editPhone))
        {
            var c = Customers.FirstOrDefault(x => string.Equals(x.PhoneNumber, editPhone, StringComparison.OrdinalIgnoreCase));
            if (c is not null)
            {
                EditPhone = c.PhoneNumber; Name = c.Name; PhoneNumber = c.PhoneNumber; Email = c.Email; Address = c.Address; Point = c.Point;
            }
        }
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken ct)
    {
        var result = await saveHandler.HandleAsync(new SaveCustomerRequest(
            string.IsNullOrWhiteSpace(EditPhone) ? null : 0, Name, PhoneNumber, Email, Address, Point, EditPhone), ct);
        if (!result.IsSuccess) { Error = result.Error!.Message; return RedirectToPage(new { tab = "entry", editPhone = EditPhone }); }
        Toast = "Đã lưu khách hàng";
        return RedirectToPage(new { tab = "list", q = Q });
    }

    public async Task<IActionResult> OnPostDeleteAsync(string phoneNumber, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(phoneNumber, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã xoá khách hàng";
        return RedirectToPage(new { tab = "list" });
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        var result = await searchHandler.HandleAsync(Q, ct);
        if (result.Value is not null) Customers = result.Value;
    }
}

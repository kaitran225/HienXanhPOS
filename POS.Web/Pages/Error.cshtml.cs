using Microsoft.AspNetCore.Mvc.RazorPages;

namespace POS.Web.Pages;

public sealed class ErrorModel : PageModel
{
    public string? RequestId { get; private set; }

    public void OnGet(string? requestId = null)
    {
        RequestId = requestId;
    }
}

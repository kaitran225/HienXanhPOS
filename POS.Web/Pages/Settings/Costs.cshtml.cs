using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace POS.Web.Pages.Settings;

public sealed class CostsModel : PageModel
{
    public IActionResult OnGet() => Redirect("/finance?tab=costs");
    public IActionResult OnPost() => Redirect("/finance?tab=costs");
}

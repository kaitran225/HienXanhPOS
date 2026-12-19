using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace POS.Web.Pages.Menu;

public sealed class IndexModel : PageModel
{
    public IActionResult OnGet() => Redirect("/menu/products");
}

using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using POS.Web.Options;
using POS.Web.Services;

namespace POS.Web.Pages.Settings;

public sealed class IndexModel(
    IOptions<ReceiptOptions> receipt,
    IOptions<TaxOptions> tax,
    IOptions<LoyaltyOptions> loyalty,
    IOptions<StaffOptions> staff,
    IOptions<BusinessOptions> business,
    IOptions<MusicOptions> music,
    IOptions<CostOptions> cost,
    CostBreakdownService costBreakdown) : PageModel
{
    public ReceiptOptions Receipt => receipt.Value;
    public TaxOptions Tax => tax.Value;
    public LoyaltyOptions Loyalty => loyalty.Value;
    public StaffOptions Staff => staff.Value;
    public BusinessOptions Business => business.Value;
    public MusicOptions MusicSettings => music.Value;
    public CostOptions CostSettings => cost.Value;
    public CostBreakdownService Costs => costBreakdown;

    public void OnGet()
    {
    }
}

using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using POS.Web.Options;
using POS.Web.Services;

namespace POS.Web.Pages.Settings;

public sealed class IndexModel(
    IOptions<ReceiptOptions> receipt,
    IOptions<LoyaltyOptions> loyalty,
    IOptions<StaffOptions> staff,
    IOptions<BusinessOptions> business,
    IOptions<MusicOptions> music,
    CostConfigStore costConfig) : PageModel
{
    public ReceiptOptions Receipt => receipt.Value;
    public string TaxName => costConfig.Get().VatName;
    public decimal TaxRate => costConfig.Get().VatRate;
    public LoyaltyOptions Loyalty => loyalty.Value;
    public StaffOptions Staff => staff.Value;
    public BusinessOptions Business => business.Value;
    public string BusinessHoursLabel => string.Join(", ", Business.Hours
        .Where(h => !string.IsNullOrWhiteSpace(h.Open) && !string.IsNullOrWhiteSpace(h.Close))
        .Select(h => $"{h.Open}–{h.Close}"));
    public MusicOptions MusicSettings => music.Value;

    public void OnGet()
    {
    }
}

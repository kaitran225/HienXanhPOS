using System.Text.Json;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using POS.Application.Features.Menu;
using POS.Core.Contracts;
using POS.Web.Options;
using POS.Web.Services;

namespace POS.Web.Pages.Pos;

public sealed class IndexModel(
    IMenuItemRepository items,
    ICategoryRepository categories,
    IProductOptionRepository productOptions,
    IDiscountRepository discounts,
    CostConfigStore costConfig,
    IOptions<ReceiptOptions> receiptOptions,
    IMenuStockEstimator stockEstimator) : PageModel
{
    public string DataJson { get; private set; } = "{}";

    public async Task OnGetAsync(CancellationToken ct)
    {
        var allItems = await items.GetAllAsync(ct);
        var allCategories = await categories.GetAllAsync(ct);
        var groups = await productOptions.GetOptionGroupsAsync(ct);
        var links = await productOptions.GetOptionGroupIdsByMenuItemAsync(ct);
        var estimates = await stockEstimator.EstimateAsync(ct);
        var allDiscounts = await discounts.GetAllAsync(ct);
        var costOptions = costConfig.Get();
        var payload = new
        {
            businessName = receiptOptions.Value.BusinessName,
            bankName = receiptOptions.Value.BankName,
            bankAccountNo = receiptOptions.Value.BankAccountNo,
            bankAccountName = receiptOptions.Value.BankAccountName,
            taxRate = costOptions.VatRate,
            taxName = costOptions.VatName,
            categories = allCategories.Select(c => new { c.Id, c.Name }),
            items = allItems.Select(i => new
            {
                i.Id,
                i.Name,
                i.EnglishName,
                i.Description,
                i.Code,
                i.Barcode,
                i.IsFeatured,
                i.IsAvailable,
                SellPrice = i.SellPrice,
                EstimatedStock = estimates.TryGetValue(i.Id, out var estimated) ? estimated : (int?)null,
                i.CategoryId,
                ImageUrl = i.ImagePath,
                OptionGroupIds = links.TryGetValue(i.Id, out var ids) ? ids : new List<int>()
            }),
            discounts = allDiscounts.Select(d => new
            {
                d.Id,
                d.Name,
                d.Percentage,
                d.IsDisabled,
                StartDate = d.StartDate.ToString("yyyy-MM-dd"),
                EndDate = d.EndDate.ToString("yyyy-MM-dd")
            }),
            optionGroups = groups.Select(g => new
            {
                g.Id,
                g.Name,
                g.OptionType,
                values = g.Values.Select(v => new { v.Id, v.Name, ExtraPrice = v.ExtraPrice ?? 0, v.IsDefault })
            })
        };
        DataJson = JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            .Replace("</", "<\\/", StringComparison.Ordinal);
    }
}

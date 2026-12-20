using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Web.Options;
using POS.Web.Services;

namespace POS.Web.Pages.Settings;

public sealed class CostsModel(CostConfigStore store, CostBreakdownService breakdown) : PageModel
{
    public sealed class SupplyInput
    {
        public string? Name { get; set; }
        public decimal PackPrice { get; set; }
        public decimal PackQuantity { get; set; } = 1m;
        public decimal PerCup { get; set; } = 1m;
    }

    public sealed class OperatingInput
    {
        public string? Name { get; set; }
        public decimal MonthlyAmount { get; set; }
    }

    [BindProperty] public string VatName { get; set; } = "VAT";
    [BindProperty] public decimal VatRatePercent { get; set; } = 10m;
    [BindProperty] public decimal DaysPerMonth { get; set; } = 30m;
    [BindProperty] public decimal CupsPerDay { get; set; } = 30m;
    [BindProperty] public decimal DailyLabor { get; set; }
    [BindProperty] public List<SupplyInput> Supplies { get; set; } = new();
    [BindProperty] public List<OperatingInput> Operating { get; set; } = new();
    public decimal SuppliesPerCup { get; private set; }
    public decimal OperatingPerCup { get; private set; }
    public decimal LaborPerCup { get; private set; }
    [TempData] public string? Toast { get; set; }
    [TempData] public string? Error { get; set; }

    public void OnGet()
    {
        var options = breakdown.Options;
        VatName = options.VatName;
        VatRatePercent = options.VatRate * 100m;
        DaysPerMonth = options.DaysPerMonth;
        CupsPerDay = options.CupsPerDay;
        DailyLabor = options.DailyLabor;
        Supplies = (options.Supplies ?? new()).Select(s => new SupplyInput
        {
            Name = s.Name,
            PackPrice = s.PackPrice,
            PackQuantity = s.PackQuantity,
            PerCup = s.PerCup
        }).ToList();
        Operating = (options.Operating ?? new()).Select(o => new OperatingInput
        {
            Name = o.Name,
            MonthlyAmount = o.MonthlyAmount
        }).ToList();
        RefreshPreview();
    }

    public IActionResult OnPost()
    {
        if (VatRatePercent is < 0m or > 100m)
        {
            Error = "Thuế suất VAT phải nằm trong khoảng 0–100%.";
            RefreshPreview();
            return Page();
        }
        if (DaysPerMonth <= 0m || CupsPerDay <= 0m)
        {
            Error = "Số ngày bán mỗi tháng và số ly mỗi ngày phải lớn hơn 0.";
            RefreshPreview();
            return Page();
        }
        if (DailyLabor < 0m)
        {
            Error = "Chi phí nhân công mỗi ngày không được âm.";
            RefreshPreview();
            return Page();
        }
        var supplies = new List<SupplyCostItem>();
        foreach (var row in Supplies ?? new())
        {
            if (string.IsNullOrWhiteSpace(row.Name)) continue;
            if (row.PackPrice < 0m || row.PackQuantity <= 0m || row.PerCup < 0m)
            {
                Error = "Giá, số lượng trong gói và số dùng mỗi ly của vật tư không hợp lệ.";
                RefreshPreview();
                return Page();
            }
            supplies.Add(new SupplyCostItem
            {
                Name = row.Name.Trim(),
                PackPrice = row.PackPrice,
                PackQuantity = row.PackQuantity,
                PerCup = row.PerCup
            });
        }
        var operating = new List<OperatingCostItem>();
        foreach (var row in Operating ?? new())
        {
            if (string.IsNullOrWhiteSpace(row.Name)) continue;
            if (row.MonthlyAmount < 0m)
            {
                Error = "Chi phí vận hành không được âm.";
                RefreshPreview();
                return Page();
            }
            operating.Add(new OperatingCostItem { Name = row.Name.Trim(), MonthlyAmount = row.MonthlyAmount });
        }
        store.Save(new CostOptions
        {
            VatName = string.IsNullOrWhiteSpace(VatName) ? "VAT" : VatName.Trim(),
            VatRate = VatRatePercent / 100m,
            DaysPerMonth = DaysPerMonth,
            CupsPerDay = CupsPerDay,
            DailyLabor = DailyLabor,
            Supplies = supplies,
            Operating = operating
        });
        Toast = "Đã lưu cấu hình chi phí";
        return RedirectToPage();
    }

    private void RefreshPreview()
    {
        if (DaysPerMonth <= 0m) DaysPerMonth = 30m;
        if (CupsPerDay <= 0m) CupsPerDay = 30m;
        SuppliesPerCup = (Supplies ?? new()).Where(s => s.PackQuantity > 0m).Sum(s => s.PackPrice / s.PackQuantity * s.PerCup);
        var monthly = (Operating ?? new()).Sum(o => o.MonthlyAmount);
        OperatingPerCup = monthly / DaysPerMonth / CupsPerDay;
        LaborPerCup = DailyLabor / CupsPerDay;
    }
}

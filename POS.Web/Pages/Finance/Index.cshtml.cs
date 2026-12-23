using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Application.Features.Finance;
using POS.Application.Features.Menu;
using POS.Core.Contracts;
using POS.Web.Options;
using POS.Web.Services;
using POS.Web.ViewModels;
namespace POS.Web.Pages.Finance;
public sealed class IndexModel(
    GetFinanceHandler getHandler,
    SaveFinanceHandler saveHandler,
    DeleteFinanceHandler deleteHandler,
    IFinanceRepository financeRepo,
    GetMenuCatalogHandler menuHandler,
    CostBreakdownService costBreakdown,
    CostConfigStore costStore,
    ISalesReportService reportService,
    IBusinessClock clock) : PageModel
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
    public FinancePageDto View { get; private set; } = new(Array.Empty<POS.Core.Models.FinanceEntry>(), 0m, 0m, 0m);
    public string ActiveTab { get; private set; } = "list";
    public string ActiveView { get; private set; } = "income";
    public string DisplayMode { get; private set; } = "detail";
    public string IncomeSort { get; private set; } = "date_desc";
    public string ExpenseSort { get; private set; } = "date_desc";
    public sealed record DailyTotal(string Date, decimal Amount, int Count, decimal CapitalAmount = 0m);
    public IReadOnlyList<DailyTotal> IncomeDailyRows { get; private set; } = Array.Empty<DailyTotal>();
    public IReadOnlyList<DailyTotal> ExpenseDailyRows { get; private set; } = Array.Empty<DailyTotal>();
    public int IncomeTotalCount { get; private set; }
    public int ExpenseTotalCount { get; private set; }
    public IReadOnlyList<(string Value, string Label)> SortOptions { get; } = new[]
    {
        ("date_desc", "Ngày mới nhất"),
        ("date_asc", "Ngày cũ nhất"),
        ("amount_desc", "Số tiền lớn nhất"),
        ("amount_asc", "Số tiền nhỏ nhất"),
        ("name_asc", "Diễn giải A–Z")
    };
    public string? From { get; private set; }
    public string? To { get; private set; }
    public string ThisMonthFrom { get; private set; } = string.Empty;
    public string ThisMonthTo { get; private set; } = string.Empty;
    public string LastMonthFrom { get; private set; } = string.Empty;
    public string LastMonthTo { get; private set; } = string.Empty;
    public decimal SalesRevenue { get; private set; }
    public decimal TotalIncome => View.Income + SalesRevenue;
    public decimal Capital => View.Capital;
    public decimal Balance => TotalIncome + Capital - View.Expense;
    public decimal? EstimatedCost { get; private set; }
    public int EstimatedCostMissing { get; private set; }
    public bool HasComparison { get; private set; }
    public string PreviousLabel { get; private set; } = string.Empty;
    public decimal PreviousIncome { get; private set; }
    public decimal PreviousExpense { get; private set; }
    public decimal PreviousCapital { get; private set; }
    public decimal PreviousBalance { get; private set; }
    public decimal IncomeDelta => TotalIncome - PreviousIncome;
    public decimal ExpenseDelta => View.Expense - PreviousExpense;
    public decimal CapitalDelta => Capital - PreviousCapital;
    public decimal BalanceDelta => Balance - PreviousBalance;
    public IReadOnlyList<POS.Core.Models.FinanceEntry> IncomeEntries { get; private set; } = Array.Empty<POS.Core.Models.FinanceEntry>();
    public IReadOnlyList<POS.Core.Models.FinanceEntry> ExpenseEntries { get; private set; } = Array.Empty<POS.Core.Models.FinanceEntry>();
    public PagerModel IncomePager { get; private set; } = new();
    public PagerModel ExpensePager { get; private set; } = new();
    public string ListUrl(string view, string? incomeSort = null, string? expenseSort = null, string? mode = null)
    {
        var parts = new List<string>
        {
            "tab=list", $"view={(view == "expense" ? "expense" : "income")}",
            $"incomeSort={NormalizeSort(incomeSort ?? IncomeSort)}", $"expenseSort={NormalizeSort(expenseSort ?? ExpenseSort)}",
            $"mode={(mode == "daily" ? "daily" : mode == "detail" ? "detail" : DisplayMode)}"
        };
        if (!string.IsNullOrWhiteSpace(From)) parts.Add($"from={From}");
        if (!string.IsNullOrWhiteSpace(To)) parts.Add($"to={To}");
        return "/finance?" + string.Join("&", parts);
    }
    public string DayDetailUrl(string view, string date)
    {
        var normalizedView = view == "expense" ? "expense" : "income";
        return "/finance?tab=list&view=" + normalizedView + $"&incomeSort={IncomeSort}&expenseSort={ExpenseSort}&mode=detail&from={date}&to={date}";
    }
    [BindProperty] public int? EditId { get; set; }
    [BindProperty] public string? EntryDate { get; set; }
    [BindProperty] public string? Description { get; set; }
    [BindProperty] public string EntryType { get; set; } = "income";
    [BindProperty] public string EntryKind { get; set; } = "normal";
    [BindProperty] public string ExpenseKind { get; set; } = "other";
    [BindProperty] public decimal Amount { get; set; }
    [BindProperty] public string? Note { get; set; }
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
    public async Task OnGetAsync(string? tab, int? editId, string? type, string? from, string? to, string? view, string? mode, string? incomeSort, string? expenseSort, int incomePage = 1, int expensePage = 1, CancellationToken ct = default)
    {
        ActiveTab = tab == "costs" ? "costs" : tab == "entry" || editId.HasValue ? "entry" : "list";
        if (ActiveTab == "costs") { LoadCostConfig(); return; }
        ActiveView = string.Equals(view, "expense", StringComparison.OrdinalIgnoreCase) ? "expense" : "income";
        DisplayMode = string.Equals(mode, "daily", StringComparison.OrdinalIgnoreCase) ? "daily" : "detail";
        IncomeSort = NormalizeSort(incomeSort);
        ExpenseSort = NormalizeSort(expenseSort);
        if (DisplayMode == "daily")
        {
            if (IncomeSort == "name_asc") IncomeSort = "date_desc";
            if (ExpenseSort == "name_asc") ExpenseSort = "date_desc";
        }
        EntryType = string.Equals(type, "expense", StringComparison.OrdinalIgnoreCase) ? "expense" : "income";
        var today = clock.BusinessToday();
        var thisMonthFirst = new DateOnly(today.Year, today.Month, 1);
        ThisMonthFrom = thisMonthFirst.ToString("yyyy-MM-dd");
        ThisMonthTo = today.ToString("yyyy-MM-dd");
        var lastMonthLast = thisMonthFirst.AddDays(-1);
        var lastMonthFirst = new DateOnly(lastMonthLast.Year, lastMonthLast.Month, 1);
        LastMonthFrom = lastMonthFirst.ToString("yyyy-MM-dd");
        LastMonthTo = lastMonthLast.ToString("yyyy-MM-dd");
        var parsedFrom = ParseDate(from);
        var parsedTo = ParseDate(to);
        if (parsedFrom.HasValue && parsedTo.HasValue && parsedTo.Value < parsedFrom.Value) (parsedFrom, parsedTo) = (parsedTo, parsedFrom);
        From = parsedFrom?.ToString("yyyy-MM-dd");
        To = parsedTo?.ToString("yyyy-MM-dd");
        await LoadAsync(ct, parsedFrom, parsedTo, today);
        var filterQuery = (string.IsNullOrWhiteSpace(From) ? "" : $"&from={From}") + (string.IsNullOrWhiteSpace(To) ? "" : $"&to={To}");
        var commonQuery = $"incomeSort={IncomeSort}&expenseSort={ExpenseSort}&mode={DisplayMode}{filterQuery}";
        var incomeBaseUrl = $"/finance?tab=list&view=income&{commonQuery}";
        var expenseBaseUrl = $"/finance?tab=list&view=expense&{commonQuery}";
        var incomeAll = View.Entries.Where(e => e.Income > 0m).ToList();
        var expenseAll = View.Entries.Where(e => e.Expense > 0m).ToList();
        IncomeTotalCount = incomeAll.Count;
        ExpenseTotalCount = expenseAll.Count;
        if (DisplayMode == "daily")
        {
            var incomeDays = SortDailyTotals(incomeAll.GroupBy(e => e.EntryDate)
                .Select(g => new DailyTotal(g.Key, g.Sum(e => e.Income), g.Count(),
                    g.Where(e => string.Equals(e.EntryKind, "capital", StringComparison.OrdinalIgnoreCase)).Sum(e => e.Income))), IncomeSort);
            var incomeDaySlice = PagerModel.Slice(incomeDays, incomePage, 8);
            IncomeDailyRows = incomeDaySlice.Items;
            IncomeEntries = Array.Empty<POS.Core.Models.FinanceEntry>();
            IncomePager = new PagerModel { Page = incomeDaySlice.Page, PageSize = 8, TotalCount = incomeDaySlice.TotalCount, BaseUrl = incomeBaseUrl, ParamName = "incomePage", Label = "Phân trang khoản thu theo ngày" };
            var expenseDays = SortDailyTotals(expenseAll.GroupBy(e => e.EntryDate)
                .Select(g => new DailyTotal(g.Key, g.Sum(e => e.Expense), g.Count())), ExpenseSort);
            var expenseDaySlice = PagerModel.Slice(expenseDays, expensePage, 8);
            ExpenseDailyRows = expenseDaySlice.Items;
            ExpenseEntries = Array.Empty<POS.Core.Models.FinanceEntry>();
            ExpensePager = new PagerModel { Page = expenseDaySlice.Page, PageSize = 8, TotalCount = expenseDaySlice.TotalCount, BaseUrl = expenseBaseUrl, ParamName = "expensePage", Label = "Phân trang khoản chi theo ngày" };
        }
        else
        {
            var allIncome = SortEntries(incomeAll, IncomeSort, e => e.Income);
            var incomeSlice = PagerModel.Slice(allIncome, incomePage, 8);
            IncomeEntries = incomeSlice.Items;
            IncomePager = new PagerModel { Page = incomeSlice.Page, PageSize = 8, TotalCount = incomeSlice.TotalCount, BaseUrl = incomeBaseUrl, ParamName = "incomePage", Label = "Phân trang khoản thu" };
            var allExpense = SortEntries(expenseAll, ExpenseSort, e => e.Expense);
            var expenseSlice = PagerModel.Slice(allExpense, expensePage, 8);
            ExpenseEntries = expenseSlice.Items;
            ExpensePager = new PagerModel { Page = expenseSlice.Page, PageSize = 8, TotalCount = expenseSlice.TotalCount, BaseUrl = expenseBaseUrl, ParamName = "expensePage", Label = "Phân trang khoản chi" };
        }
        if (editId.HasValue)
        {
            var e = View.Entries.FirstOrDefault(x => x.Id == editId.Value);
            if (e is not null)
            {
                if (e.IngredientEntryId.HasValue)
                {
                    Error = SaveFinanceHandler.LinkedInventoryMessage;
                    ActiveTab = "list";
                    return;
                }
                EditId = e.Id; EntryDate = e.EntryDate; Description = e.Description; Note = e.Note;
                EntryType = e.Income > 0m ? "income" : "expense";
                EntryKind = string.Equals(e.EntryKind, "capital", StringComparison.OrdinalIgnoreCase) ? "capital" : "normal";
                ExpenseKind = string.Equals(e.ExpenseKind, "ingredient", StringComparison.OrdinalIgnoreCase) ? "ingredient" : "other";
                Amount = e.Income > 0m ? e.Income : e.Expense;
            }
        }
    }
    public async Task<IActionResult> OnPostSaveAsync(CancellationToken ct)
    {
        var isExpense = string.Equals(EntryType, "expense", StringComparison.OrdinalIgnoreCase);
        if (isExpense && !EditId.HasValue && Amount > 0m)
        {
            var expenseDate = string.IsNullOrWhiteSpace(EntryDate)
                ? clock.BusinessToday().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
                : EntryDate.Trim();
            var dayEntries = await financeRepo.GetFinanceAsync(expenseDate, expenseDate, ct).ConfigureAwait(false);
            if (dayEntries.Any(e => e.IngredientEntryId.HasValue && e.Expense == Amount))
            {
                Error = "Khoản chi này đã được ghi tự động từ Nhập nguyên liệu cùng ngày và số tiền. Sửa tại Kho → Nhập nguyên liệu thay vì nhập trùng.";
                return RedirectToPage(new { tab = "entry", type = "expense" });
            }
        }
        var income = isExpense ? 0m : Amount;
        var expense = isExpense ? Amount : 0m;
        var result = await saveHandler.HandleAsync(new SaveFinanceRequest(EditId, EntryDate, Description, income, expense, Note, EntryKind, isExpense ? ExpenseKind : null), ct);
        if (!result.IsSuccess) { Error = result.Error!.Message; return RedirectToPage(new { tab = "entry", type = isExpense ? "expense" : "income", editId = EditId }); }
        Toast = isExpense ? "Đã lưu khoản chi" : (string.Equals(EntryKind, "capital", StringComparison.OrdinalIgnoreCase) ? "Đã lưu vốn góp" : "Đã lưu khoản thu");
        return RedirectToPage(new { tab = "list" });
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var result = await deleteHandler.HandleAsync(id, ct);
        if (!result.IsSuccess) Error = result.Error!.Message;
        else Toast = "Đã xoá khoản thu/chi";
        return RedirectToPage(new { tab = "list" });
    }
    public IActionResult OnPostSaveCosts()
    {
        ActiveTab = "costs";
        if (VatRatePercent is < 0m or > 100m)
        {
            Error = "Thuế suất VAT phải nằm trong khoảng 0–100%.";
            RefreshCostPreview();
            return Page();
        }
        if (DaysPerMonth <= 0m || CupsPerDay <= 0m)
        {
            Error = "Số ngày bán mỗi tháng và số ly mỗi ngày phải lớn hơn 0.";
            RefreshCostPreview();
            return Page();
        }
        if (DailyLabor < 0m)
        {
            Error = "Chi phí nhân công mỗi ngày không được âm.";
            RefreshCostPreview();
            return Page();
        }
        var supplies = new List<SupplyCostItem>();
        foreach (var row in Supplies ?? new())
        {
            if (string.IsNullOrWhiteSpace(row.Name)) continue;
            if (row.PackPrice < 0m || row.PackQuantity <= 0m || row.PerCup < 0m)
            {
                Error = "Giá, số lượng trong gói và số dùng mỗi ly của vật tư không hợp lệ.";
                RefreshCostPreview();
                return Page();
            }
            supplies.Add(new SupplyCostItem { Name = row.Name.Trim(), PackPrice = row.PackPrice, PackQuantity = row.PackQuantity, PerCup = row.PerCup });
        }
        var operating = new List<OperatingCostItem>();
        foreach (var row in Operating ?? new())
        {
            if (string.IsNullOrWhiteSpace(row.Name)) continue;
            if (row.MonthlyAmount < 0m)
            {
                Error = "Chi phí vận hành không được âm.";
                RefreshCostPreview();
                return Page();
            }
            operating.Add(new OperatingCostItem { Name = row.Name.Trim(), MonthlyAmount = row.MonthlyAmount });
        }
        costStore.Save(new CostOptions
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
        return RedirectToPage(new { tab = "costs" });
    }
    private void LoadCostConfig()
    {
        var options = costBreakdown.Options;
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
        RefreshCostPreview();
    }
    private void RefreshCostPreview()
    {
        if (DaysPerMonth <= 0m) DaysPerMonth = 30m;
        if (CupsPerDay <= 0m) CupsPerDay = 30m;
        SuppliesPerCup = (Supplies ?? new()).Where(s => s.PackQuantity > 0m).Sum(s => s.PackPrice / s.PackQuantity * s.PerCup);
        var monthly = (Operating ?? new()).Sum(o => o.MonthlyAmount);
        OperatingPerCup = monthly / DaysPerMonth / CupsPerDay;
        LaborPerCup = DailyLabor / CupsPerDay;
    }
    private static string NormalizeSort(string? sort) =>
        sort is "date_desc" or "date_asc" or "amount_desc" or "amount_asc" or "name_asc" ? sort : "date_desc";
    private static List<DailyTotal> SortDailyTotals(IEnumerable<DailyTotal> source, string sort)
    {
        var list = source.ToList();
        return sort switch
        {
            "date_asc" => list.OrderBy(d => d.Date, StringComparer.Ordinal).ToList(),
            "amount_desc" => list.OrderByDescending(d => d.Amount).ThenByDescending(d => d.Date, StringComparer.Ordinal).ToList(),
            "amount_asc" => list.OrderBy(d => d.Amount).ThenByDescending(d => d.Date, StringComparer.Ordinal).ToList(),
            _ => list.OrderByDescending(d => d.Date, StringComparer.Ordinal).ToList()
        };
    }
    private static List<POS.Core.Models.FinanceEntry> SortEntries(IEnumerable<POS.Core.Models.FinanceEntry> source, string sort, Func<POS.Core.Models.FinanceEntry, decimal> amount)
    {
        var list = source.ToList();
        return sort switch
        {
            "date_asc" => list.OrderBy(e => e.EntryDate, StringComparer.Ordinal).ThenBy(e => e.Id).ToList(),
            "amount_desc" => list.OrderByDescending(amount).ThenByDescending(e => e.EntryDate, StringComparer.Ordinal).ThenByDescending(e => e.Id).ToList(),
            "amount_asc" => list.OrderBy(amount).ThenByDescending(e => e.EntryDate, StringComparer.Ordinal).ThenByDescending(e => e.Id).ToList(),
            "name_asc" => list.OrderBy(e => e.Description, StringComparer.CurrentCultureIgnoreCase).ThenByDescending(e => e.EntryDate, StringComparer.Ordinal).ThenByDescending(e => e.Id).ToList(),
            _ => list.OrderByDescending(e => e.EntryDate, StringComparer.Ordinal).ThenByDescending(e => e.Id).ToList()
        };
    }
    private static DateOnly? ParseDate(string? value) =>
        DateOnly.TryParseExact((value ?? string.Empty).Trim(), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var parsed) ? parsed : null;
    private async Task LoadAsync(CancellationToken ct, DateOnly? from, DateOnly? to, DateOnly today)
    {
        var result = await getHandler.HandleAsync(From, To, ct);
        if (result.Value is not null) View = result.Value;
        var rangeFrom = from ?? new DateOnly(2000, 1, 1);
        var rangeTo = to ?? today;
        if (rangeTo < rangeFrom) (rangeFrom, rangeTo) = (rangeTo, rangeFrom);
        var report = await reportService.GetReportAsync(rangeFrom.ToDateTime(TimeOnly.MinValue), rangeTo.ToDateTime(TimeOnly.MinValue), ct);
        SalesRevenue = report.Summary.TotalRevenue;
        var menu = await menuHandler.HandleAsync(ct);
        if (menu.Value is null) return;
        var products = menu.Value.Products;
        var costByName = products
            .Select(p => (p.Name, Breakdown: costBreakdown.For(p.CostPrice is > 0m ? p.CostPrice : null, p.SellPrice)))
            .Where(x => x.Breakdown.TotalCost.HasValue)
            .GroupBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Breakdown.TotalCost!.Value, StringComparer.OrdinalIgnoreCase);
        decimal estimated = 0m;
        var missing = 0;
        foreach (var item in report.Items)
        {
            var complete = true;
            var itemUnitCost = costByName.TryGetValue(item.Name.Trim(), out var currentCost) ? currentCost : (decimal?)null;
            var posQuantity = Math.Max(0m, item.Quantity - item.ManualQuantity);
            if (posQuantity > 0m)
            {
                if (itemUnitCost.HasValue) estimated += itemUnitCost.Value * posQuantity;
                else complete = false;
            }
            if (item.ManualQuantity > 0m)
            {
                if (item.ManualRawCost.HasValue) estimated += item.ManualRawCost.Value;
                if (item.ManualMissingQuantity > 0m)
                {
                    if (itemUnitCost.HasValue) estimated += itemUnitCost.Value * item.ManualMissingQuantity;
                    else complete = false;
                }
            }
            if (!complete) missing++;
        }
        EstimatedCost = missing == report.Items.Count && report.Items.Count > 0 ? null : estimated;
        EstimatedCostMissing = missing;
        if (from.HasValue && to.HasValue)
        {
            var days = to.Value.DayNumber - from.Value.DayNumber;
            var prevTo = from.Value.AddDays(-1);
            var prevFrom = prevTo.AddDays(-days);
            var prevFinance = await getHandler.HandleAsync(prevFrom.ToString("yyyy-MM-dd"), prevTo.ToString("yyyy-MM-dd"), ct);
            var prevReport = await reportService.GetReportAsync(prevFrom.ToDateTime(TimeOnly.MinValue), prevTo.ToDateTime(TimeOnly.MinValue), ct);
            var prev = prevFinance.Value;
            PreviousIncome = (prev?.Income ?? 0m) + prevReport.Summary.TotalRevenue;
            PreviousCapital = prev?.Capital ?? 0m;
            PreviousExpense = prev?.Expense ?? 0m;
            PreviousBalance = PreviousIncome + PreviousCapital - PreviousExpense;
            PreviousLabel = $"{prevFrom:dd/MM/yyyy} – {prevTo:dd/MM/yyyy}";
            HasComparison = true;
        }
    }
}

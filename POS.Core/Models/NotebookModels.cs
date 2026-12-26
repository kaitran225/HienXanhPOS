namespace POS.Core.Models;

public sealed class FinanceEntry
{
    public int Id { get; set; }
    public string EntryDate { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
    public string? Note { get; set; }
    public string EntryKind { get; set; } = "normal";
    public string ExpenseKind { get; set; } = "other";
    public int? IngredientEntryId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class IngredientEntry
{
    public int Id { get; set; }
    public int? IngredientId { get; set; }
    public string? PurchaseDate { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal? RemainingQty { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string? ProductionDate { get; set; }
    public string? ExpiryDate { get; set; }
    public string? OpenedDate { get; set; }
    public decimal OpenedShelfLifeDays { get; set; }
    public string? UsedDate { get; set; }
    public string? FinishedDate { get; set; }
    public string? UseReason { get; set; }
    public string? Supplier { get; set; }
    public string? Note { get; set; }
    public string? Brand { get; set; }
    public DateTime CreatedAt { get; set; }
    /// <summary>Original HSD stays intact; opened shelf life caps the effective use-by date.</summary>
    public string? EffectiveExpiryDate
    {
        get
        {
            if (string.IsNullOrWhiteSpace(OpenedDate) || OpenedShelfLifeDays <= 0m) return ExpiryDate;
            if (!DateOnly.TryParseExact(OpenedDate, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var opened)) return ExpiryDate;
            var afterOpen = opened.AddDays((int)Math.Ceiling(OpenedShelfLifeDays)).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            if (string.IsNullOrWhiteSpace(ExpiryDate)) return afterOpen;
            return string.CompareOrdinal(afterOpen, ExpiryDate) < 0 ? afterOpen : ExpiryDate;
        }
    }
}

public sealed class DailySaleEntry
{
    public int Id { get; set; }
    public string SaleDate { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    /// <summary>auto = tính vào báo cáo (mặc định); include = luôn tính; exclude = không tính.</summary>
    public string ReportMode { get; set; } = "auto";
    public decimal? UnitCost { get; set; }
    public decimal? RawCostTotal { get; set; }
    public string CostStatus { get; set; } = "missing";
    /// <summary>Ngày bán có ít nhất một đơn POS (tính lúc đọc số liệu).</summary>
    public bool HasPosOrders { get; set; }
    public decimal LineTotal => Quantity * UnitPrice;
    public decimal? LineCost => RawCostTotal ?? (UnitCost.HasValue ? UnitCost.Value * Quantity : null);
    public decimal? LineProfit => LineCost.HasValue ? LineTotal - LineCost.Value : null;
    public bool CountsInReport() => POS.Core.Services.SalesLogPolicy.Counts(ReportMode, HasPosOrders);
}

public sealed class NotebookRecipe
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int? MenuItemId { get; set; }
    public string Ingredients { get; set; } = string.Empty;
    public string Steps { get; set; } = string.Empty;
    public string? Note { get; set; }
    public List<RecipeIngredient> Items { get; set; } = new();
    public decimal KnownCost { get; set; }
    public decimal? TotalCost { get; set; }
    public bool CostComplete { get; set; }
    public int MissingCostCount { get; set; }
}

public sealed class RecipeIngredient
{
    public int Id { get; set; }
    public int RecipeId { get; set; }
    public int? IngredientId { get; set; }
    public string IngredientName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal? AltQuantity { get; set; }
    public string? AltUnit { get; set; }
    public string? Note { get; set; }
    public decimal? LineCost { get; set; }
    public string? CostReason { get; set; }
    public string? CostPurchaseUnit { get; set; }
}

public sealed class IngredientCatalogItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string? Sku { get; set; }
    public string? Brand { get; set; }
    public string? Category { get; set; }
    public string? Storage { get; set; }
    public string? Note { get; set; }
    public decimal MinStock { get; set; }
    public decimal OpenedShelfLifeDays { get; set; }
    public int OpenedCount { get; set; }
    public List<string> RecipeTitles { get; set; } = new();
    public string? LastPurchaseDate { get; set; }
    public string? ExpiryDate { get; set; }
    public int TrackingCount { get; set; }
    public decimal? LatestUnitPrice { get; set; }
    public string? LatestPriceUnit { get; set; }
    /// <summary>Quantity-weighted average cost of the latest 3 purchase lots, in <see cref="AverageCostUnit"/>.</summary>
    public decimal? AverageUnitCost { get; set; }
    public string? AverageCostUnit { get; set; }
    public int AverageCostLotCount { get; set; }
    public List<IngredientConversion> Conversions { get; set; } = new();
}
public sealed class IngredientConversion
{
    public int Id { get; set; }
    public int IngredientId { get; set; }
    public string FromUnit { get; set; } = string.Empty;
    public string ToUnit { get; set; } = string.Empty;
    public decimal Factor { get; set; }
}

public sealed class IngredientImportSchedule
{
    public int Id { get; set; }
    public int IngredientId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string? Supplier { get; set; }
    public string? Note { get; set; }
    public string? Brand { get; set; }
    public bool PostToFinance { get; set; } = true;
    public bool Active { get; set; } = true;
    public string? LastRunDate { get; set; }
    public string? UpdatedAt { get; set; }
}

public sealed class IngredientCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int IngredientCount { get; set; }
}

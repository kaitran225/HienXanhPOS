namespace POS.Core.Models;

public sealed class RecipeCostResult
{
    public int RecipeId { get; set; }
    public int? MenuItemId { get; set; }
    public decimal KnownCost { get; set; }
    public decimal? TotalCost { get; set; }
    public bool Complete { get; set; }
    public int MissingCount { get; set; }
    public List<RecipeLineCostResult> Lines { get; set; } = new();
}

public sealed class RecipeLineCostResult
{
    public int LineId { get; set; }
    public decimal? Cost { get; set; }
    public string? Reason { get; set; }
    public string? PurchaseUnit { get; set; }
}

public sealed class UnitConversion
{
    public string FromUnit { get; set; } = string.Empty;
    public string ToUnit { get; set; } = string.Empty;
    public decimal Factor { get; set; }
}

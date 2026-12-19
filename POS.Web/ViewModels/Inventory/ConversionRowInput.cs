namespace POS.Web.ViewModels.Inventory;

public sealed class ConversionRowInput
{
    public string? FromUnit { get; set; }
    public string? ToUnit { get; set; }
    public decimal Factor { get; set; } = 1m;
}

public sealed class InventoryPageViewModel
{
    public IReadOnlyList<POS.Core.Models.IngredientEntry> Ingredients { get; init; } = Array.Empty<POS.Core.Models.IngredientEntry>();
    public IReadOnlyList<POS.Core.Models.IngredientCatalogItem> Catalog { get; init; } = Array.Empty<POS.Core.Models.IngredientCatalogItem>();
    public IReadOnlyList<POS.Core.Models.UnitConversion> UnitConversions { get; init; } = Array.Empty<POS.Core.Models.UnitConversion>();
    public string? ErrorMessage { get; init; }
}

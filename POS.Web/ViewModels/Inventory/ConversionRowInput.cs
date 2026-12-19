namespace POS.Web.ViewModels.Inventory;


public sealed class InventoryPageViewModel
{
    public IReadOnlyList<POS.Core.Models.IngredientEntry> Ingredients { get; init; } = Array.Empty<POS.Core.Models.IngredientEntry>();
    public IReadOnlyList<POS.Core.Models.IngredientCatalogItem> Catalog { get; init; } = Array.Empty<POS.Core.Models.IngredientCatalogItem>();
    public string? ErrorMessage { get; init; }
}

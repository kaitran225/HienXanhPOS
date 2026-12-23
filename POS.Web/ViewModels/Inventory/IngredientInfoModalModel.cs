namespace POS.Web.ViewModels.Inventory;

public sealed class IngredientInfoModalModel
{
    public POS.Core.Models.IngredientCatalogItem Item { get; init; } = new();
    public IReadOnlyList<POS.Core.Models.IngredientCategory> Categories { get; init; } = Array.Empty<POS.Core.Models.IngredientCategory>();
}

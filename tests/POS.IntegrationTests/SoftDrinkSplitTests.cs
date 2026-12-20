using Microsoft.Extensions.DependencyInjection;
using POS.Application.Abstractions.Persistence;
using POS.Core.Contracts;
using Xunit;

namespace POS.IntegrationTests;

public sealed class SoftDrinkSplitTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public SoftDrinkSplitTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Soft_drinks_split_into_coca_pepsi_and_sting()
    {
        var items = await _factory.Services.GetRequiredService<IMenuItemRepository>().GetAllAsync();
        Assert.DoesNotContain(items, i => i.Name == "Nước ngọt các loại");
        Assert.Contains(items, i => i.Name == "Coca" && i.SellPrice == 15000m);
        Assert.Contains(items, i => i.Name == "Pepsi" && i.SellPrice == 15000m);
        Assert.Contains(items, i => i.Name == "Sting" && i.SellPrice == 15000m);
        var recipes = await _factory.Services.GetRequiredService<IRecipeRepository>().GetRecipesAsync();
        foreach (var name in new[] { "Coca", "Pepsi", "Sting" })
        {
            var item = items.Single(i => i.Name == name);
            var recipe = recipes.Single(r => r.MenuItemId == item.Id);
            Assert.Contains(recipe.Items, l => l.IngredientName == name && l.Unit == "lon");
        }
    }
}

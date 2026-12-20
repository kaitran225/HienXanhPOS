using System.Net;
using Microsoft.Extensions.DependencyInjection;
using POS.Core.Contracts;
using Xunit;

namespace POS.IntegrationTests;

public sealed class CostBreakdownTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public CostBreakdownTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Menu_products_and_settings_show_full_cost_breakdown()
    {
        using var client = _factory.CreateClient();
        var menu = await client.GetStringAsync("/menu/products");
        Assert.Contains("Tổng CP", menu);
        Assert.Contains("Tỷ lệ", menu);
        Assert.Contains("Vật tư", menu);
        var settings = await client.GetStringAsync("/settings");
        Assert.Contains("Chi phí vận hành & nhân công", settings);
        Assert.Contains("Vật tư/ly:", settings);
        var recipes = await client.GetAsync("/recipes");
        Assert.Equal(HttpStatusCode.OK, recipes.StatusCode);
        var entry = await client.GetStringAsync("/recipes?tab=entry");
        Assert.Contains("name=\"MenuItemId\"", entry);
        Assert.Contains("data-recipe-ingredient", entry);
        var inventory = await client.GetStringAsync("/inventory?tab=monitor");
        Assert.Contains("InfoConversions[", inventory);
        Assert.Contains("data-action=\"add-conversion\"", inventory);
    }

    [Fact]
    public async Task Template_recipe_data_overrides_db_ingredient_cost()
    {
        var items = _factory.Services.GetRequiredService<IMenuItemRepository>();
        var costs = _factory.Services.GetRequiredService<IRecipeCostService>();
        var menu = await items.GetAllAsync();
        var drink = menu.First(m => m.Name == "Cà phê đen nóng");
        var results = await costs.GetRecipeCostsAsync();
        var recipe = results.First(r => r.MenuItemId == drink.Id);
        Assert.True(recipe.Complete);
        Assert.Equal(4851m, recipe.TotalCost!.Value);
        Assert.Contains(menu, m => m.Name == "Cà phê đen đá");
    }
}

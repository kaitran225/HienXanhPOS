using System.Net;
using Microsoft.Extensions.DependencyInjection;
using POS.Core.Contracts;
using POS.Web.Services;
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
        var dashboard = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/"));
        Assert.Contains("Cấu hình chi phí", dashboard);
        var settings = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/settings"));
        Assert.DoesNotContain("Chi phí vận hành & nhân công", settings);
        var recipes = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/recipes"));
        Assert.DoesNotContain("Nhân công ", recipes);
        Assert.DoesNotContain("Vật tư ", recipes);
        var finance = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/finance"));
        Assert.Contains("Giá vốn & chi phí mỗi ly", finance);
        Assert.Contains("Vật tư", finance);
        Assert.Contains("Nhân công", finance);
        Assert.Contains("Tổng", finance);
        var entry = await client.GetStringAsync("/recipes?tab=entry");
        Assert.Contains("name=\"MenuItemId\"", entry);
        Assert.Contains("data-recipe-ingredient", entry);
        var inventory = await client.GetStringAsync("/inventory?tab=monitor");
        Assert.Contains("InfoConversions[", inventory);
        Assert.Contains("data-action=\"add-conversion\"", inventory);
    }

    [Fact]
    public async Task Cost_config_page_saves_and_wires_to_breakdown()
    {
        using var client = AuthTestHelper.CreateNoRedirect(_factory);
        var dashboard = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/"));
        Assert.Contains("/settings/costs", dashboard);
        Assert.Contains("Cấu hình chi phí", dashboard);
        Assert.DoesNotContain("/settings/costs", await client.GetStringAsync("/settings"));
        var page = await client.GetAsync("/settings/costs");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var service = _factory.Services.GetRequiredService<CostBreakdownService>();
        var store = _factory.Services.GetRequiredService<CostConfigStore>();
        var original = service.Options;
        try
        {
            var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
            var post = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/settings/costs", new Dictionary<string, string>
            {
                ["DaysPerMonth"] = "30", ["CupsPerDay"] = "10", ["DailyLabor"] = "200000",
                ["Operating[0].Name"] = "Điện", ["Operating[0].MonthlyAmount"] = "1000000",
                ["Supplies[0].Name"] = "Ly", ["Supplies[0].PackPrice"] = "40000", ["Supplies[0].PackQuantity"] = "50", ["Supplies[0].PerCup"] = "1",
                ["__RequestVerificationToken"] = token
            }));
            Assert.True(post.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther, $"post {(int)post.StatusCode}");
            Assert.Equal(10m, service.Options.CupsPerDay);
            Assert.Equal(800m, service.SuppliesPerCup);
            Assert.Equal(1000000m / 30m / 10m, service.OperatingPerCup);
            Assert.Equal(20000m, service.LaborPerCup);
            var saved = await client.GetStringAsync("/settings/costs");
            Assert.Contains("value=\"10\"", saved);
        }
        finally
        {
            store.Save(original);
        }
        Assert.Equal(original.CupsPerDay, service.Options.CupsPerDay);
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

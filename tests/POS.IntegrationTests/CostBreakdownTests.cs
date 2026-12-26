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
        Assert.Contains("Chi phí vận hành", dashboard);
        var settings = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/settings"));
        Assert.DoesNotContain("Chi phí vận hành & nhân công", settings);
        var recipes = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/recipes"));
        Assert.DoesNotContain("Nhân công ", recipes);
        Assert.DoesNotContain("Vật tư ", recipes);
        Assert.Contains("recipe-bento-card", recipes);
        Assert.Contains("recipe-step-card", recipes);
        Assert.Contains("data-recipe-filter=", recipes);
        Assert.Contains("data-recipe-tile", recipes);
        Assert.Contains("data-recipe-detail", recipes);
        Assert.Contains("id=\"recipe-search\"", recipes);
        Assert.Contains("/js/pages/recipes/list.js", recipes);
        var finance = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/finance"));
        Assert.Contains("/costs/breakdown", finance);
        Assert.Contains("Chi phí vận hành", finance);
        Assert.DoesNotContain("finance-cost-row", finance);
        var breakdown = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/costs/breakdown"));
        Assert.Contains("Giá vốn & chi phí mỗi ly", breakdown);
        Assert.Contains("finance-cost-row", breakdown);
        Assert.Contains("Vật tư", breakdown);
        Assert.Contains("Nhân công", breakdown);
        Assert.Contains("Tổng", breakdown);
        var entry = await client.GetStringAsync("/recipes?tab=entry");
        Assert.Contains("name=\"MenuItemId\"", entry);
        Assert.Contains("data-recipe-ingredient", entry);
        var inventory = await client.GetStringAsync("/inventory?tab=monitor");
        Assert.DoesNotContain("InfoConversions[", inventory);
        Assert.DoesNotContain("name=\"InfoId\"", inventory);
        var match = System.Text.RegularExpressions.Regex.Match(inventory, "data-info-id=\"(\\d+)\"");
        Assert.True(match.Success);
        var modal = await client.GetStringAsync($"/inventory?handler=InfoModal&id={match.Groups[1].Value}");
        Assert.Contains("InfoConversions[", modal);
        Assert.Contains("data-action=\"add-conversion\"", modal);
    }

    [Fact]
    public async Task Cost_config_page_saves_and_wires_to_breakdown()
    {
        using var client = AuthTestHelper.CreateNoRedirect(_factory);
        var dashboard = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/"));
        Assert.Contains("/finance?tab=costs", dashboard);
        Assert.Contains("Chi phí vận hành", dashboard);
        Assert.DoesNotContain("/costs", await client.GetStringAsync("/settings"));
        var legacyCosts = await client.GetAsync("/costs");
        Assert.Equal(HttpStatusCode.Redirect, legacyCosts.StatusCode);
        Assert.Equal("/finance?tab=costs", legacyCosts.Headers.Location?.OriginalString);
        var page = await client.GetAsync("/finance?tab=costs");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var pageHtml = System.Net.WebUtility.HtmlDecode(await page.Content.ReadAsStringAsync());
        Assert.Contains("Chi phí vận hành & nhân công", pageHtml);
        Assert.Contains("Không tự ghi thành khoản chi tiền mặt", pageHtml);
        var service = _factory.Services.GetRequiredService<CostBreakdownService>();
        var store = _factory.Services.GetRequiredService<CostConfigStore>();
        var original = service.Options;
        try
        {
            var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
            var post = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/finance?tab=costs&handler=SaveCosts", new Dictionary<string, string>
            {
                ["VatName"] = "VAT", ["VatRatePercent"] = "8",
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
            Assert.Equal(0.08m, service.Options.VatRate);
            var saved = await client.GetStringAsync("/finance?tab=costs");
            Assert.Contains("value=\"10\"", saved);
            Assert.Contains("value=\"8\"", saved);
            var settings = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/settings"));
            Assert.Contains("VAT: 8", settings);
            var pos = await client.GetStringAsync("/pos");
            Assert.Contains("\"taxRate\":0.08", pos);
            Assert.Contains("\"taxName\":\"VAT\"", pos);
        }
        finally
        {
            store.Save(original);
        }
        Assert.Equal(original.CupsPerDay, service.Options.CupsPerDay);
    }

    [Fact]
    public void Recipe_markdown_renders_safe_step_cards()
    {
        var steps = RecipeMarkdown.RenderSteps("**Đậm** <script>x</script>\n- Bước 2 `code`\n1. Bước 3");
        Assert.Equal(3, steps.Count);
        Assert.Contains("<strong>Đậm</strong>", steps[0]);
        Assert.DoesNotContain("<script>", steps[0]);
        Assert.Contains("Bước 2", steps[1]);
        Assert.Contains("<code>code</code>", steps[1]);
        Assert.Contains("Bước 3", steps[2]);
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
        Assert.Equal(4950m, recipe.TotalCost!.Value);
        Assert.Contains(menu, m => m.Name == "Cà phê đen đá");
    }
}

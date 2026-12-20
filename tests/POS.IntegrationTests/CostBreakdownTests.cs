using System.Net;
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
    }
}

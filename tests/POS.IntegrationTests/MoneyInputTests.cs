using System.Net;
using Xunit;
namespace POS.IntegrationTests;
public sealed class MoneyInputTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public MoneyInputTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Money_inputs_allow_free_amounts_everywhere()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        foreach (var path in new[]
        {
            "/finance?tab=entry&type=expense",
            "/inventory?tab=imports",
            "/inventory?tab=bulk",
            "/menu/products?tab=entry",
            "/saleslog?tab=entry",
            "/finance?tab=costs",
            "/shift?tab=entry"
        })
        {
            var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = System.Net.WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
            Assert.DoesNotContain("step=\"1000\"", html);
            Assert.DoesNotContain("step=\"100\"", html);
            Assert.Contains("step=\"any\"", html);
        }
        var posJs = await client.GetStringAsync("/js/pages/pos/checkout.js");
        Assert.Contains("step=\"any\"", posJs);
        Assert.DoesNotContain("step=\"1000\"", posJs);
        var inventoryHtml = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/inventory?tab=imports"));
        Assert.Contains("class=\"form-details\"", inventoryHtml);
        Assert.Contains("form-sticky-actions", inventoryHtml);
        var productHtml = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/menu/products?tab=entry"));
        Assert.Contains("class=\"form-details\"", productHtml);
        Assert.Contains("form-sticky-actions", productHtml);
        var recipeHtml = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/recipes?tab=entry"));
        Assert.Contains("form-sticky-actions", recipeHtml);
        var shellJs = await client.GetStringAsync("/js/shell.js");
        Assert.Contains("syncNumberInputMode", shellJs);
        Assert.Contains("dataset.submitting", shellJs);
    }
}

using System.Net;
using Xunit;

namespace POS.IntegrationTests;

public sealed class InventoryPageTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public InventoryPageTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Inventory_requires_auth_and_manager_role_and_crud_works()
    {
        using var anon = AuthTestHelper.CreateNoRedirect(_factory);
        var noAuth = await anon.GetAsync("/inventory");
        Assert.Equal(HttpStatusCode.Redirect, noAuth.StatusCode);

        var (cashier, pass, _) = await AuthTestHelper.CreateUserAsync(_factory, "inv-cashier", "Cashier");
        using var cashierClient = await AuthTestHelper.LoginClientAsync(_factory, cashier, pass);
        var denied = await cashierClient.GetAsync("/inventory");
        Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);
        Assert.Contains("/Account/AccessDenied", denied.Headers.Location?.ToString());

        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var page = await client.GetAsync("/inventory");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("Nguyên liệu", System.Net.WebUtility.HtmlDecode(await page.Content.ReadAsStringAsync()));

        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var save = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["ItemName"] = "Test Ingredient", ["Unit"] = "g", ["Quantity"] = "100", ["UnitPrice"] = "50",
            ["PurchaseDate"] = "2026-12-19", ["__RequestVerificationToken"] = token
        }));
        Assert.True(save.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"save {(int)save.StatusCode}");

        var after = await client.GetAsync("/inventory");
        Assert.Contains("Test Ingredient", System.Net.WebUtility.HtmlDecode(await after.Content.ReadAsStringAsync()));

        using var doc = await ParityTestHelpers.GetJsonAsync(client, "/api/ingredients");
        Assert.True(doc.RootElement.GetProperty("entries").GetArrayLength() >= 1);
    }
}

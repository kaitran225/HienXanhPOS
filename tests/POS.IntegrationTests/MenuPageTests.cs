using System.Net;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Features.Menu;
using POS.Core.Contracts;
using Xunit;

namespace POS.IntegrationTests;

public sealed class MenuPageTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public MenuPageTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Menu_pages_crud_works_with_cost_cache_preserved()
    {

        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/menu/products")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/menu/categories")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/menu/discounts")).StatusCode);

        await using (var conn = _factory.Services.GetRequiredService<IDbConnectionFactory>().CreateConnection())
        {
            await conn.OpenAsync();
            await using var fix = conn.CreateCommand();
            fix.CommandText = "UPDATE ingredient_tracking SET expiry_date = '2099-12-31', finished_date = NULL WHERE ingredient_id IN (13, 16)";
            await fix.ExecuteNonQueryAsync();
        }
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var category = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/menu/categories?handler=Save", new Dictionary<string, string>
        {
            ["Name"] = "TestCat", ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, category.StatusCode);

        var items = _factory.Services.GetRequiredService<IMenuItemRepository>();
        var categories = _factory.Services.GetRequiredService<ICategoryRepository>();
        var cat = (await categories.GetAllAsync()).First(c => c.Name == "TestCat");
        var save = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/menu/products?handler=Save", new Dictionary<string, string>
        {
            ["Name"] = "Test Product", ["CategoryId"] = cat.Id.ToString(), ["SellPrice"] = "25000",
            ["CostOverride"] = "12000", ["ImagePath"] = "/images/menu/test.jpg", ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, save.StatusCode);
        var created = (await items.GetAllAsync()).First(i => i.Name == "Test Product");
        Assert.Equal(12000m, created.CostOverride);
        Assert.True(created.IsAvailable);

        // Update without cost override must not wipe cached recipe cost_price.
        var existing = (await items.GetAllAsync()).First(i => i.CostPrice.HasValue);
        var cachedBefore = existing.CostPrice;
        var saveExisting = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/menu/products?handler=Save", new Dictionary<string, string>
        {
            ["Id"] = existing.Id.ToString(), ["Name"] = existing.Name, ["CategoryId"] = existing.CategoryId.ToString(),
            ["SellPrice"] = existing.SellPrice.ToString(System.Globalization.CultureInfo.InvariantCulture), ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, saveExisting.StatusCode);
        var updated = await items.GetByIdAsync(existing.Id);
        Assert.NotNull(updated);
        Assert.Equal(cachedBefore, updated!.CostPrice);

        var handler = _factory.Services.GetRequiredService<DeleteCategoryHandler>();
        var missing = await handler.HandleAsync(999999);
        Assert.False(missing.IsSuccess);
        Assert.Equal("not_found", missing.Error!.Code);

        var listPage = System.Net.WebUtility.HtmlDecode(await (await client.GetAsync("/menu/products")).Content.ReadAsStringAsync());
        Assert.DoesNotContain("Tồn kho", listPage);
        Assert.Contains("ước tính", listPage);
        var posPage = await client.GetAsync("/pos");
        Assert.Equal(HttpStatusCode.OK, posPage.StatusCode);
        Assert.Contains("Test Product", System.Net.WebUtility.HtmlDecode(await posPage.Content.ReadAsStringAsync()));
    }
}

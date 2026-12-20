using System.Net;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Features.Inventory;
using Xunit;

namespace POS.IntegrationTests;

public sealed class InventoryPageTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public InventoryPageTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Inventory_tabs_and_crud_work()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var monitor = await client.GetAsync("/inventory");
        Assert.Equal(HttpStatusCode.OK, monitor.StatusCode);
        Assert.Contains("Nhập nguyên liệu", System.Net.WebUtility.HtmlDecode(await monitor.Content.ReadAsStringAsync()));

        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var save = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["ItemName"] = "Test Ingredient", ["Unit"] = "g", ["Quantity"] = "100", ["UnitPrice"] = "50",
            ["PurchaseDate"] = "2026-12-19", ["__RequestVerificationToken"] = token
        }));
        Assert.True(save.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"save {(int)save.StatusCode}");

        var after = await client.GetAsync("/inventory?tab=imports");
        Assert.Contains("Test Ingredient", System.Net.WebUtility.HtmlDecode(await after.Content.ReadAsStringAsync()));
        var catalog = await _factory.Services.GetRequiredService<POS.Application.Abstractions.Persistence.IIngredientRepository>().GetIngredientCatalogAsync();
        var created = catalog.First(c => c.Name == "Test Ingredient");
        var info = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Info", new Dictionary<string, string>
        {
            ["InfoId"] = created.Id.ToString(), ["InfoName"] = "Test Ingredient", ["InfoUnit"] = "g",
            ["InfoSku"] = "test-001", ["InfoBrand"] = "Test Brand", ["InfoCategory"] = "Bao bì",
            ["InfoStorage"] = "Kho khô", ["InfoNote"] = "Ghi chú thử nghiệm", ["__RequestVerificationToken"] = token
        }));
        Assert.True(info.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"info {(int)info.StatusCode}");
        var conversions = await client.GetAsync("/inventory?tab=monitor");
        var monitorHtml = System.Net.WebUtility.HtmlDecode(await conversions.Content.ReadAsStringAsync());
        Assert.DoesNotContain("conv-modal", monitorHtml);
        Assert.Contains("TEST-001", monitorHtml);
        Assert.Contains("Test Brand", monitorHtml);
        Assert.Contains("Bao bì", monitorHtml);
        Assert.Contains("Kho khô", monitorHtml);
        Assert.Contains("Ghi chú thử nghiệm", monitorHtml);
        var infoHandler = _factory.Services.GetRequiredService<SaveIngredientInfoHandler>();
        var missingSub = await infoHandler.HandleAsync(new SaveIngredientInfoRequest(created.Id, "Test Ingredient", "gói", "TEST-001", "Test Brand"));
        Assert.False(missingSub.IsSuccess);
        Assert.Contains("đơn vị nhỏ hơn", missingSub.Error!.Message, StringComparison.OrdinalIgnoreCase);
        var withSub = await infoHandler.HandleAsync(new SaveIngredientInfoRequest(created.Id, "Test Ingredient", "gói", "TEST-001", "Test Brand", SubUnit: "g", SubFactor: 500));
        Assert.True(withSub.IsSuccess, withSub.Error?.Message);
        var updated = (await _factory.Services.GetRequiredService<POS.Application.Abstractions.Persistence.IIngredientRepository>().GetIngredientCatalogAsync()).First(c => c.Id == created.Id);
        Assert.Contains(updated.Conversions, c => c.FromUnit == "gói" && c.ToUnit == "g" && c.Factor == 500);
        var withExtra = await infoHandler.HandleAsync(new SaveIngredientInfoRequest(created.Id, "Test Ingredient", "gói", "TEST-001", "Test Brand", SubUnit: "g", SubFactor: 500,
            ExtraConversions: new[] { new IngredientConversionInput { FromUnit = "kg", ToUnit = "ml", Factor = 400 } }, ReplaceConversions: true));
        Assert.True(withExtra.IsSuccess, withExtra.Error?.Message);
        var afterExtra = (await _factory.Services.GetRequiredService<POS.Application.Abstractions.Persistence.IIngredientRepository>().GetIngredientCatalogAsync()).First(c => c.Id == created.Id);
        Assert.Contains(afterExtra.Conversions, c => c.FromUnit == "gói" && c.ToUnit == "g" && c.Factor == 500);
        Assert.Contains(afterExtra.Conversions, c => c.FromUnit == "kg" && c.ToUnit == "ml" && c.Factor == 400);
    }
}

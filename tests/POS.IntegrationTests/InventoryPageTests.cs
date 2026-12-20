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
        var repo = _factory.Services.GetRequiredService<POS.Application.Abstractions.Persistence.IIngredientRepository>();
        var createdEntry = (await repo.GetIngredientsAsync(null, null)).First(e => e.ItemName == "Test Ingredient");
        var editPage = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync($"/inventory?tab=imports&editId={createdEntry.Id}"));
        Assert.Contains("Cập nhật lần nhập", editPage);
        Assert.Contains("name=\"RemainingQty\"", editPage);
        var update = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["EditId"] = createdEntry.Id.ToString(), ["ItemName"] = "Test Ingredient", ["Unit"] = "g",
            ["Quantity"] = "25", ["RemainingQty"] = "12.5", ["UnitPrice"] = "1500", ["TotalPrice"] = "37500",
            ["PurchaseDate"] = "2026-12-20", ["ExpiryDate"] = "2027-01-01", ["Supplier"] = "New Supplier",
            ["UseReason"] = "Pha chế", ["Note"] = "Updated note", ["__RequestVerificationToken"] = token
        }));
        Assert.True(update.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"update {(int)update.StatusCode}");
        var updatedEntry = (await repo.GetIngredientsAsync(null, null)).First(e => e.Id == createdEntry.Id);
        Assert.Equal(25m, updatedEntry.Quantity);
        Assert.Equal(12.5m, updatedEntry.RemainingQty);
        Assert.Equal("New Supplier", updatedEntry.Supplier);
        Assert.Equal("Updated note", updatedEntry.Note);
        Assert.Equal("2027-01-01", updatedEntry.ExpiryDate);
    }
}

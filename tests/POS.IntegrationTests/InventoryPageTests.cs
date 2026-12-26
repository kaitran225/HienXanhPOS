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

    [Fact]
    public async Task Opening_packages_splits_into_opened_and_unopened_cards_with_auto_expiry()
    {
        using var client = AuthTestHelper.CreateNoRedirect(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var save = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["ItemName"] = "Milk Bag Test", ["Unit"] = "l", ["Quantity"] = "4", ["UnitPrice"] = "10000", ["TotalPrice"] = "40000",
            ["PurchaseDate"] = "2026-12-20", ["ExpiryDate"] = "2027-01-01", ["__RequestVerificationToken"] = token
        }));
        Assert.True(save.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"save {(int)save.StatusCode}");
        var repo = _factory.Services.GetRequiredService<POS.Application.Abstractions.Persistence.IIngredientRepository>();
        var batch = (await repo.GetIngredientsAsync(null, null)).First(e => e.ItemName == "Milk Bag Test");
        var open = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Open", new Dictionary<string, string>
        {
            ["id"] = batch.Id.ToString(), ["openQty"] = "1", ["openedDate"] = "2026-12-20", ["openedShelfLifeDays"] = "7",
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(open.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"open {(int)open.StatusCode}");
        var rows = (await repo.GetIngredientsAsync(null, null)).Where(e => e.ItemName == "Milk Bag Test").ToList();
        Assert.Equal(2, rows.Count);
        var opened = rows.Single(r => !string.IsNullOrWhiteSpace(r.OpenedDate));
        var unopened = rows.Single(r => string.IsNullOrWhiteSpace(r.OpenedDate));
        Assert.Equal(1m, opened.Quantity);
        Assert.Equal(1m, opened.RemainingQty);
        Assert.Equal("2026-12-20", opened.OpenedDate);
        Assert.Equal(7m, opened.OpenedShelfLifeDays);
        Assert.Equal("2027-01-01", opened.ExpiryDate);
        Assert.Equal("2026-12-27", opened.EffectiveExpiryDate);
        Assert.Equal(3m, unopened.Quantity);
        Assert.Equal(3m, unopened.RemainingQty);
        Assert.Equal("2027-01-01", unopened.ExpiryDate);

        var saveWithOpen = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["ItemName"] = "Milk Bag Test", ["Unit"] = "l", ["Quantity"] = "1", ["UnitPrice"] = "10000", ["TotalPrice"] = "10000",
            ["PurchaseDate"] = "2026-12-21", ["ExpiryDate"] = "2027-03-01", ["OpenedDate"] = "2026-12-21",
            ["OpenedShelfLifeDays"] = "5", ["__RequestVerificationToken"] = token
        }));
        Assert.True(saveWithOpen.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"save with open {(int)saveWithOpen.StatusCode}");
        var savedOpen = (await repo.GetIngredientsAsync(null, null)).Single(e => e.PurchaseDate == "2026-12-21" && e.ItemName == "Milk Bag Test");
        Assert.Equal("2027-03-01", savedOpen.ExpiryDate);
        Assert.Equal("2026-12-26", savedOpen.EffectiveExpiryDate);
        var editOpened = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync($"/inventory?tab=imports&editId={opened.Id}"));
        Assert.Contains("name=\"OpenedShelfLifeDays\"", editOpened);
        Assert.Contains("value=\"7\"", editOpened);
    }
    [Fact]
    public async Task Finish_ingredient_marks_batch_as_used_up()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var save = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["ItemName"] = "Finish Test Ingredient", ["Unit"] = "g", ["Quantity"] = "10", ["UnitPrice"] = "1000", ["TotalPrice"] = "10000",
            ["PurchaseDate"] = "2026-12-20", ["ExpiryDate"] = "2027-01-01", ["__RequestVerificationToken"] = token
        }));
        Assert.True(save.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"save {(int)save.StatusCode}");
        var repo = _factory.Services.GetRequiredService<POS.Application.Abstractions.Persistence.IIngredientRepository>();
        var batch = (await repo.GetIngredientsAsync(null, null)).First(e => e.ItemName == "Finish Test Ingredient");
        var finish = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, $"/inventory?handler=Finish&id={batch.Id}", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(finish.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"finish {(int)finish.StatusCode}");
        var updated = (await repo.GetIngredientsAsync(null, null)).First(e => e.Id == batch.Id);
        Assert.False(string.IsNullOrWhiteSpace(updated.FinishedDate));
        Assert.Equal(updated.FinishedDate, updated.UsedDate);
        Assert.Equal(0m, updated.RemainingQty);
        var monitor = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/inventory"));
        Assert.Contains("Dùng hết", monitor);
        Assert.Contains("Đã kết thúc", monitor);
    }

    [Fact]
    public async Task Editing_from_history_returns_and_saves_to_next_lot()
    {
        using var client = AuthTestHelper.CreateNoRedirect(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        foreach (var purchaseDate in new[] { "2026-12-01", "2026-12-02" })
        {
            var save = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
            {
                ["ItemName"] = "Return Nav Test", ["Unit"] = "g", ["Quantity"] = "5", ["UnitPrice"] = "1000", ["TotalPrice"] = "5000",
                ["PurchaseDate"] = purchaseDate, ["ExpiryDate"] = "2027-06-01", ["__RequestVerificationToken"] = token
            }));
            Assert.True(save.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"save {(int)save.StatusCode}");
        }
        var repo = _factory.Services.GetRequiredService<POS.Application.Abstractions.Persistence.IIngredientRepository>();
        var rows = (await repo.GetIngredientsAsync(null, null)).Where(e => e.ItemName == "Return Nav Test").OrderByDescending(e => e.PurchaseDate).ToList();
        Assert.Equal(2, rows.Count);
        var newer = rows[0];
        var older = rows[1];

        var history = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/inventory/history?q=return"));
        Assert.Contains("/inventory/import?editId=" + newer.Id, history);
        Assert.Contains("returnUrl=%2Finventory%2Fhistory%3Fq%3Dreturn", history);
        var editPage = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync($"/inventory?tab=imports&editId={newer.Id}&returnUrl=%2Finventory%2Fhistory%3Fq%3Dreturn"));
        Assert.Contains("Lưu & lô tiếp theo", editPage);
        Assert.Contains("name=\"ReturnUrl\" value=\"/inventory/history?q=return\"", editPage);

        var next = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["EditId"] = newer.Id.ToString(), ["ItemName"] = "Return Nav Test", ["Unit"] = "g", ["Quantity"] = "5",
            ["UnitPrice"] = "1000", ["TotalPrice"] = "5000", ["PurchaseDate"] = "2026-12-02", ["ExpiryDate"] = "2027-06-01",
            ["ReturnUrl"] = "/inventory/history?q=return", ["editNav"] = "next", ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, next.StatusCode);
        var nextLocation = next.Headers.Location?.ToString() ?? "";
        Assert.Contains("editId=" + older.Id, nextLocation);
        Assert.Contains("returnUrl=%2Finventory%2Fhistory%3Fq%3Dreturn", nextLocation, StringComparison.OrdinalIgnoreCase);

        var back = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["EditId"] = older.Id.ToString(), ["ItemName"] = "Return Nav Test", ["Unit"] = "g", ["Quantity"] = "5",
            ["UnitPrice"] = "1000", ["TotalPrice"] = "5000", ["PurchaseDate"] = "2026-12-01", ["ExpiryDate"] = "2027-06-01",
            ["ReturnUrl"] = "/inventory/history?q=return", ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, back.StatusCode);
        Assert.Equal("/inventory/history?q=return", back.Headers.Location?.ToString());

        var unsafeReturn = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["ItemName"] = "Unsafe Return Test", ["Unit"] = "g", ["Quantity"] = "1", ["UnitPrice"] = "1000", ["TotalPrice"] = "1000",
            ["PurchaseDate"] = "2026-12-03", ["ExpiryDate"] = "2027-06-01", ["ReturnUrl"] = "https://evil.example/", ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, unsafeReturn.StatusCode);
        Assert.StartsWith("/inventory", unsafeReturn.Headers.Location?.ToString());
        Assert.DoesNotContain("evil.example", unsafeReturn.Headers.Location?.ToString() ?? "");
    }

}

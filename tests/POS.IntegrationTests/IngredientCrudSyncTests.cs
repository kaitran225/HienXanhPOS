using System.Net;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Abstractions.Persistence;
using POS.Application.Features.Inventory;
using POS.Application.Features.Recipes;
using Xunit;
namespace POS.IntegrationTests;
public sealed class IngredientCrudSyncTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public IngredientCrudSyncTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Ingredient_master_metadata_syncs_with_import_and_delete_cleans_links()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var save = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["ItemName"] = "Sync Test Garlic", ["Unit"] = "g", ["Quantity"] = "100", ["UnitPrice"] = "50", ["TotalPrice"] = "5000",
            ["PurchaseDate"] = "2026-12-20", ["Sku"] = "sync-001", ["Brand"] = "Test Brand", ["Category"] = "Gia vị",
            ["Storage"] = "Kho khô", ["CatalogNote"] = "Catalog note", ["MinStock"] = "10", ["UseReason"] = "Pha chế",
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(save.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"save {(int)save.StatusCode}");

        var repo = _factory.Services.GetRequiredService<IIngredientRepository>();
        var finance = _factory.Services.GetRequiredService<IFinanceRepository>();
        var catalog = await repo.GetIngredientCatalogAsync();
        var created = catalog.Single(c => c.Name == "Sync Test Garlic");
        Assert.Equal("SYNC-001", created.Sku);
        Assert.Equal("Test Brand", created.Brand);
        Assert.Equal("Gia vị", created.Category);
        Assert.Equal("Kho khô", created.Storage);
        Assert.Equal("Catalog note", created.Note);
        Assert.Equal(10m, created.MinStock);

        var batch = (await repo.GetIngredientsAsync(null, null)).Single(e => e.IngredientId == created.Id);
        Assert.Equal("Pha chế", batch.UseReason);
        Assert.NotNull(await finance.GetFinanceByIngredientEntryIdAsync(batch.Id));

        var monitorHtml = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/inventory?tab=monitor"));
        Assert.Contains($"data-info-id=\"{created.Id}\"", monitorHtml);
        var modalHtml = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync($"/inventory?handler=InfoModal&id={created.Id}"));
        Assert.Contains("DeleteCatalog", modalHtml);
        Assert.Contains("Xoá nguyên liệu", modalHtml);
        var editHtml = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync($"/inventory?tab=imports&editId={batch.Id}"));
        Assert.Contains("name=\"Brand\"", editHtml);
        Assert.Contains("value=\"Test Brand\"", editHtml);
        Assert.Contains("name=\"Sku\"", editHtml);
        Assert.Contains("value=\"SYNC-001\"", editHtml);
        Assert.Contains("data-brand=\"Test Brand\"", editHtml);
        Assert.DoesNotContain("data-use-reason-select", editHtml);
        Assert.Contains("id=\"use-reason\"", editHtml);
        Assert.Contains("list=\"use-reason-list\"", editHtml);
        Assert.Contains("<option value=\"Pha chế\">", editHtml);
        Assert.Contains("<option value=\"Hết hạn\">", editHtml);
        Assert.Contains("name=\"UseReason\"", editHtml);

        var update = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["EditId"] = batch.Id.ToString(), ["ItemName"] = "Sync Test Garlic Renamed", ["Unit"] = "g",
            ["Quantity"] = "100", ["RemainingQty"] = "90", ["UnitPrice"] = "50", ["TotalPrice"] = "5000",
            ["PurchaseDate"] = "2026-12-20", ["Sku"] = "sync-002", ["Brand"] = "New Brand", ["Category"] = "Gia vị",
            ["Storage"] = "Ngăn mát", ["CatalogNote"] = "Updated catalog note", ["MinStock"] = "12",
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(update.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"update {(int)update.StatusCode}");
        var updated = (await repo.GetIngredientCatalogAsync()).Single(c => c.Id == created.Id);
        Assert.Equal("Sync Test Garlic Renamed", updated.Name);
        Assert.Equal("SYNC-002", updated.Sku);
        Assert.Equal("New Brand", updated.Brand);
        Assert.Equal("Ngăn mát", updated.Storage);
        Assert.Equal("Updated catalog note", updated.Note);
        Assert.Equal(12m, updated.MinStock);
        Assert.Equal("Sync Test Garlic Renamed", (await repo.GetIngredientsAsync(null, null)).Single(e => e.Id == batch.Id).ItemName);
        Assert.NotNull(await finance.GetFinanceByIngredientEntryIdAsync(batch.Id));

        var recipes = _factory.Services.GetRequiredService<SaveRecipeHandler>();
        var recipe = await recipes.HandleAsync(new SaveRecipeRequest(null, "Sync Delete Recipe", null, "", null,
            new[] { new RecipeItemInput { IngredientId = created.Id, IngredientName = updated.Name, Quantity = 5, Unit = "g" } }));
        Assert.True(recipe.IsSuccess, recipe.Error?.Message);

        var delete = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, $"/inventory?handler=DeleteCatalog&id={created.Id}", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(delete.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"delete {(int)delete.StatusCode}");
        Assert.DoesNotContain(await repo.GetIngredientCatalogAsync(), c => c.Id == created.Id);
        Assert.DoesNotContain(await repo.GetIngredientsAsync(null, null), e => e.IngredientId == created.Id);
        Assert.Null(await finance.GetFinanceByIngredientEntryIdAsync(batch.Id));
        var storedRecipe = (await _factory.Services.GetRequiredService<IRecipeRepository>().GetRecipesAsync()).Single(r => r.Id == recipe.Value);
        Assert.DoesNotContain(storedRecipe.Items, i => i.IngredientId == created.Id);
    }
    [Fact]
    public async Task Ingredient_lots_keep_individual_brands_and_show_them_on_cards()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var save = _factory.Services.GetRequiredService<SaveIngredientHandler>();
        foreach (var (date, brand, price) in new[] { ("2032-08-01", "TH true milk", 30000m), ("2032-08-02", "Vinamilk", 32000m) })
        {
            var saved = await save.HandleAsync(new SaveIngredientRequest(
                null, "Lot Brand Milk", "g", 1m, price, price, date, null, null, PostToFinance: false, Brand: brand));
            Assert.True(saved.IsSuccess, saved.Error?.Message);
        }
        var repo = _factory.Services.GetRequiredService<IIngredientRepository>();
        var lots = (await repo.GetIngredientsAsync(null, null)).Where(e => e.ItemName == "Lot Brand Milk").OrderBy(e => e.Id).ToList();
        Assert.Equal(new[] { "TH true milk", "Vinamilk" }, lots.Select(e => e.Brand));
        var catalog = (await repo.GetIngredientCatalogAsync()).Single(c => c.Name == "Lot Brand Milk");
        Assert.Equal("Vinamilk", catalog.Brand);

        var monitor = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/inventory"));
        Assert.Contains("TH true milk", monitor);
        Assert.Contains("Vinamilk", monitor);
        Assert.Contains("master-batch-identity", monitor);
        var history = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/inventory/history"));
        Assert.Contains("TH true milk", history);
        Assert.Contains("Vinamilk", history);
    }

}

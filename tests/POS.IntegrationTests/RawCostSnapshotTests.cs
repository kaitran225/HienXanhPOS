using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Abstractions.Persistence;
using POS.Application.Features.Inventory;
using POS.Application.Features.Menu;
using POS.Application.Features.Recipes;
using POS.Application.Features.SalesLog;
using POS.Core.Contracts;
using Xunit;
namespace POS.IntegrationTests;
public sealed class RawCostSnapshotTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public RawCostSnapshotTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Last_three_import_average_drives_recipe_cost_and_manual_sale_snapshot_stays_fixed()
    {
        var saveIngredient = _factory.Services.GetRequiredService<SaveIngredientHandler>();
        foreach (var (date, price) in new[]
        {
            ("2032-01-01", 10m), ("2032-01-02", 18m), ("2032-01-03", 30m), ("2032-01-04", 60m)
        })
        {
            var saved = await saveIngredient.HandleAsync(new SaveIngredientRequest(
                null, "Cost Avg Ing", "g", 100m, price, price * 100m, date, null, null, PostToFinance: false));
            Assert.True(saved.IsSuccess, saved.Error?.Message);
        }
        var ingredientRepo = _factory.Services.GetRequiredService<IIngredientRepository>();
        var ingredient = (await ingredientRepo.GetIngredientCatalogAsync()).Single(i => i.Name == "Cost Avg Ing");
        Assert.Equal("g", ingredient.AverageCostUnit);
        Assert.Equal(3, ingredient.AverageCostLotCount);
        Assert.Equal(36m, ingredient.AverageUnitCost);

        var categories = _factory.Services.GetRequiredService<ICategoryRepository>();
        var categoryId = (await categories.GetAllAsync()).First().Id;
        var saveProduct = _factory.Services.GetRequiredService<SaveProductHandler>();
        var productResult = await saveProduct.HandleAsync(new SaveProductRequest(null, "Cost Snapshot Drink", 50000m, categoryId, null, null));
        Assert.True(productResult.IsSuccess, productResult.Error?.Message);
        var productId = productResult.Value;
        var saveRecipe = _factory.Services.GetRequiredService<SaveRecipeHandler>();
        var recipeResult = await saveRecipe.HandleAsync(new SaveRecipeRequest(null, "Cost Snapshot Recipe", productId, "", null,
            new[] { new RecipeItemInput { IngredientId = ingredient.Id, IngredientName = ingredient.Name, Quantity = 10m, Unit = "g" } }));
        Assert.True(recipeResult.IsSuccess, recipeResult.Error?.Message);

        var costService = _factory.Services.GetRequiredService<IRecipeCostService>();
        var firstCost = (await costService.GetRecipeCostsAsync()).Single(c => c.MenuItemId == productId);
        Assert.True(firstCost.Complete);
        var expectedFirstUnit = 36m * 10m;
        Assert.Equal(expectedFirstUnit, firstCost.TotalCost);

        var saveSale = _factory.Services.GetRequiredService<SaveSalesLogHandler>();
        var saleOne = await saveSale.HandleAsync(new SaveSalesLogRequest(null, "2032-06-01", "Cost Snapshot Drink", 2, 50000m, null, "auto"));
        Assert.True(saleOne.IsSuccess, saleOne.Error?.Message);
        var salesRepo = _factory.Services.GetRequiredService<ISalesLogRepository>();
        var firstEntry = (await salesRepo.GetDailySalesAsync("2032-06-01", "2032-06-01")).Single(e => e.Id == saleOne.Value);
        Assert.Equal("estimated", firstEntry.CostStatus);
        Assert.Equal(expectedFirstUnit, firstEntry.UnitCost);
        Assert.Equal(expectedFirstUnit * 2m, firstEntry.RawCostTotal);
        Assert.Equal(100000m - expectedFirstUnit * 2m, firstEntry.LineProfit);

        var added = await saveIngredient.HandleAsync(new SaveIngredientRequest(
            null, "Cost Avg Ing", "g", 100m, 90m, 9000m, "2032-01-05", null, null, PostToFinance: false));
        Assert.True(added.IsSuccess, added.Error?.Message);
        var changedIngredient = (await ingredientRepo.GetIngredientCatalogAsync()).Single(i => i.Id == ingredient.Id);
        Assert.Equal(60m, changedIngredient.AverageUnitCost);
        var secondCost = (await costService.GetRecipeCostsAsync()).Single(c => c.MenuItemId == productId);
        var expectedSecondUnit = 60m * 10m;
        Assert.Equal(expectedSecondUnit, secondCost.TotalCost);

        var oldEntryAfterImport = (await salesRepo.GetDailySalesAsync("2032-06-01", "2032-06-01")).Single(e => e.Id == saleOne.Value);
        Assert.Equal(expectedFirstUnit, oldEntryAfterImport.UnitCost);
        Assert.Equal(expectedFirstUnit * 2m, oldEntryAfterImport.RawCostTotal);

        var saleTwo = await saveSale.HandleAsync(new SaveSalesLogRequest(null, "2032-06-02", "Cost Snapshot Drink", 1, 50000m, null, "auto"));
        Assert.True(saleTwo.IsSuccess, saleTwo.Error?.Message);
        var secondEntry = (await salesRepo.GetDailySalesAsync("2032-06-02", "2032-06-02")).Single(e => e.Id == saleTwo.Value);
        Assert.Equal(expectedSecondUnit, secondEntry.UnitCost);
        Assert.Equal(expectedSecondUnit, secondEntry.RawCostTotal);

        var reportService = _factory.Services.GetRequiredService<ISalesReportService>();
        var report = await reportService.GetReportAsync(new DateTime(2032, 6, 1), new DateTime(2032, 6, 2));
        var reportItem = report.Items.Single(i => i.Name == "Cost Snapshot Drink");
        Assert.Equal(3m, reportItem.Quantity);
        Assert.Equal(3m, reportItem.ManualQuantity);
        Assert.Equal(expectedFirstUnit * 2m + expectedSecondUnit, reportItem.ManualRawCost);
        Assert.Equal(0m, reportItem.ManualMissingQuantity);

        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var entryHtml = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/saleslog?tab=entry"));
        Assert.Contains("data-cost=", entryHtml);
        Assert.Contains("data-sales-cost-preview", entryHtml);
        var listHtml = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/saleslog?tab=list"));
        Assert.Contains("Vốn ", listHtml);
        Assert.Contains("Lãi ", listHtml);
        var entryJs = await client.GetStringAsync("/js/pages/saleslog/entry.js");
        Assert.Contains("updateCostPreview", entryJs);
    }
    [Fact]
    public async Task Incomplete_recipe_is_not_priced_from_partial_known_cost()
    {
        var ingredientRepo = _factory.Services.GetRequiredService<IIngredientRepository>();
        var saveIngredient = _factory.Services.GetRequiredService<SaveIngredientHandler>();
        var created = await saveIngredient.HandleAsync(new SaveIngredientRequest(
            null, "Incomplete No Price Ing", "g", 100m, 10m, 1000m, "2032-07-02", null, null, PostToFinance: false));
        Assert.True(created.IsSuccess, created.Error?.Message);
        var batch = (await ingredientRepo.GetIngredientsAsync(null, null)).Single(i => i.ItemName == "Incomplete No Price Ing");
        await ingredientRepo.DeleteIngredientAsync(batch.Id);
        var catalog = await ingredientRepo.GetIngredientCatalogAsync();
        var known = catalog.Single(i => i.Name == "Bột cà phê");
        var missing = catalog.Single(i => i.Name == "Incomplete No Price Ing");
        Assert.False(missing.AverageUnitCost.HasValue && missing.AverageCostLotCount > 0);

        var categories = _factory.Services.GetRequiredService<ICategoryRepository>();
        var categoryId = (await categories.GetAllAsync()).First().Id;
        var productResult = await _factory.Services.GetRequiredService<SaveProductHandler>()
            .HandleAsync(new SaveProductRequest(null, "Incomplete Cost Drink", 30000m, categoryId, null, null));
        Assert.True(productResult.IsSuccess, productResult.Error?.Message);
        var recipeResult = await _factory.Services.GetRequiredService<SaveRecipeHandler>().HandleAsync(
            new SaveRecipeRequest(null, "Incomplete Cost Recipe", productResult.Value, "", null, new[]
            {
                new RecipeItemInput { IngredientId = known.Id, IngredientName = known.Name, Quantity = 20m, Unit = "g" },
                new RecipeItemInput { IngredientId = missing.Id, IngredientName = missing.Name, Quantity = 5m, Unit = "g" }
            }));
        Assert.True(recipeResult.IsSuccess, recipeResult.Error?.Message);
        var menu = await _factory.Services.GetRequiredService<GetMenuCatalogHandler>().HandleAsync();
        var product = menu.Value!.Products.Single(p => p.Id == productResult.Value);
        Assert.Null(product.CostPrice);

        var saveSale = _factory.Services.GetRequiredService<SaveSalesLogHandler>();
        var sale = await saveSale.HandleAsync(new SaveSalesLogRequest(null, "2032-07-01", "Incomplete Cost Drink", 2, 30000m, null, "auto"));
        Assert.True(sale.IsSuccess, sale.Error?.Message);
        var entry = (await _factory.Services.GetRequiredService<ISalesLogRepository>().GetDailySalesAsync("2032-07-01", "2032-07-01")).Single();
        Assert.Null(entry.UnitCost);
        Assert.Null(entry.RawCostTotal);
        Assert.Equal("missing", entry.CostStatus);
        Assert.Null(entry.LineCost);
        Assert.Null(entry.LineProfit);
    }

}

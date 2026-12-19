using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Abstractions.Persistence;
using POS.Core.Models;
using Xunit;

namespace POS.IntegrationTests;

public sealed class RepositorySplitTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public RepositorySplitTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Split_repositories_work_and_legacy_shapes_remain()
    {
        var finance = _factory.Services.GetRequiredService<IFinanceRepository>();
        var entry = await finance.AddFinanceAsync(new FinanceEntry
        {
            EntryDate = "2026-12-19", Description = "Test income", Income = 50000m, Expense = 0m
        });
        Assert.True(entry.Id > 0);
        var list = await finance.GetFinanceAsync("2026-12-19", "2026-12-19");
        Assert.Contains(list, e => e.Id == entry.Id && e.Income == 50000m);

        var salesLog = _factory.Services.GetRequiredService<ISalesLogRepository>();
        var sale = await salesLog.AddDailySaleAsync(new DailySaleEntry
        {
            SaleDate = "2030-01-01", ItemName = "Test sale", Quantity = 2, UnitPrice = 15000m, ReportMode = "auto"
        });
        Assert.True(sale.Id > 0);
        var sales = await salesLog.GetDailySalesAsync("2030-01-01", "2030-01-01");
        Assert.Single(sales);
        Assert.False(sales[0].HasPosOrders);

        var ingredients = _factory.Services.GetRequiredService<IIngredientRepository>();
        Assert.NotEmpty(await ingredients.GetIngredientCatalogAsync());

        var recipes = _factory.Services.GetRequiredService<IRecipeRepository>();
        Assert.NotEmpty(await recipes.GetRecipesAsync());

        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        foreach (var path in new[] { "/api/finance", "/api/sales-log", "/api/ingredients/catalog", "/api/recipes" })
        {
            var res = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            Assert.True(doc.RootElement.ValueKind is JsonValueKind.Object or JsonValueKind.Array);
        }
    }
}

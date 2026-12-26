using System.Net;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Abstractions.Persistence;
using POS.Application.Features.Inventory;
using Xunit;
namespace POS.IntegrationTests;
public sealed class IngredientCategoryTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public IngredientCategoryTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Ingredient_category_page_manages_dropdown_options_and_blocks_delete_when_used()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var page = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/inventory/categories"));
        Assert.Contains("Nhóm nguyên liệu", page);
        Assert.Contains("Bao bì", page);

        var saveCategory = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory/categories?handler=Save", new Dictionary<string, string>
        {
            ["Name"] = "Nhóm kiểm thử", ["__RequestVerificationToken"] = token
        }));
        Assert.True(saveCategory.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"save category {(int)saveCategory.StatusCode}");
        var repo = _factory.Services.GetRequiredService<IIngredientCategoryRepository>();
        var createdCategory = (await repo.GetAllAsync()).Single(c => c.Name == "Nhóm kiểm thử");

        var importsHtml = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/inventory?tab=imports"));
        Assert.Contains("<option value=\"Nhóm kiểm thử\">", importsHtml);
        var monitorHtml = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/inventory?tab=monitor"));
        Assert.Contains("href=\"/inventory/categories\"", monitorHtml);
        var catalogId = (await _factory.Services.GetRequiredService<IIngredientRepository>().GetIngredientCatalogAsync()).First().Id;
        var modalHtml = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync($"/inventory?handler=InfoModal&id={catalogId}"));
        Assert.Contains("<option value=\"Nhóm kiểm thử\">", modalHtml);

        var saveIngredient = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["ItemName"] = "Category Sync Ingredient", ["Unit"] = "g", ["Quantity"] = "5", ["UnitPrice"] = "1000", ["TotalPrice"] = "5000",
            ["PurchaseDate"] = "2026-12-20", ["Category"] = "Nhóm kiểm thử", ["__RequestVerificationToken"] = token
        }));
        Assert.True(saveIngredient.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"save ingredient {(int)saveIngredient.StatusCode}");
        var ingredients = _factory.Services.GetRequiredService<IIngredientRepository>();
        var catalog = (await ingredients.GetIngredientCatalogAsync()).Single(c => c.Name == "Category Sync Ingredient");
        Assert.Equal("Nhóm kiểm thử", catalog.Category);

        var rename = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory/categories?handler=Save", new Dictionary<string, string>
        {
            ["Id"] = createdCategory.Id.ToString(), ["Name"] = "Nhóm đổi tên", ["__RequestVerificationToken"] = token
        }));
        Assert.True(rename.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"rename category {(int)rename.StatusCode}");
        Assert.Equal("Nhóm đổi tên", (await ingredients.GetIngredientCatalogAsync()).Single(c => c.Id == catalog.Id).Category);
        var renamedCategory = (await repo.GetAllAsync()).Single(c => c.Id == createdCategory.Id);
        Assert.Equal("Nhóm đổi tên", renamedCategory.Name);
        Assert.Equal(1, renamedCategory.IngredientCount);

        var blocked = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, $"/inventory/categories?handler=Delete&id={createdCategory.Id}", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(blocked.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"blocked delete {(int)blocked.StatusCode}");
        Assert.Contains(await repo.GetAllAsync(), c => c.Id == createdCategory.Id);

        var deleteIngredient = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, $"/inventory?handler=DeleteCatalog&id={catalog.Id}", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(deleteIngredient.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"delete ingredient {(int)deleteIngredient.StatusCode}");
        var deleteCategory = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, $"/inventory/categories?handler=Delete&id={createdCategory.Id}", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(deleteCategory.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"delete category {(int)deleteCategory.StatusCode}");
        Assert.DoesNotContain(await repo.GetAllAsync(), c => c.Id == createdCategory.Id);
    }
}

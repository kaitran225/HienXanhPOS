using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Features.Recipes;
using Xunit;

namespace POS.IntegrationTests;

public sealed class RecipesPageTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public RecipesPageTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Recipes_page_requires_manager_and_crud_works()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/recipes")).StatusCode);

        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var save = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/recipes?handler=Save", new Dictionary<string, string>
        {
            ["Title"] = "Test Recipe",
            ["Steps"] = "Pha chế [[Bột cà phê]] 20g",
            ["Items[0].IngredientName"] = "Bột cà phê",
            ["Items[0].Quantity"] = "10",
            ["Items[0].Unit"] = "g",
            ["Items[0].AltQuantity"] = "0.5",
            ["Items[0].AltUnit"] = "gói",
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, save.StatusCode);

        var after = await client.GetAsync("/recipes");
        var afterHtml = System.Net.WebUtility.HtmlDecode(await after.Content.ReadAsStringAsync());
        Assert.Contains("Test Recipe", afterHtml);
        Assert.Contains("hoặc 0.5gói", afterHtml);
        Assert.Contains("recipe-ing-ref", afterHtml);
        Assert.Contains("tab=monitor&ingredient=", afterHtml);
        var entryHtml = await client.GetStringAsync("/recipes?tab=entry");
        Assert.Contains("name=\"Items[0].AltQuantity\"", entryHtml);
        Assert.Contains("name=\"Items[0].AltUnit\"", entryHtml);
        Assert.Contains("placeholder=\"SL phụ\"", entryHtml);
        Assert.Contains("data-rich-editor", entryHtml);
        Assert.Contains("data-rich-cmd=\"bold\"", entryHtml);
        Assert.Contains("data-step-ingredient", entryHtml);
        Assert.DoesNotContain("data-rich-cmd=\"link\"", entryHtml);
        var recipes = await _factory.Services.GetRequiredService<POS.Application.Abstractions.Persistence.IRecipeRepository>().GetRecipesAsync();
        var saved = recipes.Single(r => r.Title == "Test Recipe");
        var editHtml = await client.GetStringAsync($"/recipes?tab=entry&editId={saved.Id}");
        Assert.Contains($"name=\"EditId\" value=\"{saved.Id}\"", editHtml);

        var handler = _factory.Services.GetRequiredService<SaveRecipeHandler>();
        var invalid = await handler.HandleAsync(new SaveRecipeRequest(null, "Bad", null, "", null, new[] { new RecipeItemInput { IngredientName = "X", Quantity = 0, Unit = "g" } }));
        Assert.False(invalid.IsSuccess);
        Assert.Equal("validation", invalid.Error!.Code);

        var duplicate = await handler.HandleAsync(new SaveRecipeRequest(null, "Test Recipe", null, "", null, new[] { new RecipeItemInput { IngredientName = "Bột cà phê", Quantity = 10, Unit = "g" } }));
        Assert.False(duplicate.IsSuccess);
        Assert.Equal("conflict", duplicate.Error!.Code);
        var delete = await handler.HandleAsync(new SaveRecipeRequest(999999, "Missing", null, "", null, Array.Empty<RecipeItemInput>()));
        Assert.False(delete.IsSuccess);
        Assert.Equal("not_found", delete.Error!.Code);
    }
}

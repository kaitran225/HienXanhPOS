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
        var (cashier, pass, _) = await AuthTestHelper.CreateUserAsync(_factory, "recipe-cashier", "Cashier");
        using var cashierClient = await AuthTestHelper.LoginClientAsync(_factory, cashier, pass);
        Assert.Equal(HttpStatusCode.Redirect, (await cashierClient.GetAsync("/recipes")).StatusCode);

        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/recipes")).StatusCode);

        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var save = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/recipes?handler=Save", new Dictionary<string, string>
        {
            ["Title"] = "Test Recipe",
            ["Steps"] = "Pha chế",
            ["Items[0].IngredientName"] = "Bột cà phê",
            ["Items[0].Quantity"] = "10",
            ["Items[0].Unit"] = "g",
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, save.StatusCode);

        using var doc = await ParityTestHelpers.GetJsonAsync(client, "/api/recipes");
        var found = doc.RootElement.EnumerateArray().Any(r => r.GetProperty("title").GetString() == "Test Recipe");
        Assert.True(found);

        var handler = _factory.Services.GetRequiredService<SaveRecipeHandler>();
        var invalid = await handler.HandleAsync(new SaveRecipeRequest(null, "Bad", null, "", null, new[] { new RecipeItemInput { IngredientName = "X", Quantity = 0, Unit = "g" } }));
        Assert.False(invalid.IsSuccess);
        Assert.Equal("validation", invalid.Error!.Code);

        var delete = await handler.HandleAsync(new SaveRecipeRequest(999999, "Missing", null, "", null, Array.Empty<RecipeItemInput>()));
        Assert.False(delete.IsSuccess);
        Assert.Equal("not_found", delete.Error!.Code);
    }
}

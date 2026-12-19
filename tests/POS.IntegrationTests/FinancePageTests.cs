using System.Net;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Features.Finance;
using Xunit;

namespace POS.IntegrationTests;

public sealed class FinancePageTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public FinancePageTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Finance_page_requires_manager_and_crud_works()
    {
        var (cashier, pass, _) = await AuthTestHelper.CreateUserAsync(_factory, "fin-cashier", "Cashier");
        using var cashierClient = await AuthTestHelper.LoginClientAsync(_factory, cashier, pass);
        Assert.Equal(HttpStatusCode.Redirect, (await cashierClient.GetAsync("/finance")).StatusCode);

        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/finance")).StatusCode);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var save = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/finance?handler=Save", new Dictionary<string, string>
        {
            ["EntryDate"] = "2026-12-19", ["Description"] = "Test finance", ["Income"] = "30000", ["Expense"] = "5000",
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, save.StatusCode);

        var after = await client.GetAsync("/finance");
        Assert.Contains("Test finance", System.Net.WebUtility.HtmlDecode(await after.Content.ReadAsStringAsync()));

        var handler = _factory.Services.GetRequiredService<SaveFinanceHandler>();
        var invalid = await handler.HandleAsync(new SaveFinanceRequest(null, "2026-12-19", "Zero", 0m, 0m, null));
        Assert.False(invalid.IsSuccess);
        var missing = await _factory.Services.GetRequiredService<DeleteFinanceHandler>().HandleAsync(999999);
        Assert.False(missing.IsSuccess);
        Assert.Equal("not_found", missing.Error!.Code);
    }
}

using System.Net;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Abstractions;
using POS.Application.Features.Customers;
using POS.Application.Features.Shifts;
using POS.Application.Security;
using Xunit;

namespace POS.IntegrationTests;

public sealed class CustomersShiftPageTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public CustomersShiftPageTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Customers_search_by_name_or_phone_and_crud_works()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var save = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/customers?handler=Save", new Dictionary<string, string>
        {
            ["PhoneNumber"] = "0901234567", ["Name"] = "Nguyễn Văn A", ["Point"] = "5", ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, save.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/customers")).StatusCode);

        var search = await _factory.Services.GetRequiredService<SearchCustomersHandler>().HandleAsync("0901234");
        Assert.Single(search.Value!);
        var nameSearch = await _factory.Services.GetRequiredService<SearchCustomersHandler>().HandleAsync("Văn A");
        Assert.Single(nameSearch.Value!);
        var page = await client.GetAsync("/customers?q=0901234567");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("Nguyễn Văn A", System.Net.WebUtility.HtmlDecode(await page.Content.ReadAsStringAsync()));

        var missing = await _factory.Services.GetRequiredService<DeleteCustomerHandler>().HandleAsync("0999999999");
        Assert.False(missing.IsSuccess);
        Assert.Equal("not_found", missing.Error!.Code);
    }

    [Fact]
    public async Task Shift_start_end_and_ownership_rules()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/shift")).StatusCode);

        var repo = _factory.Services.GetRequiredService<POS.Core.Contracts.IShiftSessionRepository>();
        var start = _factory.Services.GetRequiredService<StartShiftHandler>();
        var end = _factory.Services.GetRequiredService<EndShiftHandler>();
        var shiftId = (await start.HandleAsync("admin", 100000m)).Value;
        Assert.True(shiftId > 0);
        var duplicate = await start.HandleAsync("admin", 50000m);
        Assert.False(duplicate.IsSuccess);
        Assert.Equal("conflict", duplicate.Error!.Code);

        var forbidden = await end.HandleAsync(shiftId, 50000m, "cashier-other", UserRole.Cashier);
        Assert.False(forbidden.IsSuccess);
        Assert.Equal("forbidden", forbidden.Error!.Code);

        var ok = await end.HandleAsync(shiftId, 80000m, "admin", UserRole.Admin);
        Assert.True(ok.IsSuccess);
        var closed = await end.HandleAsync(shiftId, 80000m, "admin", UserRole.Admin);
        Assert.False(closed.IsSuccess);
        Assert.Equal("already_closed", closed.Error!.Code);
    }
}

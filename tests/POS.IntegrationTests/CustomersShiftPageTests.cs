using System.Net;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Abstractions;
using POS.Application.Features.Customers;
using POS.Application.Features.Shifts;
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

        var saveHandler = _factory.Services.GetRequiredService<SaveCustomerHandler>();
        var edit = await saveHandler.HandleAsync(new SaveCustomerRequest(null, "Nguyễn Văn B", "0907654321", null, null, 12, "0901234567"));
        Assert.True(edit.IsSuccess, edit.Error?.Message);
        var repo = _factory.Services.GetRequiredService<POS.Core.Contracts.ICustomerRepository>();
        Assert.Null(await repo.GetByPhoneAsync("0901234567"));
        var updated = await repo.GetByPhoneAsync("0907654321");
        Assert.NotNull(updated);
        Assert.Equal("Nguyễn Văn B", updated!.Name);
        Assert.Equal(12, updated.Point);
        var second = await saveHandler.HandleAsync(new SaveCustomerRequest(null, "Khách khác", "0900000000", null, null, 0));
        Assert.True(second.IsSuccess, second.Error?.Message);
        var conflict = await saveHandler.HandleAsync(new SaveCustomerRequest(null, "Trùng", "0907654321", null, null, 0, "0900000000"));
        Assert.False(conflict.IsSuccess);
        Assert.Equal("conflict", conflict.Error!.Code);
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

        var forbidden = await end.HandleAsync(shiftId, 50000m, "cashier-other", "Cashier");
        Assert.False(forbidden.IsSuccess);
        Assert.Equal("forbidden", forbidden.Error!.Code);

        var ok = await end.HandleAsync(shiftId, 80000m, "admin", "Admin");
        Assert.True(ok.IsSuccess);
        var closed = await end.HandleAsync(shiftId, 80000m, "admin", "Admin");
        Assert.False(closed.IsSuccess);
        Assert.Equal("already_closed", closed.Error!.Code);
    }
}

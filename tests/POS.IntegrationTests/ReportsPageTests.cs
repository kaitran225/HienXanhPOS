using System.Net;
using System.Text.Json;
using Xunit;

namespace POS.IntegrationTests;

public sealed class ReportsPageTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public ReportsPageTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Reports_page_requires_manager_and_renders_range()
    {
        var (cashier, pass, _) = await AuthTestHelper.CreateUserAsync(_factory, "rep-cashier", "Cashier");
        using var cashierClient = await AuthTestHelper.LoginClientAsync(_factory, cashier, pass);
        Assert.Equal(HttpStatusCode.Redirect, (await cashierClient.GetAsync("/reports")).StatusCode);

        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/reports")).StatusCode);
        var week = await client.GetAsync("/reports?range=week");
        Assert.Equal(HttpStatusCode.OK, week.StatusCode);
        var html = System.Net.WebUtility.HtmlDecode(await week.Content.ReadAsStringAsync());
        Assert.Contains("Doanh thu", html);
        Assert.Contains("Thu chi trong khoảng", html);

        using var doc = await ParityTestHelpers.GetJsonAsync(client, "/api/analytics/summary?from=2026-12-12&to=2026-12-18");
        foreach (var key in new[] { "from", "to", "summary", "topSelling", "hourly", "finance" })
            Assert.True(doc.RootElement.TryGetProperty(key, out _), key);
        Assert.Equal(24, doc.RootElement.GetProperty("hourly").GetArrayLength());
    }
}

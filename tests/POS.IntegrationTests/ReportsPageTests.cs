using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using POS.Core.Contracts;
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

        var report = await _factory.Services.GetRequiredService<ISalesReportService>().GetReportAsync(new DateTime(2026, 12, 12), new DateTime(2026, 12, 18));
        Assert.Equal("2026-12-12", report.From);
        Assert.Equal("2026-12-18", report.To);
        Assert.NotNull(report.Summary);
        Assert.NotNull(report.TopSelling);
        Assert.NotNull(report.Hourly);
        Assert.NotNull(report.Finance);
        Assert.Equal(24, report.Hourly.Count);
    }
}

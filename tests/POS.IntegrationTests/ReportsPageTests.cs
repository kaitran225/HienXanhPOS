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
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/reports")).StatusCode);
        var week = await client.GetAsync("/reports?range=week");
        Assert.Equal(HttpStatusCode.OK, week.StatusCode);
        var html = System.Net.WebUtility.HtmlDecode(await week.Content.ReadAsStringAsync());
        Assert.Contains("Doanh thu", html);
        Assert.Contains("Thu chi trong khoảng", html);
        Assert.Contains("Hiệu quả kinh doanh", html);
        Assert.Contains("Doanh thu theo ngày", html);
        Assert.Contains("Phương thức thanh toán", html);
        Assert.Contains("Hình thức phục vụ", html);
        Assert.Contains("Doanh thu theo nhóm món", html);

        var report = await _factory.Services.GetRequiredService<ISalesReportService>().GetReportAsync(new DateTime(2026, 12, 12), new DateTime(2026, 12, 18));
        Assert.Equal("2026-12-12", report.From);
        Assert.Equal("2026-12-18", report.To);
        Assert.NotNull(report.Summary);
        Assert.NotNull(report.TopSelling);
        Assert.NotNull(report.Hourly);
        Assert.NotNull(report.Finance);
        Assert.Equal(24, report.Hourly.Count);
        Assert.NotNull(report.Items);
        Assert.NotNull(report.PaymentMethods);
        Assert.NotNull(report.ServiceTypes);
        Assert.NotNull(report.Categories);
        Assert.NotNull(report.Daily);
        Assert.Equal(7, report.Daily.Count);
        var december = await _factory.Services.GetRequiredService<ISalesReportService>().GetReportAsync(new DateTime(2026, 12, 1), new DateTime(2026, 12, 21));
        Assert.Equal(5000000m, december.Finance.Capital);
        Assert.Equal(december.Finance.Income + december.Finance.Capital - december.Finance.Expense, december.Finance.Balance);
        var vatExport = await client.GetAsync("/reports?handler=VatExport&from=2026-12-12&to=2026-12-18");
        Assert.Equal(HttpStatusCode.OK, vatExport.StatusCode);
        var vatText = await vatExport.Content.ReadAsStringAsync();
        Assert.Contains("Thuế GTGT", vatText);
        Assert.Contains("VAT thuần", vatText);
    }
}

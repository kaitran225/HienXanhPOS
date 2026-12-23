using System.Data.Common;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Features.Customers;
using POS.Core.Contracts;
using Xunit;
namespace POS.IntegrationTests;
public sealed class PaginationTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public PaginationTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task List_pagers_change_pages_without_using_reserved_page_query()
    {
        using var client = AuthTestHelper.CreateNoRedirect(_factory);
        var breakdown = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/costs/breakdown"));
        Assert.Contains("costPage=2", breakdown);
        Assert.DoesNotContain("?page=2", breakdown);
        var breakdownPage2 = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/costs/breakdown?costPage=2"));
        Assert.Contains("Trang 2/", breakdownPage2);
        Assert.Contains("aria-current=\"page\">2<", breakdownPage2);

        var salesLog = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/saleslog?tab=list"));
        Assert.Contains("salesPage=2", salesLog);
        Assert.DoesNotContain("?page=2", salesLog);
        var salesLogDay1 = Regex.Match(salesLog, "<div class=\"sales-day-head\"><strong>(\\d{4}-\\d{2}-\\d{2})</strong>").Groups[1].Value;
        var salesLogPage2 = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/saleslog?tab=list&salesPage=2"));
        Assert.Contains("Trang 2/", salesLogPage2);
        Assert.Contains("aria-current=\"page\">2<", salesLogPage2);
        var salesLogDay2 = Regex.Match(salesLogPage2, "<div class=\"sales-day-head\"><strong>(\\d{4}-\\d{2}-\\d{2})</strong>").Groups[1].Value;
        Assert.NotEqual(salesLogDay1, salesLogDay2);
        Assert.NotEqual(string.Empty, salesLogDay1);

        var connFactory = _factory.Services.GetRequiredService<IDbConnectionFactory>();
        await using (var conn = connFactory.CreateConnection())
        {
            await conn.OpenAsync();
            for (var i = 0; i < 12; i++)
            {
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = "INSERT INTO orders (total_price, created_at, kitchen_status, subtotal, payment_method) VALUES (@Total, @Created, 'done', @Total, 'Cash')";
                Add(cmd, "@Total", 10000m + i);
                Add(cmd, "@Created", $"2026-12-23 01:{i:00}:00");
                await cmd.ExecuteNonQueryAsync();
            }
        }
        var ordersPage1 = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/orders"));
        Assert.Contains("orderPage=2", ordersPage1);
        Assert.Contains("12 mục • Trang 1/2", ordersPage1);
        var ordersPage2 = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/orders?orderPage=2"));
        Assert.Contains("Trang 2/2", ordersPage2);
        Assert.Contains("aria-current=\"page\">2<", ordersPage2);
        Assert.Equal(10, Regex.Matches(ordersPage1, "<div class=\"data-row\">").Count);
        Assert.Equal(2, Regex.Matches(ordersPage2, "<div class=\"data-row\">").Count);

        var saveCustomer = _factory.Services.GetRequiredService<SaveCustomerHandler>();
        for (var i = 0; i < 13; i++)
        {
            var saved = await saveCustomer.HandleAsync(new SaveCustomerRequest(null, $"Khách phân trang {i}", $"0900000{i:0000}", null, null, 0));
            Assert.True(saved.IsSuccess, saved.Error?.Message);
        }
        var customersPage1 = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/customers?tab=list"));
        Assert.Contains("customerPage=2", customersPage1);
        Assert.Contains("Trang 1/2", customersPage1);
        var customersPage2 = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/customers?tab=list&customerPage=2"));
        Assert.Contains("Trang 2/2", customersPage2);
        Assert.Contains("aria-current=\"page\">2<", customersPage2);
        Assert.Contains("Khách phân trang 0", customersPage2);
    }

    private static void Add(DbCommand cmd, string name, object value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value;
        cmd.Parameters.Add(p);
    }
}

using System.Net;
using Xunit;

namespace POS.IntegrationTests;

public sealed class SalesLogEntryTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public SalesLogEntryTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Sales_log_entry_links_item_name_to_current_menu_items()
    {
        using var client = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/saleslog?tab=entry")).StatusCode);
        var entry = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/saleslog?tab=entry"));
        Assert.Contains("<select id=\"s-item\"", entry);
        Assert.Contains("data-price=", entry);
        Assert.Contains("Cà phê kem muối", entry);
        Assert.Contains("Cà phê đen đá", entry);
        Assert.Contains("/js/pages/saleslog/entry.js", entry);
        var list = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/saleslog"));
        Assert.DoesNotContain(">Cà phê muối<", list);
        Assert.Contains("Cà phê kem muối", list);
    }
}

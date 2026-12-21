using System.Net;
using Xunit;

namespace POS.IntegrationTests;

public sealed class RazorShellTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public RazorShellTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Error_page_is_anonymous_and_uses_layout()
    {
        using var client = _factory.CreateClient();
        var res = await client.GetAsync("/Error");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var html = await res.Content.ReadAsStringAsync();
        Assert.DoesNotContain("class=\"app-bar\"", html);
        Assert.DoesNotContain("id=\"side-nav\"", html);
        Assert.Contains("id=\"main\"", html);
        Assert.Contains("id=\"toast-root\"", html);
    }

    [Fact]
    public async Task Split_css_files_are_served()
    {
        using var client = _factory.CreateClient();
        foreach (var path in new[]
        {
            "/css/tokens.css", "/css/base.css", "/css/layout.css", "/css/components.css", "/css/pages/home.css",
            "/css/pages/pos.css", "/css/pages/menu.css", "/css/pages/inventory.css",
            "/css/pages/recipes.css", "/css/pages/reports.css", "/css/pages/saleslog.css",
            "/css/pages/finance.css", "/css/pages/orders.css", "/css/pages/admin.css",
            "/css/pages/music.css", "/css/pages/settings.css", "/css/pages/barista.css", "/css/pages/customers.css", "/css/print.css"
        })
        {
            var res = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        }
    }

    [Fact]
    public async Task Legacy_spa_remains_served_and_service_worker_is_static_only()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var root = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, root.StatusCode);
        var home = await root.Content.ReadAsStringAsync();
        Assert.Contains("bento-grid", home);
        Assert.Contains("Bảng điều khiển", System.Net.WebUtility.HtmlDecode(home));

        var sw = await client.GetStringAsync("/sw.js");
        Assert.Matches("hienxanh-pos-v[0-9]+", sw);
        Assert.DoesNotContain("cache.put('/index.html'", sw);
        Assert.Contains("caches.delete(key)", sw);
        Assert.Contains("url.pathname.startsWith('/api/')", sw);
        Assert.Contains("request.mode === 'navigate'", sw);
    }
}

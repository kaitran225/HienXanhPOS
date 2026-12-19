using System.Net;
using System.Text.RegularExpressions;
using Xunit;

namespace POS.IntegrationTests;

public sealed class SecurityHeaderTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public SecurityHeaderTests(TestWebAppFactory factory) => _factory = factory;

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/api/health")]
    [InlineData("/")]
    public async Task Security_headers_present(string path)
    {
        using var client = _factory.CreateClient();
        var res = await client.GetAsync(path);
        Assert.True(res.IsSuccessStatusCode, $"{path} -> {(int)res.StatusCode}");
        Assert.True(res.Headers.TryGetValues("X-Content-Type-Options", out var nosniff));
        Assert.Contains("nosniff", nosniff);
        Assert.True(res.Headers.TryGetValues("X-Frame-Options", out var frame));
        Assert.Contains("DENY", frame);
        Assert.True(res.Headers.TryGetValues("Referrer-Policy", out var referrer));
        Assert.Contains("strict-origin-when-cross-origin", referrer);
        Assert.True(res.Headers.TryGetValues("Permissions-Policy", out _));
        Assert.True(res.Headers.TryGetValues("Content-Security-Policy", out var csp));
        Assert.Contains("script-src 'self'", csp.Single());
        Assert.Contains("frame-ancestors 'none'", csp.Single());
        Assert.False(res.Headers.Contains("Server"));
    }

    [Fact]
    public async Task Headers_also_applied_to_404_and_redirect_responses()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var missing = await client.GetAsync("/missing.png");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.True(missing.Headers.Contains("Content-Security-Policy"));

        using var noRedirect = AuthTestHelper.CreateNoRedirect(_factory);
        var redirect = await noRedirect.GetAsync("/Account/Logout");
        Assert.Equal(HttpStatusCode.Redirect, redirect.StatusCode);
        Assert.True(redirect.Headers.Contains("X-Content-Type-Options"));
    }

    [Fact]
    public async Task Legacy_spa_index_has_no_inline_script_and_theme_init_loads()
    {
        using var client = _factory.CreateClient();
        var login = await client.GetStringAsync("/Account/Login");
        var inlineScripts = Regex.Matches(login, "<script(?![^>]*\\bsrc=)[^>]*>", RegexOptions.IgnoreCase);
        Assert.Empty(inlineScripts);

        var theme = await client.GetAsync("/js/theme-init.js");
        Assert.Equal(HttpStatusCode.OK, theme.StatusCode);

        using var authed = await AuthTestHelper.LoginClientAsync(_factory);
        var pos = await authed.GetStringAsync("/pos");
        Assert.DoesNotContain("<script>", pos);
        Assert.Equal(HttpStatusCode.NotFound, (await authed.GetAsync("/app.js")).StatusCode);
    }
}

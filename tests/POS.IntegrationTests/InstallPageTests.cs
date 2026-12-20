using System.Net;
using Xunit;

namespace POS.IntegrationTests;

public sealed class InstallPageTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public InstallPageTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Install_page_exposes_custom_download_flow_and_shell_worker()
    {
        using var client = _factory.CreateClient();
        var res = await client.GetAsync("/install");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var html = await res.Content.ReadAsStringAsync();
        Assert.Contains("Tải ứng dụng", html);
        Assert.Contains("install-app-btn", html);
        Assert.Contains("/js/pages/install/install.js", html);
        Assert.Contains("rel=\"manifest\"", html);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/sw.js")).StatusCode);
        var settings = await client.GetStringAsync("/settings");
        Assert.Contains("href=\"/install\"", settings);
        var shell = await client.GetStringAsync("/js/shell.js");
        Assert.Contains("serviceWorker.register('/sw.js'", shell);
        Assert.Contains("hxInstallApp", shell);
    }
}

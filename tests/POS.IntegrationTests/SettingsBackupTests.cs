using System.Net;
using System.Text;
using Xunit;

namespace POS.IntegrationTests;

public sealed class SettingsBackupTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public SettingsBackupTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Backup_exports_catalog_tables_and_rejects_invalid_restore()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var export = await client.GetAsync("/api/settings/backup");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        var json = await export.Content.ReadAsStringAsync();
        Assert.Contains("hienxanh-pos", json);
        Assert.Contains("\"categories\"", json);
        Assert.Contains("\"menu_items\"", json);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var invalid = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/settings/restore", "{\"tables\":{}}", token));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var wrongApp = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/settings/restore", "{\"app\":\"other\",\"tables\":{\"categories\":[],\"menu_items\":[]}}", token));
        Assert.Equal(HttpStatusCode.BadRequest, wrongApp.StatusCode);
    }
}

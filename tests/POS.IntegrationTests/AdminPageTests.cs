using System.Net;
using System.Text.Json;
using Xunit;

namespace POS.IntegrationTests;

public sealed class AdminPageTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public AdminPageTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Admin_and_settings_are_admin_only()
    {
        var (manager, pass, _) = await AuthTestHelper.CreateUserAsync(_factory, "admin-manager", "Manager");
        using var managerClient = await AuthTestHelper.LoginClientAsync(_factory, manager, pass);
        Assert.Equal(HttpStatusCode.Redirect, (await managerClient.GetAsync("/admin")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await managerClient.GetAsync("/settings")).StatusCode);

        using var admin = await AuthTestHelper.LoginClientAsync(_factory);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/admin")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/settings")).StatusCode);
        var schema = await admin.GetStringAsync("/api/admin/schema");
        Assert.DoesNotContain("\"users\"", schema, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("menu_items", schema);
    }

    [Fact]
    public async Task Admin_query_is_readonly_blocks_sensitive_and_caps_results()
    {
        using var admin = await AuthTestHelper.LoginClientAsync(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(admin);

        async Task<HttpResponseMessage> Query(string sql) =>
            await admin.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/admin/query", JsonSerializer.Serialize(new { sql }), token));

        var ok = await Query("SELECT name, sell_price FROM menu_items LIMIT 3");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        using (var doc = JsonDocument.Parse(await ok.Content.ReadAsStringAsync()))
            Assert.True(doc.RootElement.GetProperty("rowCount").GetInt32() <= 3);

        foreach (var bad in new[]
        {
            "SELECT password_hash FROM users",
            "SELECT * FROM users",
            "SELECT * FROM sqlite_master",
            "SELECT * FROM pragma_table_info('users')",
            "DELETE FROM menu_items",
            "SELECT 1; DELETE FROM menu_items",
            "WITH RECURSIVE x(n) AS (SELECT 1 UNION ALL SELECT n+1 FROM x WHERE n<10) SELECT n FROM x"
        })
        {
            var res = await Query(bad);
            Assert.True(res.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Forbidden, $"{bad} -> {(int)res.StatusCode}");
        }

        var oversized = await Query("SELECT printf('%.*c', 100000, 'x') AS big");
        Assert.Equal(HttpStatusCode.OK, oversized.StatusCode);
        using (var doc = JsonDocument.Parse(await oversized.Content.ReadAsStringAsync()))
            Assert.True(doc.RootElement.GetProperty("truncated").GetBoolean());

        var noToken = await admin.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/admin/query", "{\"sql\":\"SELECT 1\"}"));
        Assert.Equal(HttpStatusCode.BadRequest, noToken.StatusCode);
    }
}

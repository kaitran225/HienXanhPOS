using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using POS.Application.Abstractions;
using POS.Application.Security;
using POS.Core.Models;
using Xunit;

namespace POS.IntegrationTests;

public sealed class AuthenticationTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public AuthenticationTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Unauthenticated_api_returns_401_json_and_page_redirects()
    {
        using var client = AuthTestHelper.CreateNoRedirect(_factory);
        var api = await client.GetAsync("/api/bootstrap");
        Assert.Equal(HttpStatusCode.Unauthorized, api.StatusCode);
        Assert.Equal("application/json", api.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await api.Content.ReadAsStringAsync());
        Assert.Equal("unauthorized", json.RootElement.GetProperty("code").GetString());

        var page = await client.GetAsync("/Account/Logout");
        Assert.Equal(HttpStatusCode.Redirect, page.StatusCode);
        Assert.Contains("/Account/Login", page.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Login_page_and_css_are_anonymous()
    {
        using var client = AuthTestHelper.CreateNoRedirect(_factory);
        var login = await client.GetAsync("/Account/Login");
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/css/tokens.css")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/css/base.css")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/css/components.css")).StatusCode);
    }

    [Fact]
    public async Task Login_success_allows_legacy_api_and_wrong_password_is_generic()
    {
        using var bad = AuthTestHelper.CreateNoRedirect(_factory);
        var badRes = await AuthTestHelper.LoginAsync(bad, AuthTestHelper.AdminUser, "wrong-password");
        Assert.Equal(HttpStatusCode.OK, badRes.StatusCode);
        var body = System.Net.WebUtility.HtmlDecode(await badRes.Content.ReadAsStringAsync());
        Assert.Contains("Tên đăng nhập hoặc mật khẩu không đúng.", body);

        var unknown = AuthTestHelper.CreateNoRedirect(_factory);
        var unknownRes = await AuthTestHelper.LoginAsync(unknown, "no-such-user", "wrong-password");
        Assert.Equal(HttpStatusCode.OK, unknownRes.StatusCode);
        Assert.Contains("Tên đăng nhập hoặc mật khẩu không đúng.", System.Net.WebUtility.HtmlDecode(await unknownRes.Content.ReadAsStringAsync()));

        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var api = await client.GetAsync("/api/bootstrap");
        Assert.Equal(HttpStatusCode.OK, api.StatusCode);
        using var json = JsonDocument.Parse(await api.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("items").GetArrayLength() > 0);
    }

    [Fact]
    public async Task Logout_requires_antiforgery_and_clears_session()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var noToken = await client.PostAsync("/Account/Logout", new StringContent(""));
        Assert.Equal(HttpStatusCode.BadRequest, noToken.StatusCode);

        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var logout = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/Account/Logout", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        var after = await client.GetAsync("/api/bootstrap");
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task Session_cookie_is_absolute_8h_non_sliding_httponly_lax()
    {
        var options = _factory.Services.GetRequiredService<IOptionsMonitor<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions>>()
            .Get(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme);
        Assert.Equal(TimeSpan.FromHours(8), options.ExpireTimeSpan);
        Assert.False(options.SlidingExpiration);
        Assert.True(options.Cookie.HttpOnly);
        Assert.Equal(Microsoft.AspNetCore.Http.SameSiteMode.Lax, options.Cookie.SameSite);
    }

    private async Task<(string Username, string Password, int Id)> CreateUserAsync(string prefix)
    {
        var username = prefix + "-" + Guid.NewGuid().ToString("N")[..8];
        const string password = "User-Password-123!";
        var repo = _factory.Services.GetRequiredService<IUserRepository>();
        var hasher = _factory.Services.GetRequiredService<IPasswordHasher>();
        var now = DateTime.UtcNow;
        var user = new AppUser
        {
            Username = username,
            DisplayName = username,
            Role = UserRole.Cashier,
            PasswordHash = hasher.Hash(password),
            SecurityStamp = Guid.NewGuid().ToString("N"),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        await repo.AddAsync(user);
        return (username, password, user.Id);
    }

    [Fact]
    public async Task Disabled_user_existing_cookie_is_rejected()
    {
        var (username, password, _) = await CreateUserAsync("disabled");
        using var client = await AuthTestHelper.LoginClientAsync(_factory, username, password);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/bootstrap")).StatusCode);

        var connFactory = _factory.Services.GetRequiredService<POS.Core.Contracts.IDbConnectionFactory>();
        await using var conn = connFactory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE users SET is_active = 0 WHERE username = @U";
        var p = cmd.CreateParameter();
        p.ParameterName = "@U";
        p.Value = username;
        cmd.Parameters.Add(p);
        await cmd.ExecuteNonQueryAsync();

        var after = await client.GetAsync("/api/bootstrap");
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task Password_change_rejects_existing_cookie()
    {
        var (username, password, userId) = await CreateUserAsync("pwchange");
        using var client = await AuthTestHelper.LoginClientAsync(_factory, username, password);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/bootstrap")).StatusCode);
        var handler = _factory.Services.GetRequiredService<ChangePasswordHandler>();
        var result = await handler.HandleAsync(new ChangePasswordRequest(userId, password, "New-Password-456!"));
        Assert.True(result.IsSuccess);
        var after = await client.GetAsync("/api/bootstrap");
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task Legacy_mutations_without_antiforgery_are_rejected_and_with_token_work()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var cases = new (HttpMethod Method, string Path, string Body)[]
        {
            (HttpMethod.Post, "/api/categories", "{\"name\":\"NoToken\"}"),
            (HttpMethod.Post, "/api/menu-items", "{}"),
            (HttpMethod.Post, "/api/orders/checkout", "{}"),
            (HttpMethod.Post, "/api/orders/1/refund", "{}"),
            (HttpMethod.Patch, "/api/orders/1/kitchen-status", "{}"),
            (HttpMethod.Post, "/api/customers", "{}"),
            (HttpMethod.Post, "/api/ingredients", "{}"),
            (HttpMethod.Put, "/api/ingredients/1/conversions", "{\"conversions\":[]}"),
            (HttpMethod.Post, "/api/sales-log", "{}"),
            (HttpMethod.Post, "/api/finance", "{}"),
            (HttpMethod.Post, "/api/recipes", "{}"),
            (HttpMethod.Post, "/api/shifts/start", "{}"),
            (HttpMethod.Post, "/api/music/youtube", "{}"),
            (HttpMethod.Post, "/api/admin/query", "{\"sql\":\"SELECT 1\"}")
        };
        foreach (var (method, path, body) in cases)
        {
            var res = await client.SendAsync(AuthTestHelper.Json(method, path, body));
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
            var text = await res.Content.ReadAsStringAsync();
            Assert.Contains("antiforgery", text);
        }

        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var okRes = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/categories", "{\"name\":\"Antiforgery OK\"}", token));
        Assert.True(okRes.IsSuccessStatusCode, $"Expected success, got {(int)okRes.StatusCode} {await okRes.Content.ReadAsStringAsync()}");

        using var other = await AuthTestHelper.LoginClientAsync(_factory);
        var cross = await other.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/categories", "{\"name\":\"Cross\"}", token));
        Assert.Equal(HttpStatusCode.BadRequest, cross.StatusCode);
        Assert.Contains("antiforgery", await cross.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Authorization_coverage_every_razor_page_has_policy_or_allow_anonymous()
    {
        var provider = _factory.Services.GetRequiredService<IActionDescriptorCollectionProvider>();
        var pages = provider.ActionDescriptors.Items.OfType<PageActionDescriptor>().ToList();
        Assert.NotEmpty(pages);
        foreach (var page in pages)
        {
            var metadata = page.EndpointMetadata ?? new List<object>();
            var hasAuthorize = metadata.Any(m => m is AuthorizeFilter || m is IAuthorizeData);
            var hasAnonymous = metadata.Any(m => m is AllowAnonymousAttribute || m is IAllowAnonymous);
            Assert.True(hasAuthorize || hasAnonymous, $"Page {page.ViewEnginePath} lacks authorization metadata");
            if (page.ViewEnginePath.StartsWith("/Account/Login", StringComparison.OrdinalIgnoreCase) ||
                page.ViewEnginePath.StartsWith("/Account/AccessDenied", StringComparison.OrdinalIgnoreCase))
                Assert.True(hasAnonymous, $"Page {page.ViewEnginePath} must be anonymous");
        }
    }
}

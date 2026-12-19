using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using POS.Web.Hosting;
using POS.Web.Infrastructure.Middleware;
using Xunit;

namespace POS.IntegrationTests;

public sealed class HostSmokeTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public HostSmokeTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Health_endpoints_return_ok_json()
    {
        var client = _factory.CreateClient();
        var live = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        using var liveJson = JsonDocument.Parse(await live.Content.ReadAsStringAsync());
        Assert.Equal("ok", liveJson.RootElement.GetProperty("status").GetString());

        var ready = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        using var readyJson = JsonDocument.Parse(await ready.Content.ReadAsStringAsync());
        Assert.Equal("ok", readyJson.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Legacy_health_and_unknown_api_keep_shapes()
    {
        using var anon = _factory.CreateClient();
        var health = await anon.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);

        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var missing = await client.GetAsync("/api/nope");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using var json = JsonDocument.Parse(await missing.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.TryGetProperty("error", out _));
    }

    [Fact]
    public async Task Validation_exception_maps_to_400_json_with_correlation_id()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        using var request = AuthTestHelper.Json(HttpMethod.Post, "/api/orders/checkout", "{\"lines\":[]}", token);
        request.Headers.Add("X-Correlation-ID", "corr-test-1");
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("corr-test-1", response.Headers.GetValues("X-Correlation-ID").Single());
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("validation", json.RootElement.GetProperty("code").GetString());
        Assert.Equal("corr-test-1", json.RootElement.GetProperty("correlationId").GetString());
    }

    [Fact]
    public async Task Generic_invalid_operation_is_500_not_400()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/test";
        context.Response.Body = new MemoryStream();
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new InvalidOperationException("boom"),
            NullLogger<ExceptionHandlingMiddleware>.Instance);
        await middleware.InvokeAsync(context);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        using var json = JsonDocument.Parse(body);
        Assert.Equal("server", json.RootElement.GetProperty("code").GetString());
        Assert.DoesNotContain("boom", body);
    }

    [Fact]
    public void Invalid_timezone_fails_configuration_validation()
    {
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Business:TimeZone"] = "Invalid/Zone",
                ["Auth:CookieSecurityMode"] = "SameAsRequest"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPosOptions(config);
        using var provider = services.BuildServiceProvider();
        Assert.ThrowsAny<Exception>(() => OptionsRegistration.ValidatePosConfiguration(provider));
    }
}

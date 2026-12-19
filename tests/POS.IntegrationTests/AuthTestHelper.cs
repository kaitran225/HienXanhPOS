using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace POS.IntegrationTests;

public static class AuthTestHelper
{
    public const string AdminUser = "admin";
    public const string AdminPassword = "Test-Password-123!";

    public static HttpClient CreateNoRedirect(TestWebAppFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    public static async Task<string> GetAntiforgeryTokenAsync(HttpClient client)
    {
        var res = await client.GetAsync("/api/antiforgery/token");
        res.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("token").GetString() ?? throw new InvalidOperationException("No token");
    }

    public static Task<HttpClient> LoginClientAsync(TestWebAppFactory factory, string username = AdminUser, string password = AdminPassword) =>
        Task.FromResult(CreateNoRedirect(factory));

    public static HttpRequestMessage Json(HttpMethod method, string path, string json, string? antiforgeryToken = null)
    {
        var request = new HttpRequestMessage(method, path)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        if (!string.IsNullOrEmpty(antiforgeryToken))
            request.Headers.TryAddWithoutValidation("RequestVerificationToken", antiforgeryToken);
        return request;
    }

    public static HttpRequestMessage Form(HttpMethod method, string path, IDictionary<string, string> fields, string? antiforgeryToken = null)
    {
        var content = new FormUrlEncodedContent(fields);
        var request = new HttpRequestMessage(method, path) { Content = content };
        if (!string.IsNullOrEmpty(antiforgeryToken))
            request.Headers.TryAddWithoutValidation("RequestVerificationToken", antiforgeryToken);
        return request;
    }
}

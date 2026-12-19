using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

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

    public static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string username = AdminUser, string password = AdminPassword)
    {
        var token = await GetAntiforgeryTokenAsync(client);
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["username"] = username,
            ["password"] = password,
            ["returnUrl"] = "/",
            ["__RequestVerificationToken"] = token
        });
        return await client.PostAsync("/Account/Login", form);
    }

    public static async Task<HttpClient> LoginClientAsync(TestWebAppFactory factory, string username = AdminUser, string password = AdminPassword)
    {
        var client = CreateNoRedirect(factory);
        var res = await LoginAsync(client, username, password);
        if (res.StatusCode is not (HttpStatusCode.Redirect or HttpStatusCode.SeeOther) && !res.IsSuccessStatusCode)
            throw new InvalidOperationException($"Login failed: {(int)res.StatusCode} {await res.Content.ReadAsStringAsync()}");
        return client;
    }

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

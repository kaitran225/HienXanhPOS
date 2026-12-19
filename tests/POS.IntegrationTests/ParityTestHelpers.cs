using System.Net;
using System.Text.Json;

namespace POS.IntegrationTests;

public static class ParityTestHelpers
{
    public static async Task AssertLegacySpaPageServedAsync(HttpClient client)
    {
        var res = await client.GetAsync("/");
        if (res.StatusCode != HttpStatusCode.OK)
            throw new InvalidOperationException($"Legacy SPA root returned {(int)res.StatusCode}");
        var html = await res.Content.ReadAsStringAsync();
        if (!html.Contains("app.js", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Legacy SPA root did not reference app.js");
    }

    public static async Task<JsonDocument> GetJsonAsync(HttpClient client, string path)
    {
        var res = await client.GetAsync(path);
        var body = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode)
            throw new InvalidOperationException($"{path} returned {(int)res.StatusCode}: {body}");
        return JsonDocument.Parse(body);
    }
}

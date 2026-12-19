using System.Net;
using System.Text.Json;
using POS.Application.Common;
using POS.Application.Features.Music;
using Xunit;

namespace POS.IntegrationTests;

public sealed class MusicPageTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public MusicPageTests(TestWebAppFactory factory) => _factory = factory;

    private sealed class FakeConverter : IMusicConverter
    {
        public Task<Result<ConvertedMusic>> ConvertAsync(string canonicalYoutubeUrl, string outputFileName, CancellationToken ct = default, IProgress<int>? progress = null) =>
            Task.FromResult(Result<ConvertedMusic>.Success(new ConvertedMusic(new byte[] { 1, 2, 3 }, outputFileName, 3)));
    }

    [Fact]
    public void Music_file_name_sanitizes_titles()
    {
        Assert.Equal("Bài hát mới", MusicFileName.Sanitize("  Bài  hát/mới...  "));
        Assert.Equal(string.Empty, MusicFileName.Sanitize(" /// "));
        Assert.Equal("_CON", MusicFileName.Sanitize("CON"));
    }

    [Fact]
    public async Task Music_page_and_controller_validate_urls_and_auth()
    {
        using var anon = AuthTestHelper.CreateNoRedirect(_factory);
        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/music")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/api/music/tracks")).StatusCode);

        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var page = await client.GetAsync("/music");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = System.Net.WebUtility.HtmlDecode(await page.Content.ReadAsStringAsync());
        Assert.Contains("Trình phát", html);
        Assert.Contains("music-now", html);
        Assert.Contains("music-list-wrap", html);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var noToken = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/music/youtube", "{\"url\":\"https://youtu.be/dQw4w9WgXcQ\"}"));
        Assert.Equal(HttpStatusCode.BadRequest, noToken.StatusCode);
        var invalid = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/music/youtube", "{\"url\":\"https://example.com/x\"}", token));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        var handler = new ConvertYoutubeHandler(new FakeConverter());
        var ok = await handler.HandleAsync(" https://youtu.be/dQw4w9WgXcQ ");
        Assert.True(ok.IsSuccess);
        Assert.Equal("dQw4w9WgXcQ.mp3", ok.Value!.FileName);
        foreach (var bad in new[]
        {
            "http://youtu.be/dQw4w9WgXcQ", "https://example.com/watch?v=dQw4w9WgXcQ",
            "https://www.youtube.com/watch?v=short", "https://www.youtube.com/watch?v=dQw4w9WgXcQ&list=PL123",
            "https://user:pass@youtu.be/dQw4w9WgXcQ", "https://www.youtube.com/playlist?list=PL123"
        })
        {
            var res = await handler.HandleAsync(bad);
            Assert.False(res.IsSuccess, bad);
            Assert.Equal("invalid_url", res.Error!.Code);
        }
    }
}

using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Common;
using POS.Application.Features.Music;
using Xunit;

namespace POS.IntegrationTests;

public sealed class MusicPageTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public MusicPageTests(TestWebAppFactory factory) => _factory = factory;

    private sealed class EmptyMusicFactory : WebApplicationFactory<Program>
    {
        private readonly string _tempDir = Path.Combine(Path.GetTempPath(), "pos-music-tests-" + Guid.NewGuid().ToString("N"));
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            Directory.CreateDirectory(Path.Combine(_tempDir, "music"));
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Path"] = Path.Combine(_tempDir, "test.db"),
                ["Business:TimeZone"] = "Asia/Ho_Chi_Minh",
                ["Music:OutputPath"] = Path.Combine(_tempDir, "music")
            }));
        }
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing) return;
            try { if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true); } catch { }
        }
    }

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
        Assert.Equal(string.Empty, MusicFileName.Sanitize("ㅤㅤㅤ"));
    }

    [Fact]
    public async Task Music_page_and_controller_validate_urls_and_auth()
    {
        var env = _factory.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
        var opts = _factory.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<POS.Web.Options.MusicOptions>>().Value;
        var dir = Path.IsPathRooted(opts.OutputPath) ? opts.OutputPath : Path.Combine(env.ContentRootPath, opts.OutputPath);
        Directory.CreateDirectory(dir);
        var trackFull = Path.Combine(dir, $"__dashboard-{Guid.NewGuid():N}.mp3");
        await File.WriteAllBytesAsync(trackFull, new byte[] { 1, 2, 3 });
        try
        {
            using var anon = AuthTestHelper.CreateNoRedirect(_factory);
            Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/music")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/api/music/tracks")).StatusCode);
            var dashboard = System.Net.WebUtility.HtmlDecode(await anon.GetStringAsync("/"));
            Assert.Contains("music-bento", dashboard);
            Assert.Contains("id=\"music-bento\" hidden", dashboard);
            Assert.Contains("/js/music-boot.js", dashboard);
            Assert.Contains("music/background.js", await anon.GetStringAsync("/js/shell.js"));
        }
        finally
        {
            if (File.Exists(trackFull)) File.Delete(trackFull);
        }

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
    [Fact]
    public async Task Dashboard_hides_music_player_when_library_empty()
    {
        using var factory = new EmptyMusicFactory();
        using var client = factory.CreateClient();
        var dashboard = await client.GetStringAsync("/");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/")).StatusCode);
        Assert.DoesNotContain("music-bento", dashboard);
        Assert.DoesNotContain("Mở trình phát", System.Net.WebUtility.HtmlDecode(dashboard));
    }

    [Fact]
    public async Task Music_tags_crud_and_track_assignment_persist()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var env = _factory.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
        var opts = _factory.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<POS.Web.Options.MusicOptions>>().Value;
        var dir = Path.IsPathRooted(opts.OutputPath) ? opts.OutputPath : Path.Combine(env.ContentRootPath, opts.OutputPath);
        Directory.CreateDirectory(dir);
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var file = $"__tagtest-{suffix}.mp3";
        var renamedFile = $"__tagtest-renamed-{suffix}.mp3";
        var full = Path.Combine(dir, file);
        var renamedFull = Path.Combine(dir, renamedFile);
        await File.WriteAllBytesAsync(full, new byte[] { 1, 2, 3 });
        try
        {
            var noToken = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/music/tags", "{\"name\":\"Khác\"}"));
            Assert.Equal(HttpStatusCode.BadRequest, noToken.StatusCode);
            var bad = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/music/tags", "{\"name\":\"   \"}", token));
            Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
            var created = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/music/tags", "{\"name\":\"  Chill   tối\"}", token));
            Assert.Equal(HttpStatusCode.OK, created.StatusCode);
            using var createdDoc = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
            var tagId = createdDoc.RootElement.GetProperty("id").GetInt32();
            Assert.Equal("Chill tối", createdDoc.RootElement.GetProperty("name").GetString());
            var duplicate = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/music/tags", "{\"name\":\"chill TỐI\"}", token));
            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

            var assign = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Put, "/api/music/tracks/tags", $"{{\"fileName\":\"{file}\",\"tagIds\":[{tagId}]}}", token));
            Assert.Equal(HttpStatusCode.OK, assign.StatusCode);
            using (var tracksDoc = JsonDocument.Parse(await client.GetStringAsync("/api/music/tracks")))
            {
                var track = tracksDoc.RootElement.EnumerateArray().First(t => t.GetProperty("id").GetString() == file);
                Assert.Equal(tagId, track.GetProperty("tagIds")[0].GetInt32());
            }
            var missingTrack = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Put, "/api/music/tracks/tags", "{\"fileName\":\"missing.mp3\",\"tagIds\":[]}", token));
            Assert.Equal(HttpStatusCode.NotFound, missingTrack.StatusCode);
            var page = await client.GetStringAsync("/music");
            Assert.Contains("music-tags-data", page);
            Assert.Contains("Chill tối", page);

            var renameTag = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Put, $"/api/music/tags/{tagId}", "{\"name\":\"Lo-fi\"}", token));
            Assert.Equal(HttpStatusCode.OK, renameTag.StatusCode);
            Assert.Contains("Lo-fi", await client.GetStringAsync("/api/music/tags"));
            var renameTrack = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/music/tracks/rename",
                $"{{\"fileName\":\"{file}\",\"name\":\"{Path.GetFileNameWithoutExtension(renamedFile)}\"}}", token));
            Assert.Equal(HttpStatusCode.OK, renameTrack.StatusCode);
            using (var tracksDoc = JsonDocument.Parse(await client.GetStringAsync("/api/music/tracks")))
            {
                var track = tracksDoc.RootElement.EnumerateArray().First(t => t.GetProperty("id").GetString() == renamedFile);
                Assert.Equal(tagId, track.GetProperty("tagIds")[0].GetInt32());
            }

            var deleted = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Delete, $"/api/music/tags/{tagId}", "{}", token));
            Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
            using (var tracksDoc = JsonDocument.Parse(await client.GetStringAsync("/api/music/tracks")))
            {
                var track = tracksDoc.RootElement.EnumerateArray().First(t => t.GetProperty("id").GetString() == renamedFile);
                Assert.Empty(track.GetProperty("tagIds").EnumerateArray());
            }
            var deleteAgain = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Delete, $"/api/music/tags/{tagId}", "{}", token));
            Assert.Equal(HttpStatusCode.NotFound, deleteAgain.StatusCode);

            var deleteTrack = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Delete, "/api/music/tracks", $"{{\"fileName\":\"{renamedFile}\"}}", token));
            Assert.Equal(HttpStatusCode.OK, deleteTrack.StatusCode);
            Assert.False(File.Exists(renamedFull));
            using (var tracksDoc = JsonDocument.Parse(await client.GetStringAsync("/api/music/tracks")))
            {
                Assert.DoesNotContain(tracksDoc.RootElement.EnumerateArray(), t => t.GetProperty("id").GetString() == renamedFile);
            }
            var deleteTrackAgain = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Delete, "/api/music/tracks", $"{{\"fileName\":\"{renamedFile}\"}}", token));
            Assert.Equal(HttpStatusCode.NotFound, deleteTrackAgain.StatusCode);
        }
        finally
        {
            if (File.Exists(full)) File.Delete(full);
            if (File.Exists(renamedFull)) File.Delete(renamedFull);
        }
    }
}

using System.Text.Json;
using Xunit;

namespace POS.ArchitectureTests;

public sealed class FinalArchitectureTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "HienXanh.sln"))) return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Repo root not found.");
    }

    [Fact]
    public void Legacy_spa_and_endpoint_file_are_removed()
    {
        var root = Root();
        Assert.False(File.Exists(Path.Combine(root, "POS.Web", "wwwroot", "app.js")));
        Assert.False(File.Exists(Path.Combine(root, "POS.Web", "wwwroot", "index.html")));
        Assert.False(File.Exists(Path.Combine(root, "POS.Web", "wwwroot", "styles.css")));
        Assert.False(File.Exists(Path.Combine(root, "POS.Web", "ApiEndpoints.cs")));
    }

    [Fact]
    public void Legacy_large_file_allowlist_is_empty()
    {
        var path = Path.Combine(Root(), "scripts", "legacy-large-files.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        Assert.Empty(doc.RootElement.EnumerateObject());
    }

    [Fact]
    public void Service_worker_never_caches_html_or_api()
    {
        var sw = File.ReadAllText(Path.Combine(Root(), "POS.Web", "wwwroot", "sw.js"));
        Assert.DoesNotContain("cache.put('/index.html'", sw);
        Assert.Contains("hienxanh-pos-v65", sw);
        Assert.Contains("url.pathname.startsWith('/api/')", sw);
    }

    [Fact]
    public void Razor_pages_live_under_pages_and_use_central_layout()
    {
        var root = Root();
        var pages = Directory.GetFiles(Path.Combine(root, "POS.Web", "Pages"), "*.cshtml", SearchOption.AllDirectories);
        Assert.NotEmpty(pages);
        Assert.Contains(pages, p => p.EndsWith(Path.Combine("Pos", "Index.cshtml"), StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(pages, p => p.EndsWith(Path.Combine("Account", "Login.cshtml"), StringComparison.OrdinalIgnoreCase));
        Assert.True(File.Exists(Path.Combine(root, "POS.Web", "Pages", "Shared", "_Layout.cshtml")));
    }
}

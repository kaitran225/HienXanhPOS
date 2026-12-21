using System.Text.Json;
using System.Text.RegularExpressions;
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
        Assert.Matches("hienxanh-pos-v[0-9]+", sw);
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

    [Fact]
    public void Css_never_uses_colored_side_border_accent_strips()
    {
        var cssRoot = Path.Combine(Root(), "POS.Web", "wwwroot", "css");
        var offenders = new List<string>();
        foreach (var file in Directory.GetFiles(cssRoot, "*.css", SearchOption.AllDirectories))
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                if (!line.Contains("border-left", StringComparison.OrdinalIgnoreCase) &&
                    !line.Contains("border-right", StringComparison.OrdinalIgnoreCase)) continue;
                var trimmed = line.Trim();
                if (trimmed.StartsWith("/*", StringComparison.Ordinal) || trimmed.StartsWith("*", StringComparison.Ordinal)) continue;
                if (line.Contains("content:", StringComparison.OrdinalIgnoreCase)) continue; // chevron shapes made from borders
                if (Regex.IsMatch(line, @"border-(left|right)-(color|width)\s*:", RegexOptions.IgnoreCase))
                {
                    offenders.Add($"{Path.GetRelativePath(cssRoot, file)}:{i + 1}: {trimmed}");
                    continue;
                }
                foreach (Match match in Regex.Matches(line, @"border-(left|right)\s*:\s*([^;]+)", RegexOptions.IgnoreCase))
                {
                    var value = match.Groups[2].Value.Trim();
                    if (value is "0" or "none" || value == "1px solid var(--border)") continue;
                    offenders.Add($"{Path.GetRelativePath(cssRoot, file)}:{i + 1}: {trimmed}");
                }
            }
        }
        Assert.True(offenders.Count == 0,
            "Colored side-border accent strips are forbidden (AGENTS.md global styling rule); use badges/chips/icons/dots.\n" + string.Join("\n", offenders));
    }
}

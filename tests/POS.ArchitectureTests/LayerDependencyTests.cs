using System.Reflection;
using System.Xml.Linq;
using POS.Application.Common;
using Xunit;

namespace POS.ArchitectureTests;

public sealed class LayerDependencyTests
{
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "HienXanh.sln"))) return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Repository root not found.");
    }

    private static string[] CsprojProjectRefs(string projectName)
    {
        var path = Path.Combine(FindRepoRoot(), projectName, $"{projectName}.csproj");
        var doc = XDocument.Load(path);
        return doc.Descendants("ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension((string?)e.Attribute("Include") ?? string.Empty))
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();
    }

    private static bool HasForbidden(Assembly assembly, params string[] prefixes) =>
        assembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .Any(n => prefixes.Any(p => n.StartsWith(p, StringComparison.Ordinal)));

    [Fact]
    public void Core_Has_No_Project_Or_Tech_Dependencies()
    {
        Assert.Empty(CsprojProjectRefs("POS.Core"));
        var core = typeof(POS.Core.Models.MenuItem).Assembly;
        Assert.False(HasForbidden(core, "Microsoft.AspNetCore", "Microsoft.Data.Sqlite", "Microsoft.Extensions.Configuration"));
    }

    [Fact]
    public void Application_References_Only_Core_And_No_Tech_Assemblies()
    {
        Assert.Equal(new[] { "POS.Core" }, CsprojProjectRefs("POS.Application"));
        var app = typeof(Result).Assembly;
        Assert.False(HasForbidden(app, "Microsoft.AspNetCore", "Microsoft.Data.Sqlite", "POS.Data", "POS.Web"));
    }

    [Fact]
    public void Data_References_Only_Core_And_Application_Not_Web()
    {
        Assert.Equal(new[] { "POS.Application", "POS.Core" }, CsprojProjectRefs("POS.Data"));
        var data = typeof(POS.Data.SqliteConnectionFactory).Assembly;
        Assert.False(HasForbidden(data, "POS.Web"));
    }

    [Fact]
    public void Web_References_Only_Application_And_Data()
    {
        Assert.Equal(new[] { "POS.Application", "POS.Data" }, CsprojProjectRefs("POS.Web"));
        var web = Assembly.Load("POS.Web");
        Assert.NotNull(web);
    }

    [Fact]
    public void Core_And_Application_Source_Have_No_AspNet_Or_Sqlite_Usings()
    {
        var root = FindRepoRoot();
        foreach (var dir in new[] { "POS.Core", "POS.Application" })
        {
            var path = Path.Combine(root, dir);
            if (!Directory.Exists(path)) continue;
            foreach (var file in Directory.GetFiles(path, "*.cs", SearchOption.AllDirectories))
            {
                if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") ||
                    file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")) continue;
                var text = File.ReadAllText(file);
                Assert.DoesNotContain("using Microsoft.AspNetCore", text);
                Assert.DoesNotContain("using Microsoft.Data.Sqlite", text);
            }
        }
    }
}

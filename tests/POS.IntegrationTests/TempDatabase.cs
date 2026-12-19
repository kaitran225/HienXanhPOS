using Microsoft.Extensions.Configuration;
using POS.Data;

namespace POS.IntegrationTests;

public sealed class TempDatabase : IDisposable
{
    public string DirPath { get; }
    public string DbPath { get; }
    public IConfiguration Configuration { get; }
    public SqliteConnectionFactory Factory { get; }

    public TempDatabase(string? migrationsPath = null, string dbName = "test.db")
    {
        DirPath = Path.Combine(Path.GetTempPath(), "pos-db-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(DirPath);
        DbPath = Path.Combine(DirPath, dbName);
        Configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Database:Path"] = DbPath })
            .Build();
        SqliteDatabaseInitializer.Initialize(Configuration, migrationsPath);
        Factory = new SqliteConnectionFactory(Configuration);
    }

    public static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "HienXanh.sln"))) return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Repo root not found.");
    }

    public void Dispose()
    {
        try { if (Directory.Exists(DirPath)) Directory.Delete(DirPath, recursive: true); } catch { /* best effort */ }
    }
}

using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Data.Sqlite;
using POS.Core.Contracts;
using POS.Data;
using POS.Data.Repositories;
using POS.Data.Services;
using POS.Web;
using POS.Web.Hosting;
using POS.Web.Infrastructure.Authorization;
using POS.Web.Infrastructure.Middleware;
using POS.Web.Infrastructure.Security;
using POS.Web.Services;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
var logDir = Path.Combine(builder.Environment.ContentRootPath, "logs");
Directory.CreateDirectory(logDir);
builder.Host.UseSerilog((context, _, configuration) => configuration
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(Path.Combine(logDir, "pos-.log"), rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14));
builder.Services.AddPosOptions(builder.Configuration);
builder.Services.AddPosHealthChecks();
builder.Services.AddControllers();
builder.Services.AddRazorPages(options => options.Conventions.AddPosPageAuthorization());
builder.Services.AddPosAuth(builder.Configuration);
builder.Services.AddSingleton<IDbConnectionFactory, SqliteConnectionFactory>();
builder.Services.AddSingleton<ICategoryRepository, CategoryRepository>();
builder.Services.AddSingleton<IMenuItemRepository, MenuItemRepository>();
builder.Services.AddSingleton<IOrderRepository, OrderRepository>();
builder.Services.AddSingleton<IOrderDetailRepository, OrderDetailRepository>();
builder.Services.AddSingleton<ICustomerRepository, CustomerRepository>();
builder.Services.AddSingleton<IDiscountRepository, DiscountRepository>();
builder.Services.AddSingleton<IProductOptionRepository, ProductOptionRepository>();
builder.Services.AddSingleton<IOrderDetailOptionRepository, OrderDetailOptionRepository>();
builder.Services.AddSingleton<IShiftSessionRepository, ShiftSessionRepository>();
builder.Services.AddSingleton<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddSingleton<ITableRepository, TableRepository>();
builder.Services.AddSingleton<IRefundRepository, RefundRepository>();
builder.Services.AddSingleton<IAnalyticsRepository, AnalyticsRepository>();
builder.Services.AddSingleton<INotebookRepository, NotebookRepository>();
builder.Services.AddSingleton<ICheckoutRepository, CheckoutRepository>();
builder.Services.AddSingleton<ReceiptBuilder>();
builder.Services.AddSingleton<YoutubeMp3Service>();
builder.Services.AddSingleton<IRecipeCostService, RecipeCostService>();
builder.Services.AddSingleton<ISalesReportService, SalesReportService>();

var app = builder.Build();

// Ensure the shared SQLite database exists and is up to date before serving requests.
var dbPath = SqliteDatabaseEnsurer.EnsureExists(app.Configuration);
var connectionString = new SqliteConnectionStringBuilder { DataSource = dbPath, ForeignKeys = true, DefaultTimeout = 5 }.ConnectionString;
DatabaseMigrationRunner.Run(connectionString);
await using (var pragmaConn = new SqliteConnection(connectionString))
{
    await pragmaConn.OpenAsync();
    await using var pragma = pragmaConn.CreateCommand();
    pragma.CommandText = "PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL; PRAGMA busy_timeout=5000;";
    await pragma.ExecuteNonQueryAsync();
}
try
{
    app.Services.GetRequiredService<IRecipeCostService>().RefreshMenuCostsAsync().GetAwaiter().GetResult();
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Recipe cost cache refresh failed; values will be computed on demand.");
}
app.Services.GetRequiredService<InitialAdminSeeder>().SeedAsync().GetAwaiter().GetResult();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseSerilogRequestLogging();

app.UseDefaultFiles();
var contentTypeProvider = new FileExtensionContentTypeProvider();
contentTypeProvider.Mappings[".webmanifest"] = "application/manifest+json";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypeProvider,
    OnPrepareResponse = ctx =>
    {
        if (ctx.File.Name.EndsWith(".webmanifest", StringComparison.OrdinalIgnoreCase) ||
            ctx.File.Name.Equals("sw.js", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Context.Response.Headers.CacheControl = "no-cache";
        }
    }
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<AntiforgeryValidationMiddleware>();
app.MapPosHealthEndpoints();
app.MapControllers();
app.MapRazorPages();
app.MapApiEndpoints();
app.MapAdminEndpoints();
app.MapMusicEndpoints();

var webRoot = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
var indexHtml = Path.Combine(webRoot, "index.html");
var spaRoutes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    "pos", "orders", "menu", "inventory", "music", "finance", "saleslog",
    "recipes", "reports", "customers", "shift", "admin", "settings"
};
app.MapFallback(async context =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        await context.Response.WriteAsJsonAsync(new { error = "Không tìm thấy API." });
        return;
    }
    var method = context.Request.Method;
    if (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method))
    {
        context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
        return;
    }
    var requestPath = context.Request.Path.Value ?? "/";
    if (Path.HasExtension(requestPath))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    var route = requestPath.Trim('/').Split('/')[0];
    var acceptsHtml = context.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase);
    if (route.Length > 0 && !spaRoutes.Contains(route) && !acceptsHtml)
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.SendFileAsync(indexHtml);
});

app.Run();

public partial class Program;

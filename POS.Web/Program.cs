using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Data.Sqlite;
using POS.Core.Contracts;
using POS.Data;
using POS.Data.Repositories;
using POS.Data.Services;
using POS.Web;
using POS.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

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
var connectionString = new SqliteConnectionStringBuilder { DataSource = dbPath }.ConnectionString;
DatabaseMigrationRunner.Run(connectionString);
try
{
    app.Services.GetRequiredService<IRecipeCostService>().RefreshMenuCostsAsync().GetAwaiter().GetResult();
}
catch
{
    // Cost cache is optional; calculations are also computed on demand.
}

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (InvalidOperationException ex)
    {
        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { error = ex.Message });
        }
    }
    catch (SqliteException ex)
    {
        if (!context.Response.HasStarted)
        {
            var (status, message) = ex.SqliteErrorCode switch
            {
                19 or 787 or 1811 => (StatusCodes.Status409Conflict, "Dữ liệu đang được sử dụng hoặc trùng khoá, không thể thực hiện."),
                _ => (StatusCodes.Status500InternalServerError, "Lỗi cơ sở dữ liệu.")
            };
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new { error = message, detail = ex.Message });
        }
    }
    catch (Exception ex)
    {
        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new { error = "Có lỗi xảy ra trên máy chủ.", detail = ex.Message });
        }
    }
});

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

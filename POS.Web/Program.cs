using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Data.Sqlite;
using POS.Application.Abstractions.Persistence;
using POS.Application.Features.Admin;
using POS.Application.Features.Checkout;
using POS.Application.Features.Customers;
using POS.Application.Features.Finance;
using POS.Application.Features.Inventory;
using POS.Application.Features.Music;
using POS.Application.Features.Orders;
using POS.Application.Features.Menu;
using POS.Application.Features.Recipes;
using POS.Application.Features.Reports;
using POS.Application.Features.SalesLog;
using POS.Application.Features.Shifts;
using POS.Core.Contracts;
using POS.Data;
using POS.Data.Integrations;
using POS.Data.Repositories;
using POS.Data.Stores;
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
builder.Services.AddSingleton<IFinanceRepository, FinanceRepository>();
builder.Services.AddSingleton<ISalesLogRepository, SalesLogRepository>();
builder.Services.AddSingleton<IIngredientRepository, IngredientRepository>();
builder.Services.AddSingleton<IRecipeRepository, RecipeRepository>();
builder.Services.AddSingleton<ReceiptBuilder>();
builder.Services.AddSingleton<IRecipeCostService, RecipeCostService>();
builder.Services.AddSingleton<ISalesReportService, SalesReportService>();
builder.Services.AddSingleton<GetInventoryHandler>();
builder.Services.AddSingleton<SaveIngredientHandler>();
builder.Services.AddSingleton<DeleteIngredientHandler>();
builder.Services.AddSingleton<SaveConversionsHandler>();
builder.Services.AddSingleton<GetMenuCatalogHandler>();
builder.Services.AddSingleton<SaveProductHandler>();
builder.Services.AddSingleton<DeleteProductHandler>();
builder.Services.AddSingleton<SaveCategoryHandler>();
builder.Services.AddSingleton<DeleteCategoryHandler>();
builder.Services.AddSingleton<SaveDiscountHandler>();
builder.Services.AddSingleton<DeleteDiscountHandler>();
builder.Services.AddSingleton<GetRecipesHandler>();
builder.Services.AddSingleton<SaveRecipeHandler>();
builder.Services.AddSingleton<DeleteRecipeHandler>();
builder.Services.AddSingleton<GetFinanceHandler>();
builder.Services.AddSingleton<SaveFinanceHandler>();
builder.Services.AddSingleton<DeleteFinanceHandler>();
builder.Services.AddSingleton<GetSalesLogHandler>();
builder.Services.AddSingleton<SaveSalesLogHandler>();
builder.Services.AddSingleton<DeleteSalesLogHandler>();
builder.Services.AddSingleton<SearchCustomersHandler>();
builder.Services.AddSingleton<SaveCustomerHandler>();
builder.Services.AddSingleton<DeleteCustomerHandler>();
builder.Services.AddSingleton<GetCurrentShiftHandler>();
builder.Services.AddSingleton<StartShiftHandler>();
builder.Services.AddSingleton<EndShiftHandler>();
builder.Services.AddSingleton(sp =>
{
    var tax = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<POS.Web.Options.TaxOptions>>().Value;
    var loyalty = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<POS.Web.Options.LoyaltyOptions>>().Value;
    return new CheckoutPricingSettings(tax.Rate, loyalty.ValuePerPoint, loyalty.EarnPerAmount, loyalty.EarnPoints);
});
builder.Services.AddSingleton(sp =>
{
    var receipt = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<POS.Web.Options.ReceiptOptions>>().Value;
    return new CheckoutReceiptSettings(receipt.BusinessName, receipt.Address, receipt.TaxId, receipt.ThankYou);
});
builder.Services.AddSingleton<ICheckoutPlanner, CheckoutPlanner>();
builder.Services.AddSingleton<ICheckoutStore, SqliteCheckoutStore>();
builder.Services.AddSingleton<CheckoutHandler>();
builder.Services.AddSingleton<LegacyCheckoutRequestAdapter>();
builder.Services.AddSingleton<IOrderTransactionStore, SqliteOrderTransactionStore>();
builder.Services.AddSingleton<RefundOrderHandler>();
builder.Services.AddSingleton<GetOrdersHandler>();
builder.Services.AddSingleton<GetOrderDetailHandler>();
builder.Services.AddSingleton<UpdateKitchenStatusHandler>();
builder.Services.AddSingleton<IAdminQueryStore, AdminQueryStore>();
builder.Services.AddSingleton<AdminQueryService>();
builder.Services.AddSingleton(sp =>
{
    var o = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<POS.Web.Options.MusicOptions>>().Value;
    var root = sp.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>().ContentRootPath;
    var tools = Path.IsPathRooted(o.ToolsPath) ? o.ToolsPath : Path.Combine(root, o.ToolsPath);
    var output = Path.IsPathRooted(o.OutputPath) ? o.OutputPath : Path.Combine(root, o.OutputPath);
    return new MusicToolSettings(tools, output, o.MaxFileSizeMb, o.TimeoutSeconds, o.MaxOutputBytes);
});
builder.Services.AddSingleton<IMusicConverter, YoutubeMp3Converter>();
builder.Services.AddSingleton<ConvertYoutubeHandler>();

var app = builder.Build();

await PosStartupRunner.RunAsync(app);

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

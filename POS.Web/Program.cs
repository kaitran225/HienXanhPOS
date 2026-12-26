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
using POS.Web.Hosting;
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
builder.Services.AddRazorPages();
builder.Services.AddPosWebServices();
builder.Services.AddSingleton<IDbConnectionFactory, SqliteConnectionFactory>();
builder.Services.AddSingleton<ICategoryRepository, CategoryRepository>();
builder.Services.AddSingleton<IMenuItemRepository, MenuItemRepository>();
builder.Services.AddSingleton<IOrderRepository, OrderRepository>();
builder.Services.AddSingleton<IOrderDetailRepository, OrderDetailRepository>();
builder.Services.AddSingleton<IPriceHistoryRepository, PriceHistoryRepository>();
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
builder.Services.AddSingleton<IMusicTagRepository, MusicTagRepository>();
builder.Services.AddSingleton<IIngredientRepository, IngredientRepository>();
builder.Services.AddSingleton<IIngredientCategoryRepository, IngredientCategoryRepository>();
builder.Services.AddSingleton<IRecipeRepository, RecipeRepository>();
builder.Services.AddSingleton<IIngredientScheduleRepository, IngredientScheduleRepository>();
builder.Services.AddSingleton<ReceiptBuilder>();
builder.Services.AddSingleton<IRecipeCostService, RecipeCostService>();
builder.Services.AddSingleton<IMenuStockEstimator, MenuStockEstimator>();
builder.Services.AddSingleton<ISalesReportService, SalesReportService>();
builder.Services.AddSingleton<CostConfigStore>();
builder.Services.AddSingleton<CostBreakdownService>();
builder.Services.AddSingleton<IPriceChangePolicy, PriceChangePolicy>();
builder.Services.AddSingleton<GetInventoryHandler>();
builder.Services.AddSingleton<GetIngredientCategoriesHandler>();
builder.Services.AddSingleton<SaveIngredientCategoryHandler>();
builder.Services.AddSingleton<DeleteIngredientCategoryHandler>();
builder.Services.AddSingleton<SaveIngredientHandler>();
builder.Services.AddSingleton<GetIngredientSchedulesHandler>();
builder.Services.AddSingleton<SaveIngredientScheduleHandler>();
builder.Services.AddSingleton<DeleteIngredientScheduleHandler>();
builder.Services.AddSingleton<SaveDueImportsHandler>();
builder.Services.AddSingleton<DeleteIngredientHandler>();
builder.Services.AddSingleton<FinishIngredientHandler>();
builder.Services.AddSingleton<DeleteCatalogIngredientHandler>();
builder.Services.AddSingleton<OpenIngredientHandler>();
builder.Services.AddSingleton<SaveIngredientInfoHandler>();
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
builder.Services.AddSingleton<Func<CheckoutPricingSettings>>(sp => () =>
{
    var cost = sp.GetRequiredService<CostConfigStore>().Get();
    var loyalty = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<POS.Web.Options.LoyaltyOptions>>().Value;
    return new CheckoutPricingSettings(cost.VatRate, loyalty.ValuePerPoint, loyalty.EarnPerAmount, loyalty.EarnPoints);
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
builder.Services.AddSingleton<EditOrderHandler>();
builder.Services.AddSingleton<DeleteOrderHandler>();
builder.Services.AddSingleton<GetOrdersHandler>();
builder.Services.AddSingleton<GetOrderDetailHandler>();
builder.Services.AddSingleton<UpdateKitchenStatusHandler>();
builder.Services.AddSingleton<IAdminQueryStore, AdminQueryStore>();
builder.Services.AddSingleton<AdminQueryService>();
builder.Services.AddSingleton<AdminErdService>();
builder.Services.AddSingleton<SettingsBackupService>();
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
builder.Services.AddSingleton<MusicConversionJobStore>();

builder.Services.AddHostedService<POS.Web.Services.BackupScheduler>();
var app = builder.Build();

await PosStartupRunner.RunAsync(app);

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseSerilogRequestLogging();
app.UseMiddleware<AuditLogMiddleware>();

var contentTypeProvider = new FileExtensionContentTypeProvider();
contentTypeProvider.Mappings[".webmanifest"] = "application/manifest+json";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypeProvider,
    OnPrepareResponse = ctx =>
    {
        var name = ctx.File.Name;
        if (name.EndsWith(".webmanifest", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith(".js", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith(".css", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("sw.js", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Context.Response.Headers.CacheControl = "no-cache";
        }
    }
});
app.UseRateLimiter();
app.UseMiddleware<AntiforgeryValidationMiddleware>();
app.MapPosHealthEndpoints();
app.MapControllers();
app.MapGet("/settings/costs", () => Results.Redirect("/finance?tab=costs", permanent: true));
app.MapGet("/inventory/import", (HttpRequest request) => Results.Redirect("/inventory?tab=imports" + (request.QueryString.HasValue ? "&" + request.QueryString.Value!.TrimStart('?') : "")));
app.MapGet("/inventory/bulk", (HttpRequest request) => Results.Redirect("/inventory?tab=bulk" + (request.QueryString.HasValue ? "&" + request.QueryString.Value!.TrimStart('?') : "")));
app.MapRazorPages();

app.MapGet("/api/health", (IConfiguration config) => Results.Ok(new
{
    status = "ok",
    database = "sqlite",
    path = config["Database:Path"] ?? "data/hienxanh.db"
})).AllowAnonymous();

app.Run();

public partial class Program;

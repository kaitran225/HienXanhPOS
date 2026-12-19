using Microsoft.Extensions.Options;
using POS.Core.Contracts;
using POS.Data;

using POS.Web.Services;
namespace POS.Web.Hosting;

public static class PosStartupRunner
{
    public static async Task RunAsync(WebApplication app, CancellationToken cancellationToken = default)
    {
        OptionsRegistration.ValidatePosConfiguration(app.Services);
        var migrationsPath = app.Configuration["Database:MigrationsPath"];
        _ = SqliteDatabaseInitializer.Initialize(app.Configuration, string.IsNullOrWhiteSpace(migrationsPath) ? null : migrationsPath);
        await app.Services.GetRequiredService<IRecipeCostService>().RefreshMenuCostsAsync(cancellationToken).ConfigureAwait(false);
        await app.Services.GetRequiredService<AdminErdService>().EnsureAsync(cancellationToken).ConfigureAwait(false);
    }
}

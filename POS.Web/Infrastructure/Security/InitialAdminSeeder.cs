using Microsoft.Extensions.Options;
using POS.Application.Abstractions;
using POS.Application.Security;
using POS.Web.Options;

namespace POS.Web.Infrastructure.Security;

public sealed class InitialAdminSeeder(
    IUserRepository users,
    CreateInitialAdminHandler handler,
    IOptions<AuthOptions> options)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await users.CountAsync(cancellationToken).ConfigureAwait(false) > 0) return;
        var auth = options.Value;
        if (string.IsNullOrWhiteSpace(auth.InitialAdminPassword))
            throw new InvalidOperationException("No users exist; set Auth:InitialAdminPassword in appsettings.Local.json or environment before startup.");
        var result = await handler.HandleAsync(
            new CreateAdminRequest(auth.InitialAdminUsername, auth.InitialAdminPassword, "Quản trị"), cancellationToken).ConfigureAwait(false);
        if (!result.IsSuccess)
            throw new InvalidOperationException(result.Error?.Message ?? "Initial admin seeding failed.");
    }
}

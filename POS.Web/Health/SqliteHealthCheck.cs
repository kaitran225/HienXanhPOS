using Microsoft.Extensions.Diagnostics.HealthChecks;
using POS.Core.Contracts;

namespace POS.Web.Health;

public sealed class SqliteHealthCheck(IDbConnectionFactory factory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var conn = factory.CreateConnection();
            await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT 1";
            await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            return HealthCheckResult.Healthy("sqlite");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("sqlite", ex);
        }
    }
}

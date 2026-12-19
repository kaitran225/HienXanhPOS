using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using POS.Web.Health;

namespace POS.Web.Hosting;

public static class HealthEndpointRegistration
{
    public static IServiceCollection AddPosHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks().AddCheck<SqliteHealthCheck>("sqlite", tags: new[] { "ready" });
        return services;
    }

    public static void MapPosHealthEndpoints(this WebApplication app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false, ResponseWriter = WriteAsync }).AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains("ready"),
            ResponseWriter = WriteAsync
        }).AllowAnonymous();
    }

    private static Task WriteAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        var payload = new
        {
            status = report.Status == HealthStatus.Healthy ? "ok" : "unhealthy",
            checks = report.Entries.ToDictionary(e => e.Key, e => e.Value.Status.ToString().ToLowerInvariant())
        };
        return context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}

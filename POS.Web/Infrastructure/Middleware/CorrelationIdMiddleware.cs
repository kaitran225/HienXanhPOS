using Serilog.Context;

namespace POS.Web.Infrastructure.Middleware;

public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var id = context.Request.Headers["X-Correlation-ID"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(id)) id = Guid.NewGuid().ToString("N");
        id = id.Trim();
        if (id.Length > 64) id = id[..64];
        context.TraceIdentifier = id;
        context.Items["CorrelationId"] = id;
        context.Response.Headers["X-Correlation-ID"] = id;
        using (LogContext.PushProperty("CorrelationId", id))
        {
            await next(context);
        }
    }
}

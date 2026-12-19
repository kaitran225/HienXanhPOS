using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;

namespace POS.Web.Infrastructure.Security;

public sealed class AntiforgeryValidationMiddleware(RequestDelegate next)
{
    private static readonly string[] UnsafeMethods = { "POST", "PUT", "PATCH", "DELETE" };

    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery)
    {
        if (UnsafeMethods.Contains(context.Request.Method, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                if (IsJsonRequest(context))
                {
                    context.Response.ContentType = "application/json; charset=utf-8";
                    await context.Response.WriteAsync(JsonSerializer.Serialize(new
                    {
                        error = "Phiên xác thực không hợp lệ, vui lòng tải lại trang.",
                        code = "antiforgery"
                    }));
                }
                else
                {
                    context.Response.ContentType = "text/plain; charset=utf-8";
                    await context.Response.WriteAsync("Phiên xác thực không hợp lệ, vui lòng tải lại trang.");
                }
                return;
            }
        }
        await next(context);
    }

    private static bool IsJsonRequest(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/api")) return true;
        if (string.Equals(context.Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)) return true;
        return context.Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
    }
}

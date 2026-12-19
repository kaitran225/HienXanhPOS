using System.Text.Json;
using Microsoft.Data.Sqlite;
using POS.Application.Common;

namespace POS.Web.Infrastructure.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            var correlationId = context.Items["CorrelationId"] as string ?? context.TraceIdentifier;
            var (status, code, message, logAsError) = Map(ex);
            if (logAsError) logger.LogError(ex, "Unhandled request error {CorrelationId}", correlationId);
            else logger.LogWarning(ex, "Request rejected {CorrelationId} {Code}", correlationId, code);

            if (IsJsonRequest(context))
            {
                context.Response.StatusCode = status;
                context.Response.ContentType = "application/json; charset=utf-8";
                await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = message, code, correlationId }));
            }
            else
            {
                context.Response.StatusCode = status;
                context.Response.ContentType = "text/plain; charset=utf-8";
                await context.Response.WriteAsync(message);
            }
        }
    }

    private static (int Status, string Code, string Message, bool LogError) Map(Exception ex) => ex switch
    {
        ValidationException ve => (StatusCodes.Status400BadRequest, "validation", ve.Message, false),
        NotFoundException nf => (StatusCodes.Status404NotFound, "not_found", nf.Message, false),
        ConflictException cf => (StatusCodes.Status409Conflict, "conflict", cf.Message, false),
        SqliteException { SqliteErrorCode: 19 or 787 or 1811 } =>
            (StatusCodes.Status409Conflict, "conflict", "Dữ liệu đang được sử dụng hoặc trùng khoá, không thể thực hiện.", false),
        SqliteException { SqliteErrorCode: 5 or 6 } =>
            (StatusCodes.Status503ServiceUnavailable, "busy", "Cơ sở dữ liệu đang bận, vui lòng thử lại.", false),
        SqliteException => (StatusCodes.Status500InternalServerError, "database", "Lỗi cơ sở dữ liệu.", true),
        OperationCanceledException => (StatusCodes.Status408RequestTimeout, "cancelled", "Yêu cầu đã bị huỷ.", false),
        _ => (StatusCodes.Status500InternalServerError, "server", "Có lỗi xảy ra trên máy chủ.", true)
    };

    private static bool IsJsonRequest(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/api")) return true;
        var accept = context.Request.Headers.Accept.ToString();
        return accept.Contains("application/json", StringComparison.OrdinalIgnoreCase);
    }
}

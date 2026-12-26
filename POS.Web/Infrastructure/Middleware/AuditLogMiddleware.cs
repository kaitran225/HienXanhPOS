using System.Text.Json;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Web.Infrastructure.Middleware;

/// <summary>Records every mutating HTTP action (including rejected attempts) in audit_log.</summary>
public sealed class AuditLogMiddleware(RequestDelegate next, ILogger<AuditLogMiddleware> logger)
{
    private static readonly HashSet<string> SafeMethods = new(StringComparer.OrdinalIgnoreCase) { "GET", "HEAD", "OPTIONS", "TRACE" };
    private const int MaxFormBytes = 65536;
    private const int MaxFieldCount = 20;
    private const int MaxFieldLength = 200;

    public async Task InvokeAsync(HttpContext context, IAuditLogRepository auditLog)
    {
        var method = context.Request.Method.ToUpperInvariant();
        if (SafeMethods.Contains(method))
        {
            await next(context);
            return;
        }
        var path = context.Request.Path.Value ?? "/";
        var query = context.Request.QueryString.HasValue ? context.Request.QueryString.Value! : string.Empty;
        var handler = context.Request.Query["handler"].ToString();
        var fields = await ReadFormFieldsAsync(context.Request);
        await next(context);

        var status = context.Response.StatusCode;
        if (status < 400 && HasDedicatedAudit(path, handler)) return;

        try
        {
            var entityType = EntityTypeFromPath(path);
            var entityId = EntityIdFrom(context, fields);
            var action = string.IsNullOrWhiteSpace(handler) ? $"{method} {path}" : $"{method} {path}#{handler}";
            var details = new Dictionary<string, object?> { ["status"] = status };
            if (!string.IsNullOrWhiteSpace(query)) details["query"] = query.Length > 300 ? query[..300] : query;
            if (fields.Count > 0) details["fields"] = fields;
            await auditLog.AddAsync(new AuditLogEntry
            {
                Username = context.User?.Identity?.Name ?? "Staff",
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Details = JsonSerializer.Serialize(details, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                CreatedAt = DateTime.UtcNow
            }, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not write audit log for {Method} {Path}", method, path);
        }
    }

    private static async Task<Dictionary<string, string>> ReadFormFieldsAsync(HttpRequest request)
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!request.HasFormContentType || request.ContentLength is null or <= 0 or > MaxFormBytes) return fields;
        try
        {
            var form = await request.ReadFormAsync(request.HttpContext.RequestAborted);
            foreach (var field in form)
            {
                if (fields.Count >= MaxFieldCount) break;
                var key = field.Key;
                if (key.StartsWith("__", StringComparison.Ordinal) ||
                    key.Contains("token", StringComparison.OrdinalIgnoreCase) ||
                    key.Contains("password", StringComparison.OrdinalIgnoreCase) ||
                    key.Contains("secret", StringComparison.OrdinalIgnoreCase)) continue;
                var value = field.Value.ToString();
                if (value.Length > MaxFieldLength) value = value[..MaxFieldLength] + "…";
                fields[key] = value;
            }
        }
        catch
        {
            // Audit must never break the request because of malformed/oversized form data.
        }
        return fields;
    }

    private static bool HasDedicatedAudit(string path, string handler)
    {
        if (path.Equals("/api/pos/checkout", StringComparison.OrdinalIgnoreCase)) return true;
        if (!path.StartsWith("/orders/", StringComparison.OrdinalIgnoreCase)) return false;
        return handler.Equals("Edit", StringComparison.OrdinalIgnoreCase)
            || handler.Equals("Delete", StringComparison.OrdinalIgnoreCase)
            || handler.Equals("Refund", StringComparison.OrdinalIgnoreCase);
    }

    private static string? EntityTypeFromPath(string path)
    {
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0) return null;
        return segments[0].Equals("api", StringComparison.OrdinalIgnoreCase) && segments.Length > 1 ? segments[1] : segments[0];
    }

    private static int? EntityIdFrom(HttpContext context, IReadOnlyDictionary<string, string> fields)
    {
        foreach (var key in new[] { "id", "Id", "EditId", "OrderId", "IngredientId", "DetailId" })
        {
            if (int.TryParse(context.Request.Query[key], out var queryId)) return queryId;
            if (fields.TryGetValue(key, out var value) && int.TryParse(value, out var formId)) return formId;
            if (context.Request.RouteValues.TryGetValue(key, out var routeValue) && int.TryParse(Convert.ToString(routeValue), out var routeId)) return routeId;
        }
        return null;
    }
}

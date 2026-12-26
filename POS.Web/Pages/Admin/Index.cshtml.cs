using System.Text.Json;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Features.Admin;
using POS.Core.Contracts;
using POS.Web.Services;

namespace POS.Web.Pages.Admin;

public sealed class IndexModel(AdminQueryService service, AdminErdService erdService, IDbConnectionFactory dbFactory) : PageModel
{
    public sealed record AuditRow(int Id, DateTime CreatedAt, string Username, string Action, string EntityType, int? EntityId, string? Details);
    public IReadOnlyList<AdminSchemaTable> Tables { get; private set; } = Array.Empty<AdminSchemaTable>();
    public string SchemaJson { get; private set; } = "[]";
    public string ErdSvg { get; private set; } = string.Empty;
    public string ActiveTab { get; private set; } = "query";
    public IReadOnlyList<AuditRow> AuditRows { get; private set; } = Array.Empty<AuditRow>();

    public async Task OnGetAsync(string? tab, CancellationToken ct)
    {
        ActiveTab = tab is "erd" or "data" or "audit" ? tab : "query";
        var result = await service.GetSchemaAsync(ct);
        Tables = result.Value ?? Array.Empty<AdminSchemaTable>();
        SchemaJson = JsonSerializer.Serialize(Tables, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            .Replace("</", "<\\/", StringComparison.Ordinal);
        ErdSvg = Tables.Count > 0 ? erdService.GetErd(Tables).Svg : string.Empty;
        if (ActiveTab == "audit") AuditRows = await LoadAuditAsync(ct).ConfigureAwait(false);
    }
    private async Task<IReadOnlyList<AuditRow>> LoadAuditAsync(CancellationToken ct)
    {
        var rows = new List<AuditRow>();
        await using var conn = dbFactory.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, username, action, entity_type, entity_id, details, created_at FROM audit_log ORDER BY id DESC LIMIT 200";
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            DateTime.TryParse(reader.IsDBNull(6) ? string.Empty : reader.GetString(6), out var created);
            rows.Add(new AuditRow(
                reader.GetInt32(0), created,
                reader.IsDBNull(1) ? "—" : reader.GetString(1),
                reader.IsDBNull(2) ? "—" : reader.GetString(2),
                reader.IsDBNull(3) ? "—" : reader.GetString(3),
                reader.IsDBNull(4) ? (int?)null : Convert.ToInt32(reader.GetValue(4)),
                reader.IsDBNull(5) ? null : reader.GetString(5)));
        }
        return rows;
    }
}

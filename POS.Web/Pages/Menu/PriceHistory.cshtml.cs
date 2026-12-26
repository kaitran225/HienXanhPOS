using System.Globalization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Application.Abstractions;
using POS.Core.Contracts;

namespace POS.Web.Pages.Menu;

public sealed class PriceHistoryModel(IPriceHistoryRepository repo, IBusinessClock clock) : PageModel
{
    public sealed record Row(string ChangedAt, string EntityName, string FieldLabel, decimal? OldValue, decimal? NewValue, string ChangedBy, string? Reason);
    public IReadOnlyList<Row> Rows { get; private set; } = Array.Empty<Row>();
    public string Search { get; private set; } = string.Empty;

    public async Task OnGetAsync(string? q, CancellationToken ct)
    {
        Search = q?.Trim() ?? string.Empty;
        var entries = await repo.GetRecentAsync(Search, 300, ct).ConfigureAwait(false);
        Rows = entries.Select(e => new Row(
            FormatLocal(e.ChangedAt),
            string.IsNullOrWhiteSpace(e.EntityName) ? $"{EntityTypeLabel(e.EntityType)} #{e.EntityId}" : e.EntityName!,
            FieldLabel(e.Field),
            e.OldValue,
            e.NewValue,
            e.ChangedBy,
            e.Reason)).ToList();
    }

    private string FormatLocal(string value)
    {
        if (!DateTime.TryParseExact(value, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var utc))
            return value;
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), clock.TimeZone);
        return local.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
    }

    private static string EntityTypeLabel(string type) => type switch
    {
        "menu_item" => "Món",
        "option_value" => "Tuỳ chọn",
        _ => type
    };

    private static string FieldLabel(string field) => field switch
    {
        "sell_price" => "Giá bán",
        "cost_override" => "Giá vốn tuỳ chỉnh",
        "extra_price" => "Phụ thu tuỳ chọn",
        _ => field
    };
}

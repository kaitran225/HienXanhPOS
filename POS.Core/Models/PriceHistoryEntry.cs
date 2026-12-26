namespace POS.Core.Models;

public sealed class PriceHistoryEntry
{
    public int Id { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string? EntityName { get; set; }
    public string Field { get; set; } = string.Empty;
    public decimal? OldValue { get; set; }
    public decimal? NewValue { get; set; }
    public string ChangedBy { get; set; } = "Staff";
    public string ChangedAt { get; set; } = string.Empty;
    public string? Reason { get; set; }
}

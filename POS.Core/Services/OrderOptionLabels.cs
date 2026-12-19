using POS.Core.Models;

namespace POS.Core.Services;

public static class OrderOptionLabels
{
    public sealed class Lookup
    {
        public Dictionary<int, ProductOptionGroup> GroupsById { get; } = new();
        public Dictionary<int, ProductOptionValue> ValuesById { get; } = new();
        public Dictionary<string, ProductOptionGroup> GroupsByType { get; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public static Lookup BuildLookup(IReadOnlyList<ProductOptionGroup> groups)
    {
        var lookup = new Lookup();
        foreach (var group in groups)
        {
            lookup.GroupsById[group.Id] = group;
            if (!string.IsNullOrWhiteSpace(group.OptionType))
                lookup.GroupsByType[group.OptionType] = group;
            foreach (var value in group.Values)
                lookup.ValuesById[value.Id] = value;
        }
        return lookup;
    }

    public static (string Label, string? Value) Resolve(OrderDetailOption option, Lookup lookup)
    {
        if (option.OptionValueId.HasValue && lookup.ValuesById.TryGetValue(option.OptionValueId.Value, out var value))
        {
            var label = lookup.GroupsById.TryGetValue(value.OptionGroupId, out var group) ? group.Name : "Tuỳ chọn";
            return (label, value.Name);
        }
        if (!string.IsNullOrWhiteSpace(option.OptionType) &&
            lookup.GroupsByType.TryGetValue(option.OptionType, out var typeGroup))
            return (typeGroup.Name, option.Note);
        if (string.Equals(option.OptionType, "note", StringComparison.OrdinalIgnoreCase))
            return ("Ghi chú", option.Note);
        return ("Tuỳ chọn", option.Note);
    }
}

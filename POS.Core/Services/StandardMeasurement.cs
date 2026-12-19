namespace POS.Core.Services;

/// <summary>
/// Single standardised measurement enum: mass in mg/g/kg and volume in ml/l.
/// No alias table: every measurement unit is one of these canonical codes.
/// </summary>
public static class StandardMeasurement
{
    public enum Unit
    {
        Mg,
        G,
        Kg,
        Ml,
        L
    }

    public static readonly IReadOnlyList<string> Units = ["mg", "g", "kg", "ml", "l"];

    private static readonly Dictionary<string, (Unit Unit, decimal ToBase, string Dimension)> Map = new(StringComparer.OrdinalIgnoreCase)
    {
        ["mg"] = (Unit.Mg, 0.001m, "mass"),
        ["g"] = (Unit.G, 1m, "mass"),
        ["kg"] = (Unit.Kg, 1000m, "mass"),
        ["ml"] = (Unit.Ml, 1m, "volume"),
        ["l"] = (Unit.L, 1000m, "volume")
    };

    public static string Normalize(string? unit) => (unit ?? string.Empty).Trim().ToLowerInvariant();

    public static bool TryParse(string? unit, out Unit parsed)
    {
        var key = Normalize(unit);
        if (Map.TryGetValue(key, out var entry))
        {
            parsed = entry.Unit;
            return true;
        }
        parsed = default;
        return false;
    }

    public static string Code(Unit unit) => unit switch
    {
        Unit.Mg => "mg",
        Unit.G => "g",
        Unit.Kg => "kg",
        Unit.Ml => "ml",
        Unit.L => "l",
        _ => "g"
    };

    /// <summary>Factor converting a value in <paramref name="fromUnit"/> to <paramref name="toUnit"/> within the same dimension.</summary>
    public static decimal? Factor(string? fromUnit, string? toUnit)
    {
        var from = Normalize(fromUnit);
        var to = Normalize(toUnit);
        if (from.Length == 0 || to.Length == 0) return null;
        if (string.Equals(from, to, StringComparison.Ordinal)) return 1m;
        if (!Map.TryGetValue(from, out var source) || !Map.TryGetValue(to, out var target)) return null;
        if (!string.Equals(source.Dimension, target.Dimension, StringComparison.Ordinal)) return null;
        return source.ToBase / target.ToBase;
    }
}

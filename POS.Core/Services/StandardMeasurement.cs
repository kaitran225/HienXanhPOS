namespace POS.Core.Services;

/// <summary>
/// Single standardised unit catalog for the whole app: measurement units use the
/// fixed metric enum (mg/g/kg/ml/l) and packaging units use fixed codes.
/// No free-text units and no alias table: legacy spellings are mapped once by migration
/// and accepted here only while standardising input.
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

    public enum UnitKind
    {
        Measurement,
        Packaging
    }

    public sealed record UnitDefinition(string Code, UnitKind Kind);

    private static readonly UnitDefinition[] CatalogItems =
    [
        new("mg", UnitKind.Measurement),
        new("g", UnitKind.Measurement),
        new("kg", UnitKind.Measurement),
        new("ml", UnitKind.Measurement),
        new("l", UnitKind.Measurement),
        new("gói", UnitKind.Packaging),
        new("hộp", UnitKind.Packaging),
        new("chai", UnitKind.Packaging),
        new("lon", UnitKind.Packaging),
        new("cái", UnitKind.Packaging),
        new("quả", UnitKind.Packaging),
        new("thìa", UnitKind.Packaging),
        new("thùng", UnitKind.Packaging)
    ];

    public static readonly IReadOnlyList<UnitDefinition> Catalog = CatalogItems;
    public static readonly IReadOnlyList<string> Units = CatalogItems.Where(u => u.Kind == UnitKind.Measurement).Select(u => u.Code).ToArray();
    public static readonly IReadOnlyList<string> PackagingUnits = CatalogItems.Where(u => u.Kind == UnitKind.Packaging).Select(u => u.Code).ToArray();
    public static readonly IReadOnlyList<string> AllUnits = CatalogItems.Select(u => u.Code).ToArray();

    private static readonly Dictionary<string, int> PackagingRank = new(StringComparer.OrdinalIgnoreCase)
    {
        ["thìa"] = 1,
        ["gói"] = 2,
        ["cái"] = 2,
        ["quả"] = 2,
        ["hộp"] = 3,
        ["lon"] = 3,
        ["chai"] = 3,
        ["thùng"] = 4
    };

    private static readonly Dictionary<string, (Unit Unit, decimal ToBase, string Dimension)> Map = new(StringComparer.OrdinalIgnoreCase)
    {
        ["mg"] = (Unit.Mg, 0.001m, "mass"),
        ["g"] = (Unit.G, 1m, "mass"),
        ["kg"] = (Unit.Kg, 1000m, "mass"),
        ["ml"] = (Unit.Ml, 1m, "volume"),
        ["l"] = (Unit.L, 1000m, "volume")
    };

    private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["gram"] = "g",
        ["grams"] = "g",
        ["gam"] = "g",
        ["gr"] = "g",
        ["kilogram"] = "kg",
        ["kilograms"] = "kg",
        ["kilogam"] = "kg",
        ["kilôgam"] = "kg",
        ["ký"] = "kg",
        ["kí"] = "kg",
        ["milliliter"] = "ml",
        ["milliliters"] = "ml",
        ["mililit"] = "ml",
        ["liter"] = "l",
        ["liters"] = "l",
        ["litre"] = "l",
        ["litres"] = "l",
        ["lit"] = "l",
        ["lít"] = "l",
        ["muỗng"] = "thìa",
        ["muỗngcanh"] = "thìa",
        ["muỗngcàphê"] = "thìa",
        ["muỗngcafe"] = "thìa"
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

    /// <summary>Standardises a unit into its canonical catalog code (case-insensitive, legacy aliases mapped).</summary>
    public static bool TryStandardize(string? unit, out string code)
    {
        var key = Normalize(unit);
        if (Aliases.TryGetValue(key, out var mapped)) key = mapped;
        if (key.Length > 0 && CatalogItems.Any(u => string.Equals(u.Code, key, StringComparison.OrdinalIgnoreCase)))
        {
            code = key;
            return true;
        }
        code = string.Empty;
        return false;
    }

    public static bool IsKnown(string? unit) => TryStandardize(unit, out _);

    public static bool IsPackaging(string? unit)
    {
        if (!TryStandardize(unit, out var code)) return false;
        return CatalogItems.Any(u => u.Kind == UnitKind.Packaging && string.Equals(u.Code, code, StringComparison.OrdinalIgnoreCase));
    }

    public static int Rank(string? unit)
    {
        if (!TryStandardize(unit, out var code)) return -1;
        return PackagingRank.TryGetValue(code, out var rank) ? rank : 0;
    }

    public static bool IsAllowedSubUnit(string? packagingUnit, string? subUnit)
    {
        if (!TryStandardize(packagingUnit, out var from) || !TryStandardize(subUnit, out var to)) return false;
        if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase)) return false;
        if (!IsPackaging(from)) return false;
        if (!IsPackaging(to)) return true;
        return Rank(to) < Rank(from);
    }

    public static IReadOnlyList<string> SubUnitsFor(string? packagingUnit)
    {
        if (!IsPackaging(packagingUnit)) return Array.Empty<string>();
        return AllUnits.Where(u => IsAllowedSubUnit(packagingUnit, u)).ToArray();
    }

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

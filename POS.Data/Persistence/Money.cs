using System.Globalization;

namespace POS.Data.Persistence;

public static class Money
{
    public static decimal Normalize(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);

    public static long ToDb(decimal value)
    {
        if (value != decimal.Truncate(value))
            throw new ArgumentException("Monetary value must be a whole đồng amount.", nameof(value));
        return checked((long)value);
    }

    public static decimal FromDb(long value) => value;

    public static decimal FromDb(object? dbValue)
    {
        if (dbValue is null or DBNull) return 0m;
        decimal value;
        try
        {
            value = Convert.ToDecimal(dbValue, CultureInfo.InvariantCulture);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Invalid monetary value.", ex);
        }
        if (value != decimal.Truncate(value))
            throw new InvalidOperationException("Legacy monetary value must be a whole đồng amount.");
        return decimal.Truncate(value);
    }
}

using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using POS.Core.Contracts;
using POS.Web.Options;

namespace POS.Web.Services;

/// <summary>Loads and saves the editable cost configuration (falls back to Cost appsettings defaults).</summary>
public sealed class CostConfigStore(IDbConnectionFactory factory, IOptions<CostOptions> defaults)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly object _gate = new();
    private CostOptions? _cached;

    public CostOptions Get()
    {
        lock (_gate)
        {
            if (_cached is null) _cached = LoadFromDb() ?? Clone(defaults.Value);
            return _cached;
        }
    }

    public void Save(CostOptions options)
    {
        lock (_gate)
        {
            var copy = Clone(options);
            SaveToDb(copy);
            _cached = copy;
        }
    }

    private CostOptions? LoadFromDb()
    {
        try
        {
            using var conn = factory.CreateConnection();
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT days_per_month, cups_per_day, daily_labor, supplies_json, operating_json, vat_name, vat_rate FROM cost_settings WHERE id = 1";
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;
            var supplies = JsonSerializer.Deserialize<List<SupplyCostItem>>(reader.GetString(3), JsonOptions) ?? new();
            var operating = JsonSerializer.Deserialize<List<OperatingCostItem>>(reader.GetString(4), JsonOptions) ?? new();
            return new CostOptions
            {
                VatName = reader.IsDBNull(5) ? "VAT" : reader.GetString(5),
                VatRate = reader.IsDBNull(6) ? 0.1m : ToDecimal(reader.GetValue(6)),
                DaysPerMonth = ToDecimal(reader.GetValue(0)),
                CupsPerDay = ToDecimal(reader.GetValue(1)),
                DailyLabor = ToDecimal(reader.GetValue(2)),
                Supplies = supplies,
                Operating = operating
            };
        }
        catch (Exception ex) when (ex is Microsoft.Data.Sqlite.SqliteException or JsonException or InvalidCastException)
        {
            return null;
        }
    }

    private void SaveToDb(CostOptions options)
    {
        using var conn = factory.CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO cost_settings (id, days_per_month, cups_per_day, daily_labor, supplies_json, operating_json, vat_name, vat_rate, updated_at)
VALUES (1, @Days, @Cups, @Labor, @Supplies, @Operating, @VatName, @VatRate, @Updated)
ON CONFLICT(id) DO UPDATE SET
  days_per_month = excluded.days_per_month,
  cups_per_day = excluded.cups_per_day,
  daily_labor = excluded.daily_labor,
  supplies_json = excluded.supplies_json,
  operating_json = excluded.operating_json,
  vat_name = excluded.vat_name,
  vat_rate = excluded.vat_rate,
  updated_at = excluded.updated_at";
        Add(cmd, "@VatName", string.IsNullOrWhiteSpace(options.VatName) ? "VAT" : options.VatName.Trim());
        Add(cmd, "@VatRate", options.VatRate);
        Add(cmd, "@Days", options.DaysPerMonth);
        Add(cmd, "@Cups", options.CupsPerDay);
        Add(cmd, "@Labor", options.DailyLabor);
        Add(cmd, "@Supplies", JsonSerializer.Serialize(options.Supplies, JsonOptions));
        Add(cmd, "@Operating", JsonSerializer.Serialize(options.Operating, JsonOptions));
        Add(cmd, "@Updated", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        cmd.ExecuteNonQuery();
    }

    private static void Add(System.Data.Common.DbCommand cmd, string name, object value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value;
        cmd.Parameters.Add(p);
    }

    private static decimal ToDecimal(object value) => value switch
    {
        decimal d => d,
        double d => Convert.ToDecimal(d),
        long l => l,
        _ => Convert.ToDecimal(value, CultureInfo.InvariantCulture)
    };

    private static CostOptions Clone(CostOptions source) => new()
    {
        VatName = source.VatName,
        VatRate = source.VatRate,
        DaysPerMonth = source.DaysPerMonth,
        CupsPerDay = source.CupsPerDay,
        DailyLabor = source.DailyLabor,
        Supplies = (source.Supplies ?? new()).Select(s => new SupplyCostItem
        {
            Name = s.Name,
            PackPrice = s.PackPrice,
            PackQuantity = s.PackQuantity,
            PerCup = s.PerCup
        }).ToList(),
        Operating = (source.Operating ?? new()).Select(o => new OperatingCostItem
        {
            Name = o.Name,
            MonthlyAmount = o.MonthlyAmount
        }).ToList()
    };
}

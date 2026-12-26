using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using POS.Application.Abstractions;
using POS.Application.Features.Menu;
using POS.Core.Contracts;
using POS.Web.Infrastructure.Middleware;
using POS.Web.Options;
using POS.Web.Services;
using Xunit;

namespace POS.IntegrationTests;

public sealed class PriceHistoryAuditTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public PriceHistoryAuditTests(TestWebAppFactory factory) => _factory = factory;

    private sealed class FixedClock(TimeZoneInfo zone, DateTime utcNow) : IBusinessClock
    {
        public TimeZoneInfo TimeZone => zone;
        public DateTime UtcNow => utcNow;
        public DateOnly BusinessToday() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcNow, zone));
        public DateTime ToUtc(DateOnly businessDate, TimeOnly localTime) =>
            TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(businessDate.ToDateTime(localTime), DateTimeKind.Unspecified), zone);
        public (DateTime FromUtcInclusive, DateTime ToUtcExclusive) LocalDateRangeToUtc(DateOnly from, DateOnly to)
        {
            if (to < from) (from, to) = (to, from);
            return (ToUtc(from, TimeOnly.MinValue), ToUtc(to.AddDays(1), TimeOnly.MinValue));
        }
    }

    private sealed class FixedPolicy(bool allowed, string message) : IPriceChangePolicy
    {
        public string BusinessHoursLabel => "07:00–22:00";
        public bool CanChangePrice(out string blockedMessage)
        {
            blockedMessage = allowed ? string.Empty : message;
            return allowed;
        }
    }

    [Fact]
    public void Price_change_window_allows_only_outside_business_hours()
    {
        var zone = TimeZoneInfo.Utc;
        static BusinessOptions RangeOptions(string open, string close) => new()
        {
            TimeZone = "UTC",
            Hours = new() { new BusinessHourRange { Open = open, Close = close } },
            RestrictPriceChangesToClosedHours = true
        };

        var options = Options.Create(RangeOptions("07:00", "22:00"));
        var inside = new PriceChangePolicy(options, new FixedClock(zone, new DateTime(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc)));
        Assert.False(inside.CanChangePrice(out var message));
        Assert.Contains("07:00–22:00", message);

        var atClose = new PriceChangePolicy(options, new FixedClock(zone, new DateTime(2026, 12, 27, 22, 0, 0, DateTimeKind.Utc)));
        Assert.True(atClose.CanChangePrice(out _));

        var beforeOpen = new PriceChangePolicy(options, new FixedClock(zone, new DateTime(2026, 12, 27, 6, 59, 0, DateTimeKind.Utc)));
        Assert.True(beforeOpen.CanChangePrice(out _));

        var overnight = Options.Create(RangeOptions("22:00", "06:00"));
        Assert.False(new PriceChangePolicy(overnight, new FixedClock(zone, new DateTime(2026, 12, 27, 23, 0, 0, DateTimeKind.Utc))).CanChangePrice(out _));
        Assert.True(new PriceChangePolicy(overnight, new FixedClock(zone, new DateTime(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc))).CanChangePrice(out _));

        var split = new BusinessOptions
        {
            TimeZone = "UTC",
            Hours = new()
            {
                new BusinessHourRange { Open = "06:00", Close = "12:00" },
                new BusinessHourRange { Open = "16:00", Close = "22:00" }
            },
            RestrictPriceChangesToClosedHours = true
        };
        var splitPolicy = new PriceChangePolicy(Options.Create(split), new FixedClock(zone, new DateTime(2026, 12, 27, 8, 0, 0, DateTimeKind.Utc)));
        Assert.False(splitPolicy.CanChangePrice(out var splitMessage));
        Assert.Contains("06:00–12:00, 16:00–22:00", splitMessage);
        Assert.True(new PriceChangePolicy(Options.Create(split), new FixedClock(zone, new DateTime(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc))).CanChangePrice(out _));
        Assert.False(new PriceChangePolicy(Options.Create(split), new FixedClock(zone, new DateTime(2026, 12, 27, 17, 0, 0, DateTimeKind.Utc))).CanChangePrice(out _));
        Assert.True(new PriceChangePolicy(Options.Create(split), new FixedClock(zone, new DateTime(2026, 12, 27, 23, 0, 0, DateTimeKind.Utc))).CanChangePrice(out _));

        var disabled = Options.Create(new BusinessOptions
        {
            TimeZone = "UTC",
            Hours = new() { new BusinessHourRange { Open = "07:00", Close = "22:00" } },
            RestrictPriceChangesToClosedHours = false
        });
        Assert.True(new PriceChangePolicy(disabled, new FixedClock(zone, new DateTime(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc))).CanChangePrice(out _));
    }

    [Fact]
    public void Configured_business_hours_bind_exactly_without_default_range()
    {
        var configured = _factory.Services.GetRequiredService<IOptions<BusinessOptions>>().Value.Hours;
        Assert.Equal(2, configured.Count);
        Assert.Equal(new[] { ("06:00", "12:00"), ("16:00", "22:00") }, configured.Select(h => (h.Open, h.Close)).ToArray());
    }

    [Fact]
    public async Task Price_history_records_initial_and_changed_prices_and_page_shows_them()
    {
        using var client = AuthTestHelper.CreateNoRedirect(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var categories = _factory.Services.GetRequiredService<ICategoryRepository>();
        var category = (await categories.GetAllAsync()).First();
        var name = "Price History Test " + Guid.NewGuid().ToString("N")[..6];
        var create = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/menu/products?handler=Save", new Dictionary<string, string>
        {
            ["Name"] = name, ["CategoryId"] = category.Id.ToString(), ["SellPrice"] = "25000", ["CostOverride"] = "10000",
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(System.Net.HttpStatusCode.Redirect, create.StatusCode);
        var items = _factory.Services.GetRequiredService<IMenuItemRepository>();
        var created = (await items.GetAllAsync()).Single(i => i.Name == name);
        var handler = _factory.Services.GetRequiredService<SaveProductHandler>();
        var update = await handler.HandleAsync(new SaveProductRequest(created.Id, name, 30000m, category.Id, 10000m, null, ActorUsername: "admin"));
        Assert.True(update.IsSuccess, update.Error?.Message);

        var history = _factory.Services.GetRequiredService<IPriceHistoryRepository>();
        var rows = await history.GetRecentAsync(name);
        var sellRows = rows.Where(r => r.EntityId == created.Id && r.Field == "sell_price").OrderBy(r => r.Id).ToList();
        Assert.Equal(2, sellRows.Count);
        Assert.Null(sellRows[0].OldValue);
        Assert.Equal(25000m, sellRows[0].NewValue);
        Assert.Equal(25000m, sellRows[1].OldValue);
        Assert.Equal(30000m, sellRows[1].NewValue);
        Assert.Equal("admin", sellRows[1].ChangedBy);
        Assert.Equal("Đổi giá", sellRows[1].Reason);

        var page = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/menu/price-history?q=" + Uri.EscapeDataString(name)));
        Assert.Contains(name, page);
        Assert.Contains("25.000 ₫", page);
        Assert.Contains("30.000 ₫", page);
        Assert.Contains("admin", page);
        Assert.Contains("Lịch sử giá", page);

        var blocked = new SaveProductHandler(
            items,
            categories,
            _factory.Services.GetRequiredService<IRecipeCostService>(),
            new FixedPolicy(false, "Chỉ được đổi giá ngoài giờ mở cửa (07:00–22:00)."),
            history,
            _factory.Services.GetRequiredService<IBusinessClock>());
        var refused = await blocked.HandleAsync(new SaveProductRequest(created.Id, name, 99000m, category.Id, 10000m, null));
        Assert.False(refused.IsSuccess);
        Assert.Equal("price_change_blocked", refused.Error!.Code);
        Assert.Equal(30000m, (await items.GetByIdAsync(created.Id))!.SellPrice);
    }

    [Fact]
    public async Task Audit_middleware_logs_successful_and_rejected_actions_with_fields()
    {
        using var client = AuthTestHelper.CreateNoRedirect(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var marker = "Audit Marker " + Guid.NewGuid().ToString("N")[..6];
        var ok = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/menu/categories?handler=Save", new Dictionary<string, string>
        {
            ["Name"] = marker, ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(System.Net.HttpStatusCode.Redirect, ok.StatusCode);

        var rejected = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/menu/categories?handler=Save", new Dictionary<string, string>
        {
            ["Name"] = marker + " rejected"
        }));
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, rejected.StatusCode);

        var connFactory = _factory.Services.GetRequiredService<POS.Core.Contracts.IDbConnectionFactory>();
        await using var conn = connFactory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT username, action, entity_type, details FROM audit_log WHERE action = 'POST /menu/categories#Save' AND details LIKE @Marker ORDER BY id";
        var p = cmd.CreateParameter(); p.ParameterName = "@Marker"; p.Value = $"%{marker}%"; cmd.Parameters.Add(p);
        var rows = new List<(string User, string Action, string Entity, string Details)>();
        await using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                rows.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.IsDBNull(3) ? string.Empty : reader.GetString(3)));
        }
        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => { Assert.Equal("Staff", r.User); Assert.Equal("menu", r.Entity); });
        Assert.Contains("\"status\":302", rows[0].Details);
        Assert.Contains("\"status\":400", rows[1].Details);
        Assert.Contains(marker, rows[0].Details);
    }

    [Fact]
    public async Task Audit_middleware_persists_when_request_is_aborted()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/test-abort";
        context.Request.QueryString = new QueryString("?handler=Ping");
        context.RequestAborted = cts.Token;
        var middleware = new AuditLogMiddleware(_ =>
        {
            context.Response.StatusCode = 400;
            return Task.CompletedTask;
        }, NullLogger<AuditLogMiddleware>.Instance);
        await middleware.InvokeAsync(context, _factory.Services.GetRequiredService<IAuditLogRepository>());

        var connFactory = _factory.Services.GetRequiredService<IDbConnectionFactory>();
        await using var conn = connFactory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM audit_log WHERE action = 'POST /test-abort#Ping' AND details LIKE '%\"status\":400%'";
        Assert.Equal(1, Convert.ToInt32(await cmd.ExecuteScalarAsync()));
    }
}

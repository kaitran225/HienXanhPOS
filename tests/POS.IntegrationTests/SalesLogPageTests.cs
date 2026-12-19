using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Application.Features.SalesLog;
using POS.Core.Contracts;
using POS.Core.Models;
using Xunit;

namespace POS.IntegrationTests;

public sealed class SalesLogPageTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public SalesLogPageTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Sales_log_page_auto_excludes_rows_on_pos_dates_and_allows_include()
    {
        var (cashier, pass, _) = await AuthTestHelper.CreateUserAsync(_factory, "sale-cashier", "Cashier");
        using var cashierClient = await AuthTestHelper.LoginClientAsync(_factory, cashier, pass);
        Assert.Equal(HttpStatusCode.Redirect, (await cashierClient.GetAsync("/saleslog")).StatusCode);

        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/saleslog")).StatusCode);

        var clock = _factory.Services.GetRequiredService<IBusinessClock>();
        var today = clock.BusinessToday();
        var (fromUtc, _) = clock.LocalDateRangeToUtc(today, today);
        var connFactory = _factory.Services.GetRequiredService<POS.Core.Contracts.IDbConnectionFactory>();
        await using (var conn = connFactory.CreateConnection())
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO orders (total_price, created_at, subtotal, payment_method) VALUES (20000, @Created, 20000, 'Cash')";
            var p = cmd.CreateParameter(); p.ParameterName = "@Created";
            p.Value = fromUtc.AddHours(1).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            cmd.Parameters.Add(p);
            await cmd.ExecuteNonQueryAsync();
        }

        var save = await _factory.Services.GetRequiredService<SaveSalesLogHandler>().HandleAsync(
            new SaveSalesLogRequest(null, today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), "Cà phê đen", 1, 20000m, null, "auto"));
        Assert.True(save.IsSuccess);
        var reportService = _factory.Services.GetRequiredService<ISalesReportService>();
        var day = today.ToDateTime(TimeOnly.MinValue);
        var autoReport = await reportService.GetReportAsync(day, day);
        Assert.Equal(0m, autoReport.Summary.SalesLogRevenue);
        Assert.Equal(1, autoReport.Summary.SalesLogExcludedCount);

        var update = await _factory.Services.GetRequiredService<SaveSalesLogHandler>().HandleAsync(
            new SaveSalesLogRequest(save.Value, today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), "Cà phê đen", 1, 20000m, null, "include"));
        Assert.True(update.IsSuccess);
        var incReport = await reportService.GetReportAsync(day, day);
        Assert.Equal(20000m, incReport.Summary.SalesLogRevenue);
        Assert.Equal(1, incReport.Summary.SalesLogCount);

        var handler = _factory.Services.GetRequiredService<SaveSalesLogHandler>();
        var invalid = await handler.HandleAsync(new SaveSalesLogRequest(null, today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), "X", 1, 1000m, null, "bogus"));
        Assert.False(invalid.IsSuccess);
    }
}

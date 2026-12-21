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
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/saleslog")).StatusCode);
        var entryPage = await client.GetStringAsync("/saleslog?tab=entry");
        Assert.Contains("name=\"EditId\"", entryPage);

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
        Assert.Equal(20000m, autoReport.Summary.SalesLogRevenue);
        Assert.Equal(1, autoReport.Summary.SalesLogCount);
        Assert.Equal(0, autoReport.Summary.SalesLogExcludedCount);
        var salesLogPage = await _factory.Services.GetRequiredService<POS.Application.Features.SalesLog.GetSalesLogHandler>()
            .HandleAsync(today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        Assert.True(salesLogPage.IsSuccess);
        Assert.Equal(20000m, salesLogPage.Value!.Summary.PosRevenue);
        Assert.Equal(1, salesLogPage.Value.Summary.PosOrderCount);
        Assert.Equal(40000m, salesLogPage.Value.Summary.CountedRevenue);
        var financeEntries = await _factory.Services.GetRequiredService<IFinanceRepository>().GetFinanceAsync(today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        var manualFinanceIncome = financeEntries.Where(e => !string.Equals(e.EntryKind, "capital", StringComparison.OrdinalIgnoreCase)).Sum(e => e.Income);
        var manualFinanceCapital = financeEntries.Where(e => string.Equals(e.EntryKind, "capital", StringComparison.OrdinalIgnoreCase)).Sum(e => e.Income);
        var manualFinanceExpense = financeEntries.Sum(e => e.Expense);
        Assert.Equal(autoReport.Summary.TotalRevenue + manualFinanceIncome, autoReport.Finance.Income);
        Assert.Equal(manualFinanceCapital, autoReport.Finance.Capital);
        Assert.Equal(manualFinanceExpense, autoReport.Finance.Expense);
        Assert.Equal(autoReport.Finance.Income + manualFinanceCapital - autoReport.Finance.Expense, autoReport.Finance.Balance);

        var update = await _factory.Services.GetRequiredService<SaveSalesLogHandler>().HandleAsync(
            new SaveSalesLogRequest(save.Value, today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), "Cà phê đen", 1, 20000m, null, "exclude"));
        Assert.True(update.IsSuccess);
        var excludedReport = await reportService.GetReportAsync(day, day);
        Assert.Equal(0m, excludedReport.Summary.SalesLogRevenue);
        Assert.Equal(1, excludedReport.Summary.SalesLogExcludedCount);

        var handler = _factory.Services.GetRequiredService<SaveSalesLogHandler>();
        var invalid = await handler.HandleAsync(new SaveSalesLogRequest(null, today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), "X", 1, 1000m, null, "bogus"));
        Assert.False(invalid.IsSuccess);
        var first = await handler.HandleAsync(new SaveSalesLogRequest(null, "2026-12-25", "Cà phê đen đá", 1, 20000m, null, "auto"));
        var second = await handler.HandleAsync(new SaveSalesLogRequest(null, "2026-12-26", "Cà phê sữa đá", 1, 22000m, null, "auto"));
        Assert.True(first.IsSuccess && second.IsSuccess);
        var edited = await handler.HandleAsync(new SaveSalesLogRequest(second.Value, "2026-12-25", "Cà phê đen đá", 3, 20000m, "Sửa trùng ngày/món", "auto"));
        Assert.True(edited.IsSuccess, edited.Error?.Message);
    }
}

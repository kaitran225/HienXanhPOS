using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Abstractions.Persistence;
using POS.Application.Features.Finance;
using Xunit;
namespace POS.IntegrationTests;
public sealed class FinanceDailyViewTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public FinanceDailyViewTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Daily_summary_totals_match_detail_entries_and_sort_by_date_or_total()
    {
        using var client = AuthTestHelper.CreateNoRedirect(_factory);
        var save = _factory.Services.GetRequiredService<SaveFinanceHandler>();
        foreach (var (date, name, income, expense) in new[]
        {
            ("2032-03-01", "Daily Income D1", 20000m, 0m),
            ("2032-03-01", "Daily Income D2", 10000m, 0m),
            ("2032-02-01", "Daily Income E", 5000m, 0m),
            ("2032-01-05", "Daily Income F", 25000m, 0m),
            ("2032-03-02", "Daily Expense D1", 0m, 9000m),
            ("2032-03-02", "Daily Expense D2", 0m, 1000m),
            ("2032-02-10", "Daily Expense E", 0m, 12000m),
            ("2032-01-05", "Daily Expense F", 0m, 5000m)
        })
        {
            var result = await save.HandleAsync(new SaveFinanceRequest(null, date, name, income, expense, null, "normal", "other"));
            Assert.True(result.IsSuccess, result.Error?.Message);
        }
        const string range = "tab=list&from=2032-01-01&to=2032-12-31";
        var financeRepo = _factory.Services.GetRequiredService<IFinanceRepository>();
        var financeEntries = await financeRepo.GetFinanceAsync("2032-01-01", "2032-12-31");
        var expectedIncome = financeEntries.Sum(e => e.Income);
        var expectedExpense = financeEntries.Sum(e => e.Expense);

        var incomeDaily = await Get(client, $"/finance?{range}&view=income&mode=daily&incomeSort=date_desc");
        var incomeDays = DailyRows(incomeDaily, "income");
        Assert.Equal(new[] { "2032-03-01", "2032-02-01", "2032-01-05" }, incomeDays.Select(d => d.Date));
        Assert.Equal(30000m, incomeDays[0].Total);
        Assert.Equal(2, incomeDays[0].Count);
        Assert.Equal(expectedIncome, incomeDays.Sum(d => d.Total));
        Assert.Contains("Khoản thu theo ngày (3 ngày)", incomeDaily);
        Assert.Contains("Thu <span class=\"finance-view-count\">4</span>", incomeDaily);
        Assert.DoesNotContain("data-finance-panel=\"income\" hidden", incomeDaily);
        Assert.Contains("data-finance-panel=\"expense\" hidden", incomeDaily);
        Assert.DoesNotContain("Diễn giải A–Z", incomeDaily);
        Assert.Contains("mode=detail", incomeDaily);
        Assert.Contains("from=2032-03-01&to=2032-03-01", incomeDaily);
        Assert.Contains("mode=daily", incomeDaily);

        var incomeDetail = await Get(client, $"/finance?{range}&view=income&mode=detail&incomeSort=amount_desc");
        var detailAmounts = DetailAmounts(incomeDetail, "income");
        Assert.Equal(new[] { 25000m, 20000m, 10000m, 5000m }, detailAmounts);
        Assert.Equal(incomeDays.Sum(d => d.Total), detailAmounts.Sum());
        Assert.Equal(incomeDays.Sum(d => d.Count), detailAmounts.Count);

        Assert.Equal(new[] { "2032-01-05", "2032-02-01", "2032-03-01" },
            DailyRows(await Get(client, $"/finance?{range}&view=income&mode=daily&incomeSort=date_asc"), "income").Select(d => d.Date));
        Assert.Equal(new[] { "2032-03-01", "2032-01-05", "2032-02-01" },
            DailyRows(await Get(client, $"/finance?{range}&view=income&mode=daily&incomeSort=amount_desc"), "income").Select(d => d.Date));
        Assert.Equal(new[] { "2032-02-01", "2032-01-05", "2032-03-01" },
            DailyRows(await Get(client, $"/finance?{range}&view=income&mode=daily&incomeSort=amount_asc"), "income").Select(d => d.Date));

        var expenseDaily = await Get(client, $"/finance?{range}&view=expense&mode=daily&expenseSort=amount_desc");
        var expenseDays = DailyRows(expenseDaily, "expense");
        Assert.Equal(new[] { "2032-02-10", "2032-03-02", "2032-01-05" }, expenseDays.Select(d => d.Date));
        Assert.Equal(new[] { 12000m, 10000m, 5000m }, expenseDays.Select(d => d.Total));
        Assert.Equal(2, expenseDays[1].Count);
        Assert.Equal(expectedExpense, expenseDays.Sum(d => d.Total));
        Assert.Contains("Khoản chi theo ngày (3 ngày)", expenseDaily);
        Assert.Contains("Chi <span class=\"finance-view-count\">4</span>", expenseDaily);
        Assert.Contains("data-finance-panel=\"income\" hidden", expenseDaily);
        Assert.DoesNotContain("data-finance-panel=\"expense\" hidden", expenseDaily);

        var expenseDetail = await Get(client, $"/finance?{range}&view=expense&mode=detail&expenseSort=amount_desc");
        var expenseDetailAmounts = DetailAmounts(expenseDetail, "expense");
        Assert.Equal(new[] { 12000m, 9000m, 5000m, 1000m }, expenseDetailAmounts);
        Assert.Equal(expenseDays.Sum(d => d.Total), expenseDetailAmounts.Sum());
        Assert.Equal(expenseDays.Sum(d => d.Count), expenseDetailAmounts.Count);
        Assert.Equal(new[] { "2032-03-02", "2032-02-10", "2032-01-05" },
            DailyRows(await Get(client, $"/finance?{range}&view=expense&mode=daily&expenseSort=date_desc"), "expense").Select(d => d.Date));
    }

    private static async Task<string> Get(HttpClient client, string url) =>
        System.Net.WebUtility.HtmlDecode(await client.GetStringAsync(url));

    private static List<(string Date, decimal Total, int Count)> DailyRows(string html, string kind)
    {
        var rows = new List<(string, decimal, int)>();
        foreach (Match match in Regex.Matches(html, $"data-finance-daily=\"{kind}\" data-date=\"([^\"]+)\" data-count=\"(\\d+)\" data-total=\"([^\"]+)\""))
            rows.Add((match.Groups[1].Value, decimal.Parse(match.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture), int.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture)));
        return rows;
    }

    private static List<decimal> DetailAmounts(string html, string kind)
    {
        var amounts = new List<decimal>();
        foreach (Match match in Regex.Matches(html, $"data-finance-entry=\"{kind}\" data-amount=\"([^\"]+)\""))
            amounts.Add(decimal.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
        return amounts;
    }
}

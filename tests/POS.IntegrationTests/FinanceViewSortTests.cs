using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Features.Finance;
using Xunit;
namespace POS.IntegrationTests;
public sealed class FinanceViewSortTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public FinanceViewSortTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Finance_has_dedicated_thu_and_chi_views_with_sort()
    {
        using var client = AuthTestHelper.CreateNoRedirect(_factory);
        var save = _factory.Services.GetRequiredService<SaveFinanceHandler>();
        foreach (var (date, name, income, expense) in new[]
        {
            ("2031-03-01", "Income C", 20000m, 0m),
            ("2031-01-01", "Income A", 10000m, 0m),
            ("2031-02-01", "Income B", 30000m, 0m),
            ("2031-02-02", "Expense F", 0m, 9000m),
            ("2031-03-02", "Expense E", 0m, 15000m),
            ("2031-01-02", "Expense D", 0m, 5000m)
        })
        {
            var result = await save.HandleAsync(new SaveFinanceRequest(null, date, name, income, expense, null, "normal", "other"));
            Assert.True(result.IsSuccess, result.Error?.Message);
        }
        const string range = "tab=list&from=2031-01-01&to=2031-12-31";
        var defaultHtml = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync($"/finance?{range}"));
        Assert.DoesNotContain("hidden", PanelAttrs(defaultHtml, "income"));
        Assert.Contains("hidden", PanelAttrs(defaultHtml, "expense"));
        Assert.Contains("finance-view-tab", defaultHtml);
        Assert.Contains("view=expense", defaultHtml);
        Assert.Contains("incomeSort=date_desc", defaultHtml);
        AssertOrder(defaultHtml, "Income C", "Income B", "Income A");

        var incomeAmountDesc = await client.GetStringAsync($"/finance?{range}&view=income&incomeSort=amount_desc");
        AssertOrder(incomeAmountDesc, "Income B", "Income C", "Income A");
        Assert.Contains("name=\"incomeSort\"", incomeAmountDesc);
        Assert.Contains("value=\"amount_desc\" selected=\"selected\"", incomeAmountDesc);
        Assert.DoesNotContain("hidden", PanelAttrs(incomeAmountDesc, "income"));
        Assert.Contains("hidden", PanelAttrs(incomeAmountDesc, "expense"));

        var incomeAmountAsc = await client.GetStringAsync($"/finance?{range}&view=income&incomeSort=amount_asc");
        AssertOrder(incomeAmountAsc, "Income A", "Income C", "Income B");

        var incomeDateAsc = await client.GetStringAsync($"/finance?{range}&view=income&incomeSort=date_asc");
        AssertOrder(incomeDateAsc, "Income A", "Income B", "Income C");

        var incomeName = await client.GetStringAsync($"/finance?{range}&view=income&incomeSort=name_asc");
        AssertOrder(incomeName, "Income A", "Income B", "Income C");

        var expenseAmountDesc = await client.GetStringAsync($"/finance?{range}&view=expense&expenseSort=amount_desc&incomeSort=amount_asc");
        Assert.Contains("hidden", PanelAttrs(expenseAmountDesc, "income"));
        Assert.DoesNotContain("hidden", PanelAttrs(expenseAmountDesc, "expense"));
        AssertOrder(expenseAmountDesc, "Expense E", "Expense F", "Expense D");
        Assert.Contains("name=\"expenseSort\"", expenseAmountDesc);
        Assert.Contains("name=\"incomeSort\" value=\"amount_asc\"", expenseAmountDesc);
        Assert.Contains("value=\"amount_desc\" selected=\"selected\"", expenseAmountDesc);

        var expenseAmountAsc = await client.GetStringAsync($"/finance?{range}&view=expense&expenseSort=amount_asc");
        AssertOrder(expenseAmountAsc, "Expense D", "Expense F", "Expense E");
    }

    private static string PanelAttrs(string html, string panel)
    {
        var match = Regex.Match(html, $"data-finance-panel=\"{panel}\"([^>]*)>");
        Assert.True(match.Success, $"missing panel {panel}");
        return match.Groups[1].Value;
    }

    private static void AssertOrder(string html, params string[] ordered)
    {
        for (var i = 1; i < ordered.Length; i++)
        {
            var prev = html.IndexOf(ordered[i - 1], StringComparison.Ordinal);
            var next = html.IndexOf(ordered[i], StringComparison.Ordinal);
            Assert.True(prev >= 0, $"missing {ordered[i - 1]}");
            Assert.True(next >= 0, $"missing {ordered[i]}");
            Assert.True(prev < next, $"{ordered[i - 1]} should appear before {ordered[i]}");
        }
    }
}

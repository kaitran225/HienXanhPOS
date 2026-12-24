using System.Globalization;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Application.Features.Inventory;
using Xunit;
namespace POS.IntegrationTests;
public sealed class RecurringImportTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public RecurringImportTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Daily_schedule_repeats_last_import_once_per_day_and_stops_when_removed()
    {
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var clock = _factory.Services.GetRequiredService<IBusinessClock>();
        var today = clock.BusinessToday();
        var yesterday = today.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var todayKey = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var saveIngredient = _factory.Services.GetRequiredService<SaveIngredientHandler>();
        var created = await saveIngredient.HandleAsync(new SaveIngredientRequest(
            null, "Recurring Ice Test", "kg", 20m, 1100m, 22000m, yesterday, null, null, PostToFinance: true));
        Assert.True(created.IsSuccess, created.Error?.Message);
        var ingredientRepo = _factory.Services.GetRequiredService<IIngredientRepository>();
        var first = (await ingredientRepo.GetIngredientsAsync(null, null)).Single(e => e.ItemName == "Recurring Ice Test");
        var scheduleResult = await _factory.Services.GetRequiredService<SaveIngredientScheduleHandler>().HandleAsync(first.Id);
        Assert.True(scheduleResult.IsSuccess, scheduleResult.Error?.Message);

        var page = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/inventory/history"));
        Assert.Contains("Cần nhập hôm nay", page);
        Assert.Contains("Đúng như lần trước", page);
        Assert.Contains("Recurring Ice Test", page);

        var saved = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory/history?handler=SaveDueImports", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(saved.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"save due {(int)saved.StatusCode}");
        var rows = (await ingredientRepo.GetIngredientsAsync(null, null)).Where(e => e.ItemName == "Recurring Ice Test").OrderBy(e => e.Id).ToList();
        Assert.Equal(2, rows.Count);
        var repeated = rows.Last();
        Assert.Equal(todayKey, repeated.PurchaseDate);
        Assert.Equal(20m, repeated.Quantity);
        Assert.Equal("kg", repeated.Unit);
        Assert.Equal(1100m, repeated.UnitPrice);
        Assert.Equal(22000m, repeated.TotalPrice);
        var finance = _factory.Services.GetRequiredService<IFinanceRepository>();
        Assert.NotNull(await finance.GetFinanceByIngredientEntryIdAsync(repeated.Id));
        var schedules = _factory.Services.GetRequiredService<IIngredientScheduleRepository>();
        var schedule = await schedules.GetByIngredientIdAsync(first.IngredientId!.Value);
        Assert.NotNull(schedule);
        Assert.Equal(todayKey, schedule!.LastRunDate);

        var secondSave = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory/history?handler=SaveDueImports", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(secondSave.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"second save due {(int)secondSave.StatusCode}");
        Assert.Equal(2, (await ingredientRepo.GetIngredientsAsync(null, null)).Count(e => e.ItemName == "Recurring Ice Test"));
        var after = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/inventory/history"));
        Assert.Contains("Hôm nay đã lưu đủ", after);
        Assert.DoesNotContain("Cần nhập hôm nay", after);

        var removed = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, $"/inventory/history?handler=DeleteSchedule&ingredientId={first.IngredientId.Value}", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(removed.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.OK, $"remove schedule {(int)removed.StatusCode}");
        Assert.Null(await schedules.GetByIngredientIdAsync(first.IngredientId.Value));
    }
}

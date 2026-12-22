using System.Net;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Abstractions.Persistence;
using POS.Application.Features.Finance;
using POS.Core.Models;
using Xunit;
namespace POS.IntegrationTests;
public sealed class InventoryFinanceLinkTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public InventoryFinanceLinkTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Inventory_import_posts_and_syncs_linked_finance_expense()
    {
        using var client = AuthTestHelper.CreateNoRedirect(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var imports = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/inventory?tab=imports"));
        Assert.Contains("name=\"PostToFinance\"", imports);
        Assert.Contains("Ghi vào Thu chi", imports);
        var bulk = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/inventory?tab=bulk"));
        Assert.Contains("name=\"BulkPostToFinance\"", bulk);

        var save = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["ItemName"] = "Finance Link Coffee", ["Unit"] = "kg", ["Quantity"] = "2", ["UnitPrice"] = "100000",
            ["TotalPrice"] = "200000", ["PurchaseDate"] = "2026-12-21", ["Supplier"] = "NCC A", ["Note"] = "test note",
            ["PostToFinance"] = "true", ["__RequestVerificationToken"] = token
        }));
        Assert.True(save.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther, $"save {(int)save.StatusCode}");
        var ingredients = _factory.Services.GetRequiredService<IIngredientRepository>();
        var finance = _factory.Services.GetRequiredService<IFinanceRepository>();
        var entry = (await ingredients.GetIngredientsAsync(null, null)).First(e => e.ItemName == "Finance Link Coffee");
        var linked = await finance.GetFinanceByIngredientEntryIdAsync(entry.Id);
        Assert.NotNull(linked);
        Assert.Equal("2026-12-21", linked!.EntryDate);
        Assert.Equal(200000m, linked.Expense);
        Assert.Equal(0m, linked.Income);
        Assert.Equal("ingredient", linked.ExpenseKind);
        Assert.Contains("Nhập nguyên liệu: Finance Link Coffee", linked.Description);
        Assert.Contains("NCC A", linked.Note);
        var financeId = linked.Id;

        var financeHtml = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/finance"));
        Assert.Contains("Từ kho", financeHtml);
        Assert.Contains($"/inventory?tab=imports&editId={entry.Id}", financeHtml);
        Assert.DoesNotContain($"/finance?tab=entry&type=expense&editId={financeId}", financeHtml);
        var linkedEdit = await client.GetAsync($"/finance?tab=entry&type=expense&editId={financeId}");
        Assert.Equal(HttpStatusCode.OK, linkedEdit.StatusCode);

        var saveHandler = _factory.Services.GetRequiredService<SaveFinanceHandler>();
        var blockedEdit = await saveHandler.HandleAsync(new SaveFinanceRequest(financeId, "2026-12-21", "Hack", 0m, 1m, null, "normal", "other"));
        Assert.False(blockedEdit.IsSuccess);
        Assert.Equal("linked_inventory", blockedEdit.Error!.Code);
        var blockedDelete = await _factory.Services.GetRequiredService<DeleteFinanceHandler>().HandleAsync(financeId);
        Assert.False(blockedDelete.IsSuccess);
        Assert.Equal("linked_inventory", blockedDelete.Error!.Code);

        var update = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["EditId"] = entry.Id.ToString(), ["ItemName"] = "Finance Link Coffee", ["Unit"] = "kg", ["Quantity"] = "3",
            ["RemainingQty"] = "3", ["UnitPrice"] = "120000", ["TotalPrice"] = "360000", ["PurchaseDate"] = "2026-12-22",
            ["Supplier"] = "NCC B", ["PostToFinance"] = "true", ["__RequestVerificationToken"] = token
        }));
        Assert.True(update.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther, $"update {(int)update.StatusCode}");
        var updatedFinance = await finance.GetFinanceByIngredientEntryIdAsync(entry.Id);
        Assert.NotNull(updatedFinance);
        Assert.Equal(financeId, updatedFinance!.Id);
        Assert.Equal("2026-12-22", updatedFinance.EntryDate);
        Assert.Equal(360000m, updatedFinance.Expense);
        Assert.Contains("Finance Link Coffee (3 kg)", updatedFinance.Description);
        Assert.Contains("NCC B", updatedFinance.Note);
        Assert.Single((await finance.GetFinanceAsync(null, null)).Where(e => e.IngredientEntryId == entry.Id));

        var delete = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, $"/inventory?handler=Delete&id={entry.Id}", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(delete.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther, $"delete {(int)delete.StatusCode}");
        Assert.Null(await finance.GetFinanceByIngredientEntryIdAsync(entry.Id));
    }

    [Fact]
    public async Task Inventory_import_can_skip_finance_and_open_split_does_not_duplicate()
    {
        using var client = AuthTestHelper.CreateNoRedirect(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var finance = _factory.Services.GetRequiredService<IFinanceRepository>();
        var ingredients = _factory.Services.GetRequiredService<IIngredientRepository>();
        var skip = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["ItemName"] = "No Finance Ingredient", ["Unit"] = "g", ["Quantity"] = "10", ["UnitPrice"] = "1000",
            ["TotalPrice"] = "10000", ["PurchaseDate"] = "2026-12-21", ["PostToFinance"] = "false", ["__RequestVerificationToken"] = token
        }));
        Assert.True(skip.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther, $"skip {(int)skip.StatusCode}");
        var skipped = (await ingredients.GetIngredientsAsync(null, null)).First(e => e.ItemName == "No Finance Ingredient");
        Assert.Null(await finance.GetFinanceByIngredientEntryIdAsync(skipped.Id));

        var save = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["ItemName"] = "Opened Finance Milk", ["Unit"] = "l", ["Quantity"] = "4", ["UnitPrice"] = "10000",
            ["TotalPrice"] = "40000", ["PurchaseDate"] = "2026-12-21", ["PostToFinance"] = "true", ["__RequestVerificationToken"] = token
        }));
        Assert.True(save.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther, $"save {(int)save.StatusCode}");
        var batch = (await ingredients.GetIngredientsAsync(null, null)).First(e => e.ItemName == "Opened Finance Milk");
        var linked = await finance.GetFinanceByIngredientEntryIdAsync(batch.Id);
        Assert.NotNull(linked);
        Assert.Equal(40000m, linked!.Expense);
        var financeCountBefore = (await finance.GetFinanceAsync(null, null)).Count;

        var open = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Open", new Dictionary<string, string>
        {
            ["id"] = batch.Id.ToString(), ["openQty"] = "1", ["openedDate"] = "2026-12-21", ["openedShelfLifeDays"] = "7",
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(open.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther, $"open {(int)open.StatusCode}");
        var rows = (await ingredients.GetIngredientsAsync(null, null)).Where(e => e.ItemName == "Opened Finance Milk").ToList();
        Assert.Equal(2, rows.Count);
        var opened = rows.Single(r => !string.IsNullOrWhiteSpace(r.OpenedDate));
        Assert.Null(await finance.GetFinanceByIngredientEntryIdAsync(opened.Id));
        var afterOpen = await finance.GetFinanceByIngredientEntryIdAsync(batch.Id);
        Assert.NotNull(afterOpen);
        Assert.Equal(40000m, afterOpen!.Expense);
        Assert.Equal(financeCountBefore, (await finance.GetFinanceAsync(null, null)).Count);

        var editSplit = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=Save", new Dictionary<string, string>
        {
            ["EditId"] = opened.Id.ToString(), ["ItemName"] = "Opened Finance Milk", ["Unit"] = "l", ["Quantity"] = "1",
            ["RemainingQty"] = "0", ["UnitPrice"] = "10000", ["TotalPrice"] = "10000", ["PurchaseDate"] = "2026-12-21",
            ["OpenedDate"] = "2026-12-21", ["PostToFinance"] = "false", ["__RequestVerificationToken"] = token
        }));
        Assert.True(editSplit.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther, $"split edit {(int)editSplit.StatusCode}");
        Assert.Equal(40000m, (await finance.GetFinanceByIngredientEntryIdAsync(batch.Id))!.Expense);
        Assert.Equal(financeCountBefore, (await finance.GetFinanceAsync(null, null)).Count);
    }

    [Fact]
    public async Task Bulk_import_posts_linked_expenses_and_manual_duplicate_is_blocked()
    {
        using var client = AuthTestHelper.CreateNoRedirect(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var bulk = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=BulkImport", new Dictionary<string, string>
        {
            ["BulkPurchaseDate"] = "2026-12-23", ["BulkSupplier"] = "Bulk Finance Supplier", ["BulkPostToFinance"] = "true",
            ["BulkRows[0].ItemName"] = "Bulk Finance Coffee", ["BulkRows[0].Unit"] = "kg", ["BulkRows[0].Quantity"] = "2",
            ["BulkRows[0].UnitPrice"] = "100000", ["BulkRows[0].TotalPrice"] = "200000",
            ["BulkRows[1].ItemName"] = "Bulk Finance Milk", ["BulkRows[1].Unit"] = "l", ["BulkRows[1].Quantity"] = "3",
            ["BulkRows[1].UnitPrice"] = "22000", ["BulkRows[1].TotalPrice"] = "66000",
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(bulk.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther, $"bulk {(int)bulk.StatusCode}");
        var ingredients = _factory.Services.GetRequiredService<IIngredientRepository>();
        var finance = _factory.Services.GetRequiredService<IFinanceRepository>();
        var rows = (await ingredients.GetIngredientsAsync(null, null)).Where(e => e.ItemName is "Bulk Finance Coffee" or "Bulk Finance Milk").ToList();
        Assert.Equal(2, rows.Count);
        foreach (var row in rows)
        {
            var linked = await finance.GetFinanceByIngredientEntryIdAsync(row.Id);
            Assert.NotNull(linked);
            Assert.Equal(row.TotalPrice, linked!.Expense);
            Assert.Equal("2026-12-23", linked.EntryDate);
            Assert.Equal("ingredient", linked.ExpenseKind);
        }

        var manual = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/finance?handler=Save", new Dictionary<string, string>
        {
            ["EntryDate"] = "2026-12-23", ["Description"] = "Manual duplicate ingredient", ["EntryType"] = "expense",
            ["Amount"] = "66000", ["ExpenseKind"] = "other", ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, manual.StatusCode);
        var entryPage = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/finance?tab=entry&type=expense"));
        Assert.Contains("đã được ghi tự động", entryPage);
        Assert.DoesNotContain((await finance.GetFinanceAsync(null, null)), e => e.Description == "Manual duplicate ingredient");
    }
}

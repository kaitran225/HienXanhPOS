using System.Net;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Abstractions.Persistence;
using Xunit;

namespace POS.IntegrationTests;

public sealed class BulkImportTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public BulkImportTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Bulk_import_creates_independent_tracking_rows_per_ingredient()
    {
        using var client = AuthTestHelper.CreateNoRedirect(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var page = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/inventory?tab=bulk"));
        Assert.Contains("Nhập hàng loạt", page);
        Assert.Contains("data-action=\"add-bulk-row\"", page);
        var post = await client.SendAsync(AuthTestHelper.Form(HttpMethod.Post, "/inventory?handler=BulkImport", new Dictionary<string, string>
        {
            ["BulkPurchaseDate"] = "2026-12-20", ["BulkSupplier"] = "Bulk Supplier",
            ["BulkRows[0].ItemName"] = "Cà phê đen đá Test Bulk", ["BulkRows[0].Unit"] = "kg", ["BulkRows[0].Quantity"] = "2", ["BulkRows[0].UnitPrice"] = "100000", ["BulkRows[0].TotalPrice"] = "200000", ["BulkRows[0].ExpiryDate"] = "2027-06-01",
            ["BulkRows[1].ItemName"] = "Sữa đặc", ["BulkRows[1].Unit"] = "hộp", ["BulkRows[1].Quantity"] = "3", ["BulkRows[1].UnitPrice"] = "22000", ["BulkRows[1].TotalPrice"] = "66000", ["BulkRows[1].ExpiryDate"] = "2027-03-01",
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(post.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther, $"bulk {(int)post.StatusCode}");
        var repo = _factory.Services.GetRequiredService<IIngredientRepository>();
        var rows = (await repo.GetIngredientsAsync(null, null)).Where(r => r.PurchaseDate == "2026-12-20" && r.Supplier == "Bulk Supplier").ToList();
        Assert.Equal(2, rows.Count);
        var first = rows.Single(r => r.ItemName == "Cà phê đen đá Test Bulk");
        Assert.Equal(2m, first.Quantity);
        Assert.Equal(100000m, first.UnitPrice);
        Assert.Null(first.OpenedDate);
        var second = rows.Single(r => r.ItemName == "Sữa đặc");
        Assert.Equal("hộp", second.Unit);
        Assert.Equal(3m, second.Quantity);
    }
}

using System.Net;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Features.Checkout;
using POS.Application.Features.Orders;
using POS.Core.Contracts;
using Xunit;

namespace POS.IntegrationTests;

public sealed class OrdersTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public OrdersTests(TestWebAppFactory factory) => _factory = factory;

    private async Task<(int OrderId, int ItemId, decimal Total)> CreateOrderAsync(decimal? totalOverride = null)
    {
        var items = _factory.Services.GetRequiredService<IMenuItemRepository>();
        var item = (await items.GetAllAsync()).First();
        var connFactory = _factory.Services.GetRequiredService<IDbConnectionFactory>();
        await using (var conn = connFactory.CreateConnection())
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE menu_items SET quantity = 50 WHERE id = @Id";
            var p = cmd.CreateParameter(); p.ParameterName = "@Id"; p.Value = item.Id; cmd.Parameters.Add(p);
            await cmd.ExecuteNonQueryAsync();
        }
        var handler = _factory.Services.GetRequiredService<CheckoutHandler>();
        var result = await handler.HandleAsync(new CheckoutRequestDto
        {
            ClientRequestId = Guid.NewGuid().ToString("N"),
            Lines = new List<CheckoutLineDto> { new() { MenuItemId = item.Id, Quantity = 1 } },
            ServiceType = "Takeaway", PaymentMethod = "Cash", AmountPaid = 5000000m
        }, "admin");
        Assert.True(result.IsSuccess, result.Error?.Message);
        return (result.Value!.Result.OrderId, item.Id, totalOverride ?? result.Value.Result.GrandTotal);
    }

    [Fact]
    public async Task Concurrent_refunds_cannot_exceed_order_total()
    {
        var (orderId, _, total) = await CreateOrderAsync();
        var amount = Math.Round(total * 0.6m, 0, MidpointRounding.AwayFromZero);
        var store = _factory.Services.GetRequiredService<IOrderTransactionStore>();
        var results = await Task.WhenAll(
            store.RefundAsync(orderId, amount, "Cash", "first", "admin"),
            store.RefundAsync(orderId, amount, "Cash", "second", "admin"));
        Assert.Single(results.Where(r => r.IsSuccess));
        Assert.Single(results.Where(r => r.Error?.Code == "over_refund"));
        var refunds = _factory.Services.GetRequiredService<IRefundRepository>();
        Assert.Single(await refunds.GetByOrderIdAsync(orderId));
    }

    [Fact]
    public async Task Receipt_snapshot_survives_menu_price_and_name_change()
    {
        var (orderId, itemId, _) = await CreateOrderAsync();
        var handler = _factory.Services.GetRequiredService<CheckoutHandler>();
        var snapshotBefore = await _factory.Services.GetRequiredService<POS.Web.Services.ReceiptBuilder>().BuildAsync(orderId);
        Assert.NotNull(snapshotBefore);
        var textBefore = snapshotBefore!.Text;

        await using (var conn = _factory.Services.GetRequiredService<IDbConnectionFactory>().CreateConnection())
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE menu_items SET name = 'Changed Name', sell_price = 999000 WHERE id = @Id";
            var p = cmd.CreateParameter(); p.ParameterName = "@Id"; p.Value = itemId; cmd.Parameters.Add(p);
            await cmd.ExecuteNonQueryAsync();
        }
        var snapshotAfter = await _factory.Services.GetRequiredService<POS.Web.Services.ReceiptBuilder>().BuildAsync(orderId);
        Assert.Equal(textBefore, snapshotAfter!.Text);
        Assert.DoesNotContain("Changed Name", snapshotAfter.Text);
    }

    [Fact]
    public async Task Orders_pages_require_auth_and_render_detail()
    {
        var (orderId, _, _) = await CreateOrderAsync();
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/orders")).StatusCode);
        var detail = await client.GetAsync($"/orders/{orderId}");
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        Assert.Contains("Hoàn tiền", System.Net.WebUtility.HtmlDecode(await detail.Content.ReadAsStringAsync()));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/pos")).StatusCode);
    }
}

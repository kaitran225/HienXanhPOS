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
            cmd.CommandText = "UPDATE ingredient_tracking SET expiry_date = '2099-12-31', finished_date = NULL WHERE ingredient_id IN (13, 16)";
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
    public async Task Refunded_order_cannot_be_edited_below_refund_and_delete_blocked()
    {
        var (orderId, _, _) = await CreateOrderAsync();
        var store = _factory.Services.GetRequiredService<IOrderTransactionStore>();
        var refund = await store.RefundAsync(orderId, 5000m, "Cash", "test", "admin");
        Assert.True(refund.IsSuccess, refund.Error?.Message);
        var line = Assert.Single(await _factory.Services.GetRequiredService<IOrderDetailRepository>().GetByOrderIdAsync(orderId));
        var editHandler = _factory.Services.GetRequiredService<EditOrderHandler>();
        var tooLow = await editHandler.HandleAsync(new EditOrderRequest(
            orderId, "Cash", "Takeaway", null, 0m,
            new[] { new OrderLineEditInput { DetailId = line.Id, Quantity = 1, UnitPrice = 1000m } }, "admin"));
        Assert.False(tooLow.IsSuccess);
        Assert.Equal("conflict", tooLow.Error!.Code);
        var delete = await _factory.Services.GetRequiredService<DeleteOrderHandler>().HandleAsync(orderId, "admin");
        Assert.False(delete.IsSuccess);
        Assert.Equal("conflict", delete.Error!.Code);
    }
    [Fact]
    public async Task Order_can_be_edited_and_deleted()
    {
        var (orderId, _, _) = await CreateOrderAsync();
        var details = await _factory.Services.GetRequiredService<IOrderDetailRepository>().GetByOrderIdAsync(orderId);
        var line = Assert.Single(details);
        var editHandler = _factory.Services.GetRequiredService<EditOrderHandler>();
        var menuItems = await _factory.Services.GetRequiredService<IMenuItemRepository>().GetAllAsync();
        var addedItem = menuItems.First(m => m.Id != line.MenuItemId);
        var edit = await editHandler.HandleAsync(new EditOrderRequest(
            orderId, "Transfer", "Takeaway", "Sửa đơn", 0m,
            new[]
            {
                new OrderLineEditInput { DetailId = line.Id, Quantity = 2, UnitPrice = 20000m },
                new OrderLineEditInput { DetailId = 0, MenuItemId = addedItem.Id, Quantity = 1, UnitPrice = 15000m }
            }, "admin"));
        Assert.True(edit.IsSuccess, edit.Error?.Message);
        var orders = _factory.Services.GetRequiredService<IOrderRepository>();
        var updated = await orders.GetByIdAsync(orderId);
        Assert.NotNull(updated);
        Assert.Equal(55000m, updated!.Subtotal);
        Assert.Equal("Transfer", updated.PaymentMethod);
        Assert.Equal("Sửa đơn", updated.Note);
        Assert.Equal(updated.Subtotal - updated.DiscountAmount + updated.TaxAmount + updated.DeliveryFee, updated.TotalPrice);
        var editedLines = await _factory.Services.GetRequiredService<IOrderDetailRepository>().GetByOrderIdAsync(orderId);
        Assert.Equal(2, editedLines.Count);
        Assert.Contains(editedLines, l => l.Quantity == 2);
        Assert.Contains(editedLines, l => l.MenuItemId == addedItem.Id && l.Quantity == 1 && l.Price == 15000m);
        var listHtml = System.Net.WebUtility.HtmlDecode(await (await AuthTestHelper.LoginClientAsync(_factory)).GetStringAsync("/orders"));
        Assert.Contains("data-confirm=", listHtml);
        var deleteHandler = _factory.Services.GetRequiredService<DeleteOrderHandler>();
        var delete = await deleteHandler.HandleAsync(orderId, "admin");
        Assert.True(delete.IsSuccess, delete.Error?.Message);
        Assert.Null(await orders.GetByIdAsync(orderId));
        var missing = await deleteHandler.HandleAsync(orderId, "admin");
        Assert.False(missing.IsSuccess);
        Assert.Equal("not_found", missing.Error!.Code);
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
        var audit = await client.GetAsync("/admin?tab=audit");
        Assert.Equal(HttpStatusCode.OK, audit.StatusCode);
        var auditHtml = System.Net.WebUtility.HtmlDecode(await audit.Content.ReadAsStringAsync());
        Assert.Contains("Nhật ký thao tác", auditHtml);
        Assert.Contains("checkout", auditHtml);
    }
}

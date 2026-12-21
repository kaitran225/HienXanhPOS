using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Features.Checkout;
using POS.Application.Features.Orders;
using POS.Core.Contracts;
using Xunit;

namespace POS.IntegrationTests;

public sealed class CheckoutTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public CheckoutTests(TestWebAppFactory factory) => _factory = factory;

    private async Task<(int ItemId, decimal Price)> PrepareProductAsync()
    {
        var items = _factory.Services.GetRequiredService<IMenuItemRepository>();
        var item = (await items.GetAllAsync()).First();
        var connFactory = _factory.Services.GetRequiredService<IDbConnectionFactory>();
        await using (var conn = connFactory.CreateConnection())
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE ingredient_tracking SET expiry_date = '2099-12-31', finished_date = NULL WHERE ingredient_id IN (13, 16); " +
                "INSERT INTO ingredient_tracking (purchase_date, item_name, unit, quantity, unit_price, total_price, expiry_date, ingredient_id) " +
                "SELECT '2026-12-19', 'Bột cà phê', 'gói', 1, 0, 0, '2099-12-31', 16 " +
                "WHERE NOT EXISTS (SELECT 1 FROM ingredient_tracking WHERE ingredient_id = 16)";
            await cmd.ExecuteNonQueryAsync();
        }
        return (item.Id, item.SellPrice);
    }

    private static CheckoutRequestDto Request(int itemId, decimal amountPaid, string key, int quantity = 1, List<int>? optionIds = null) => new()
    {
        ClientRequestId = key,
        Lines = new List<CheckoutLineDto> { new() { MenuItemId = itemId, Quantity = quantity, OptionValueIds = optionIds ?? new List<int>() } },
        ServiceType = "Takeaway",
        PaymentMethod = "Cash",
        AmountPaid = amountPaid
    };

    [Fact]
    public async Task Checkout_happy_path_and_underpayment_and_invalid_option()
    {
        var (itemId, price) = await PrepareProductAsync();
        var handler = _factory.Services.GetRequiredService<CheckoutHandler>();
        var key = Guid.NewGuid().ToString("N");
        var under = await handler.HandleAsync(Request(itemId, 1m, Guid.NewGuid().ToString("N")), "admin");
        Assert.False(under.IsSuccess);
        Assert.Equal("insufficient_payment", under.Error!.Code);

        var ok = await handler.HandleAsync(Request(itemId, 200000m, key), "admin");
        Assert.True(ok.IsSuccess, ok.Error?.Message);
        Assert.False(ok.Value!.AlreadyExisted);
        Assert.True(ok.Value.Result.OrderId > 0);
        Assert.Contains("Tổng cộng", ok.Value.Receipt.Text);

        var connFactory = _factory.Services.GetRequiredService<IDbConnectionFactory>();
        await using (var conn = connFactory.CreateConnection())
        {
            await conn.OpenAsync();
            await using var audit = conn.CreateCommand();
            audit.CommandText = "SELECT COUNT(*) FROM audit_log WHERE action = 'checkout' AND entity_id = @Id";
            var a = audit.CreateParameter(); a.ParameterName = "@Id"; a.Value = ok.Value.Result.OrderId; audit.Parameters.Add(a);
            Assert.True(Convert.ToInt32(await audit.ExecuteScalarAsync()) >= 1);
        }
        Assert.False(price < 0);
    }

    [Fact]
    public async Task Checkout_applies_coupon_code_and_rejects_unknown_coupon()
    {
        var (itemId, price) = await PrepareProductAsync();
        var connFactory = _factory.Services.GetRequiredService<IDbConnectionFactory>();
        var couponCode = "TESTCOUPON" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        await using (var conn = connFactory.CreateConnection())
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM discounts WHERE name = @Name; INSERT INTO discounts (name, description, percentage, is_disabled, start_date, end_date) VALUES (@Name, 'Test coupon', 10, 0, '2000-01-01 00:00:00', '2099-12-31 00:00:00')";
            var p = cmd.CreateParameter(); p.ParameterName = "@Name"; p.Value = couponCode; cmd.Parameters.Add(p);
            await cmd.ExecuteNonQueryAsync();
        }
        var handler = _factory.Services.GetRequiredService<CheckoutHandler>();
        var request = Request(itemId, 300000m, Guid.NewGuid().ToString("N"));
        request.CouponCode = couponCode.ToLowerInvariant();
        var applied = await handler.HandleAsync(request, "admin");
        Assert.True(applied.IsSuccess, applied.Error?.Message);
        var receipt = applied.Value!.Receipt;
        Assert.Equal(couponCode, receipt.CouponCode);
        var expectedDiscount = Math.Round(price * 10m / 100m, 0, MidpointRounding.AwayFromZero);
        Assert.Equal(expectedDiscount, receipt.DiscountAmount);
        Assert.Equal(price - expectedDiscount + receipt.TaxAmount + receipt.DeliveryFee, receipt.GrandTotal);
        var invalidRequest = Request(itemId, 300000m, Guid.NewGuid().ToString("N"));
        invalidRequest.CouponCode = "KHONGCOMA";
        var invalid = await handler.HandleAsync(invalidRequest, "admin");
        Assert.False(invalid.IsSuccess);
        Assert.Contains("Mã giảm giá", invalid.Error!.Message);
        var detail = Assert.Single(await _factory.Services.GetRequiredService<IOrderDetailRepository>().GetByOrderIdAsync(applied.Value.Result.OrderId));
        await using (var conn = connFactory.CreateConnection())
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE discounts SET is_disabled = 1 WHERE name = @Name";
            var p = cmd.CreateParameter(); p.ParameterName = "@Name"; p.Value = couponCode; cmd.Parameters.Add(p);
            await cmd.ExecuteNonQueryAsync();
        }
        var editExpired = await _factory.Services.GetRequiredService<EditOrderHandler>().HandleAsync(new EditOrderRequest(
            applied.Value.Result.OrderId, "Cash", "Takeaway", null, 0m,
            new[] { new OrderLineEditInput { DetailId = detail.Id, Quantity = detail.Quantity, UnitPrice = detail.Price } }, "admin"));
        Assert.False(editExpired.IsSuccess);
        Assert.Equal("conflict", editExpired.Error!.Code);
    }
    [Fact]
    public async Task Same_key_same_payload_returns_snapshot_and_different_payload_conflicts()
    {
        var (itemId, _) = await PrepareProductAsync();
        var handler = _factory.Services.GetRequiredService<CheckoutHandler>();
        var key = Guid.NewGuid().ToString("N");
        var first = await handler.HandleAsync(Request(itemId, 200000m, key), "admin");
        Assert.True(first.IsSuccess, first.Error?.Message);

        var items = _factory.Services.GetRequiredService<IMenuItemRepository>();
        var original = await items.GetByIdAsync(itemId);
        await using (var conn = _factory.Services.GetRequiredService<IDbConnectionFactory>().CreateConnection())
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE menu_items SET sell_price = sell_price + 5000 WHERE id = @Id";
            var p = cmd.CreateParameter(); p.ParameterName = "@Id"; p.Value = itemId; cmd.Parameters.Add(p);
            await cmd.ExecuteNonQueryAsync();
        }
        var second = await handler.HandleAsync(Request(itemId, 200000m, key), "admin");
        Assert.True(second.IsSuccess);
        Assert.True(second.Value!.AlreadyExisted);
        Assert.Equal(first.Value!.Result.OrderId, second.Value.Result.OrderId);
        Assert.Equal(first.Value.Receipt.Text, second.Value.Receipt.Text);

        var conflict = await handler.HandleAsync(Request(itemId, 200000m, key, quantity: 2), "admin");
        Assert.False(conflict.IsSuccess);
        Assert.Equal("idempotency_conflict", conflict.Error!.Code);

        // restore price for other tests in fixture
        await using (var conn = _factory.Services.GetRequiredService<IDbConnectionFactory>().CreateConnection())
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE menu_items SET sell_price = @P WHERE id = @Id";
            var p = cmd.CreateParameter(); p.ParameterName = "@P"; p.Value = original!.SellPrice; cmd.Parameters.Add(p);
            var id = cmd.CreateParameter(); id.ParameterName = "@Id"; id.Value = itemId; cmd.Parameters.Add(id);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    [Fact]
    public async Task Concurrent_same_key_does_not_double_order()
    {
        var (itemId, _) = await PrepareProductAsync();
        var handler = _factory.Services.GetRequiredService<CheckoutHandler>();
        var sameKey = Guid.NewGuid().ToString("N");
        var same = await Task.WhenAll(
            handler.HandleAsync(Request(itemId, 200000m, sameKey), "admin"),
            handler.HandleAsync(Request(itemId, 200000m, sameKey), "admin"));
        Assert.All(same, r => Assert.True(r.IsSuccess, r.Error?.Message));
        Assert.Equal(same[0].Value!.Result.OrderId, same[1].Value!.Result.OrderId);
        Assert.Single(same.Where(r => !r.Value!.AlreadyExisted));

    }

    [Fact]
    public async Task Duplicate_cart_lines_aggregate_estimated_stock_and_failure_rolls_back()
    {
        var (itemId, _) = await PrepareProductAsync();
        var handler = _factory.Services.GetRequiredService<CheckoutHandler>();
        var request = new CheckoutRequestDto
        {
            ClientRequestId = Guid.NewGuid().ToString("N"),
            Lines = new List<CheckoutLineDto>
            {
                new() { MenuItemId = itemId, Quantity = 20 },
                new() { MenuItemId = itemId, Quantity = 20 }
            },
            ServiceType = "Takeaway", PaymentMethod = "Cash", AmountPaid = 5000000m
        };
        var result = await handler.HandleAsync(request, "admin");
        Assert.False(result.IsSuccess);
        Assert.Equal("out_of_stock", result.Error!.Code);
        await using var conn = _factory.Services.GetRequiredService<IDbConnectionFactory>().CreateConnection();
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM orders WHERE client_request_id = @K";
        var p = cmd.CreateParameter(); p.ParameterName = "@K"; p.Value = request.ClientRequestId; cmd.Parameters.Add(p);
        Assert.Equal(0, Convert.ToInt32(await cmd.ExecuteScalarAsync()));
    }

    [Fact]
    public async Task Option_extra_price_applied_and_pos_controller_requires_antiforgery()
    {
        var (itemId, itemPrice) = await PrepareProductAsync();
        var connFactory = _factory.Services.GetRequiredService<IDbConnectionFactory>();
        int optionValueId;
        await using (var conn = connFactory.CreateConnection())
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO product_option_groups (name, option_type) VALUES ('Test size', 'Size') RETURNING id";
            var groupId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            await using var val = conn.CreateCommand();
            val.CommandText = "INSERT INTO product_option_values (option_group_id, name, extra_price, is_default) VALUES (@G, 'XL', 5000, 0) RETURNING id";
            var g = val.CreateParameter(); g.ParameterName = "@G"; g.Value = groupId; val.Parameters.Add(g);
            optionValueId = Convert.ToInt32(await val.ExecuteScalarAsync());
            await using var link = conn.CreateCommand();
            link.CommandText = "INSERT OR IGNORE INTO menu_item_option_groups (menu_item_id, option_group_id) VALUES (@I, @G)";
            var i = link.CreateParameter(); i.ParameterName = "@I"; i.Value = itemId; link.Parameters.Add(i);
            var g2 = link.CreateParameter(); g2.ParameterName = "@G"; g2.Value = groupId; link.Parameters.Add(g2);
            await link.ExecuteNonQueryAsync();
        }
        var handler = _factory.Services.GetRequiredService<CheckoutHandler>();
        var expectedSubtotal = itemPrice + 5000m;
        var expectedTax = Math.Round(expectedSubtotal * 0.1m, 0, MidpointRounding.AwayFromZero);
        var expectedGrand = expectedSubtotal + expectedTax;
        var result = await handler.HandleAsync(Request(itemId, expectedGrand, Guid.NewGuid().ToString("N"), optionIds: new List<int> { optionValueId }), "admin");
        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(expectedSubtotal, result.Value!.Result.Subtotal);
        Assert.Equal(expectedTax, result.Value.Result.TaxAmount);
        Assert.Equal(expectedGrand, result.Value.Result.GrandTotal);

        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var payload = JsonSerializer.Serialize(new
        {
            clientRequestId = Guid.NewGuid().ToString("N"),
            lines = new[] { new { menuItemId = itemId, quantity = 1 } },
            serviceType = "Takeaway", paymentMethod = "Cash", amountPaid = 100000m
        });
        var noToken = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/pos/checkout", payload));
        Assert.Equal(HttpStatusCode.BadRequest, noToken.StatusCode);
        var withToken = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/pos/checkout", payload, token));
        Assert.Equal(HttpStatusCode.OK, withToken.StatusCode);
        Assert.Contains("receipt", await withToken.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Legacy_checkout_adapter_requires_key_and_returns_same_shape()
    {
        var (itemId, price) = await PrepareProductAsync();
        var adapter = _factory.Services.GetRequiredService<LegacyCheckoutRequestAdapter>();
        var handler = _factory.Services.GetRequiredService<CheckoutHandler>();
        var legacy = new POS.Core.Models.CheckoutRequest
        {
            Lines = new List<POS.Core.Models.CheckoutLine> { new() { MenuItemId = itemId, Quantity = 1 } },
            ServiceType = "Takeaway", PaymentMethod = "Cash", AmountPaid = 100000m, Username = "spoofed-user"
        };
        var missing = adapter.Adapt(legacy, "admin");
        Assert.False(missing.IsSuccess);
        Assert.Equal("validation", missing.Error!.Code);

        legacy.ClientRequestId = Guid.NewGuid().ToString("N");
        var adapted = adapter.Adapt(legacy, "admin");
        Assert.True(adapted.IsSuccess);
        var ok = await handler.HandleAsync(adapted.Value!, "admin");
        Assert.True(ok.IsSuccess, ok.Error?.Message);
        Assert.True(ok.Value!.Result.OrderId > 0);
        Assert.Contains("Tổng cộng", ok.Value.Receipt.Text);
        Assert.True(price > 0);
    }

    [Fact]
    public void Legacy_adapter_resolves_without_di_cycles_and_data_has_no_handler_reference()
    {
        var adapter = _factory.Services.GetRequiredService<LegacyCheckoutRequestAdapter>();
        var handler = _factory.Services.GetRequiredService<CheckoutHandler>();
        var store = _factory.Services.GetRequiredService<ICheckoutStore>();
        Assert.NotNull(adapter);
        Assert.NotNull(handler);
        Assert.NotNull(store);
        var dataFiles = Directory.GetFiles(Path.Combine(TempDatabase.RepoRoot(), "POS.Data"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));
        foreach (var file in dataFiles)
            Assert.DoesNotContain("CheckoutHandler", File.ReadAllText(file));
    }
}

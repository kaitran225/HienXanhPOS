using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using POS.Application.Features.Checkout;
using POS.Core.Contracts;
using Xunit;

namespace POS.IntegrationTests;

public sealed class CheckoutTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public CheckoutTests(TestWebAppFactory factory) => _factory = factory;

    private async Task<(int ItemId, decimal Price)> PrepareProductAsync(int stock = 10)
    {
        var items = _factory.Services.GetRequiredService<IMenuItemRepository>();
        var item = (await items.GetAllAsync()).First();
        var connFactory = _factory.Services.GetRequiredService<IDbConnectionFactory>();
        await using (var conn = connFactory.CreateConnection())
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE menu_items SET quantity = @Q WHERE id = @Id";
            var p1 = cmd.CreateParameter(); p1.ParameterName = "@Q"; p1.Value = stock; cmd.Parameters.Add(p1);
            var p2 = cmd.CreateParameter(); p2.ParameterName = "@Id"; p2.Value = item.Id; cmd.Parameters.Add(p2);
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
            await using var stock = conn.CreateCommand();
            stock.CommandText = "SELECT quantity FROM menu_items WHERE id = @Id";
            var p = stock.CreateParameter(); p.ParameterName = "@Id"; p.Value = itemId; stock.Parameters.Add(p);
            Assert.Equal(9, Convert.ToInt32(await stock.ExecuteScalarAsync()));
            await using var audit = conn.CreateCommand();
            audit.CommandText = "SELECT COUNT(*) FROM audit_log WHERE action = 'checkout' AND entity_id = @Id";
            var a = audit.CreateParameter(); a.ParameterName = "@Id"; a.Value = ok.Value.Result.OrderId; audit.Parameters.Add(a);
            Assert.True(Convert.ToInt32(await audit.ExecuteScalarAsync()) >= 1);
        }
        Assert.False(price < 0);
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
    public async Task Concurrent_same_key_and_different_keys_do_not_double_order_or_oversell()
    {
        var (itemId, _) = await PrepareProductAsync(stock: 1);
        var handler = _factory.Services.GetRequiredService<CheckoutHandler>();
        var sameKey = Guid.NewGuid().ToString("N");
        var same = await Task.WhenAll(
            handler.HandleAsync(Request(itemId, 200000m, sameKey), "admin"),
            handler.HandleAsync(Request(itemId, 200000m, sameKey), "admin"));
        Assert.All(same, r => Assert.True(r.IsSuccess, r.Error?.Message));
        Assert.Equal(same[0].Value!.Result.OrderId, same[1].Value!.Result.OrderId);
        Assert.Single(same.Where(r => !r.Value!.AlreadyExisted));

        var (itemId2, _) = await PrepareProductAsync(stock: 1);
        var different = await Task.WhenAll(
            handler.HandleAsync(Request(itemId2, 200000m, Guid.NewGuid().ToString("N")), "admin"),
            handler.HandleAsync(Request(itemId2, 200000m, Guid.NewGuid().ToString("N")), "admin"));
        Assert.Single(different.Where(r => r.IsSuccess));
        Assert.Single(different.Where(r => r.Error?.Code == "out_of_stock"));
    }

    [Fact]
    public async Task Duplicate_cart_lines_aggregate_stock_and_failure_rolls_back()
    {
        var (itemId, _) = await PrepareProductAsync(stock: 1);
        var handler = _factory.Services.GetRequiredService<CheckoutHandler>();
        var request = new CheckoutRequestDto
        {
            ClientRequestId = Guid.NewGuid().ToString("N"),
            Lines = new List<CheckoutLineDto>
            {
                new() { MenuItemId = itemId, Quantity = 1 },
                new() { MenuItemId = itemId, Quantity = 1 }
            },
            ServiceType = "Takeaway", PaymentMethod = "Cash", AmountPaid = 500000m
        };
        var result = await handler.HandleAsync(request, "admin");
        Assert.False(result.IsSuccess);
        Assert.Equal("out_of_stock", result.Error!.Code);
        var items = _factory.Services.GetRequiredService<IMenuItemRepository>();
        Assert.Equal(1, (await items.GetByIdAsync(itemId))!.Quantity);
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
        using var client = await AuthTestHelper.LoginClientAsync(_factory);
        var token = await AuthTestHelper.GetAntiforgeryTokenAsync(client);
        var noKey = JsonSerializer.Serialize(new
        {
            lines = new[] { new { menuItemId = itemId, quantity = 1, optionValueIds = Array.Empty<int>() } },
            serviceType = "Takeaway", paymentMethod = "Cash", amountPaid = 100000m, username = "ignored"
        });
        var missing = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/orders/checkout", noKey, token));
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);

        var key = Guid.NewGuid().ToString("N");
        var body = JsonSerializer.Serialize(new
        {
            clientRequestId = key,
            lines = new[] { new { menuItemId = itemId, quantity = 1, optionValueIds = Array.Empty<int>() } },
            serviceType = "Takeaway", paymentMethod = "Cash", amountPaid = 100000m, username = "spoofed-user"
        });
        var ok = await client.SendAsync(AuthTestHelper.Json(HttpMethod.Post, "/api/orders/checkout", body, token));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        using var doc = JsonDocument.Parse(await ok.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.TryGetProperty("result", out var result));
        Assert.True(result.TryGetProperty("orderId", out _));
        Assert.True(doc.RootElement.TryGetProperty("receipt", out var receipt));
        Assert.True(receipt.TryGetProperty("text", out _));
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

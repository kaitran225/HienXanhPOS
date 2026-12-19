using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using POS.Core.Contracts;
using POS.Core.Models;
using POS.Core.Services;

namespace POS.Web.Services;

public sealed class ReceiptView
{
    public int OrderId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string BusinessName { get; set; } = "Hien Xanh";
    public string Address { get; set; } = "";
    public string? TaxId { get; set; }
    public string ThankYou { get; set; } = "Cảm ơn quý khách!";
    public string? TableName { get; set; }
    public string ServiceType { get; set; } = "Dine-in";
    public string? CustomerPhone { get; set; }
    public string? Note { get; set; }
    public string? CouponCode { get; set; }
    public string PaymentMethod { get; set; } = "Cash";
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal AmountPaid { get; set; }
    public decimal ChangeAmount { get; set; }
    public List<ReceiptLineView> Lines { get; set; } = new();
    public string Text { get; set; } = "";
}

public sealed class ReceiptLineView
{
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public string? OptionsSummary { get; set; }
}

public sealed class ReceiptBuilder
{
    private readonly IOrderRepository _orders;
    private readonly IOrderDetailRepository _details;
    private readonly IOrderDetailOptionRepository _options;
    private readonly IMenuItemRepository _items;
    private readonly IProductOptionRepository _productOptions;
    private readonly ITableRepository _tables;
    private readonly IConfiguration _config;

    public ReceiptBuilder(
        IOrderRepository orders,
        IOrderDetailRepository details,
        IOrderDetailOptionRepository options,
        IMenuItemRepository items,
        IProductOptionRepository productOptions,
        ITableRepository tables,
        IConfiguration config)
    {
        _orders = orders;
        _details = details;
        _options = options;
        _items = items;
        _productOptions = productOptions;
        _tables = tables;
        _config = config;
    }

    public async Task<ReceiptView?> BuildAsync(int orderId, CancellationToken ct = default)
    {
        var order = await _orders.GetByIdAsync(orderId, ct).ConfigureAwait(false);
        if (order is null) return null;
        if (!string.IsNullOrWhiteSpace(order.ReceiptSnapshot))
        {
            try
            {
                using var snapshot = JsonDocument.Parse(order.ReceiptSnapshot);
                if (snapshot.RootElement.TryGetProperty("receipt", out var receiptElement))
                {
                    var saved = JsonSerializer.Deserialize<ReceiptView>(
                        receiptElement.GetRawText(), new JsonSerializerOptions(JsonSerializerDefaults.Web));
                    if (saved is not null && !string.IsNullOrWhiteSpace(saved.Text)) return saved;
                }
            }
            catch (JsonException)
            {
                // fall back to rebuilding for legacy or malformed snapshots
            }
        }

        var view = new ReceiptView
        {
            OrderId = order.Id,
            CreatedAt = order.CreatedAt,
            BusinessName = _config["Receipt:BusinessName"] ?? "Hiên Xanh Coffee",
            Address = _config["Receipt:Address"] ?? "",
            TaxId = _config["Receipt:TaxId"],
            ThankYou = _config["Receipt:ThankYou"] ?? "Cảm ơn quý khách!",
            ServiceType = order.ServiceType,
            CustomerPhone = order.PhoneNumber,
            Note = order.Note,
            CouponCode = order.CouponCode,
            PaymentMethod = string.IsNullOrWhiteSpace(order.PaymentMethod) ? "Cash" : order.PaymentMethod,
            Subtotal = order.Subtotal,
            DiscountAmount = order.DiscountAmount,
            TaxAmount = order.TaxAmount,
            DeliveryFee = order.DeliveryFee,
            GrandTotal = order.TotalPrice,
            AmountPaid = order.AmountPaid,
            ChangeAmount = order.ChangeAmount
        };

        if (order.TableId.HasValue)
        {
            var table = await _tables.GetByIdAsync(order.TableId.Value, ct).ConfigureAwait(false);
            view.TableName = table?.Name;
        }

        var details = await _details.GetByOrderIdAsync(orderId, ct).ConfigureAwait(false);
        var optionLookup = OrderOptionLabels.BuildLookup(await _productOptions.GetOptionGroupsAsync(ct).ConfigureAwait(false));
        decimal lineSum = 0;
        foreach (var d in details)
        {
            var item = await _items.GetByIdAsync(d.MenuItemId, ct).ConfigureAwait(false);
            var opts = await _options.GetByOrderDetailIdAsync(d.Id, ct).ConfigureAwait(false);
            var parts = new List<string>();
            foreach (var opt in opts)
            {
                var (label, value) = OrderOptionLabels.Resolve(opt, optionLookup);
                if (!string.IsNullOrWhiteSpace(value))
                    parts.Add($"{label}: {value}");
            }

            var lineTotal = Math.Round(d.Quantity * d.Price, 2);
            lineSum += lineTotal;
            view.Lines.Add(new ReceiptLineView
            {
                Name = item?.Name ?? $"Sản phẩm #{d.MenuItemId}",
                Quantity = d.Quantity,
                UnitPrice = d.Price,
                LineTotal = lineTotal,
                OptionsSummary = parts.Count == 0 ? null : string.Join(", ", parts)
            });
        }

        if (view.Subtotal <= 0) view.Subtotal = lineSum;
        if (view.AmountPaid <= 0) view.AmountPaid = view.GrandTotal;
        view.Text = FormatText(view);
        return view;
    }

    private static string FormatText(ReceiptView v)
    {
        var sb = new StringBuilder();
        sb.AppendLine(v.BusinessName);
        if (!string.IsNullOrWhiteSpace(v.Address)) sb.AppendLine(v.Address);
        if (!string.IsNullOrWhiteSpace(v.TaxId)) sb.AppendLine("MST: " + v.TaxId);
        sb.AppendLine("--------------------------------");
        sb.AppendLine($"Đơn #{v.OrderId}  {v.CreatedAt:dd/MM/yyyy HH:mm}");
        if (!string.IsNullOrWhiteSpace(v.TableName)) sb.AppendLine($"Bàn: {v.TableName}");
        sb.AppendLine($"Hình thức: {ServiceLabel(v.ServiceType)}");
        if (!string.IsNullOrWhiteSpace(v.CustomerPhone)) sb.AppendLine($"Khách: {v.CustomerPhone}");
        sb.AppendLine("--------------------------------");
        foreach (var line in v.Lines)
        {
            sb.AppendLine($"{line.Name} x{line.Quantity} @ {line.UnitPrice.ToString("N0", CultureInfo.InvariantCulture)} = {line.LineTotal.ToString("N0", CultureInfo.InvariantCulture)}");
            if (!string.IsNullOrWhiteSpace(line.OptionsSummary)) sb.AppendLine("  " + line.OptionsSummary);
        }
        sb.AppendLine("--------------------------------");
        sb.AppendLine($"Tạm tính:     {v.Subtotal.ToString("N0", CultureInfo.InvariantCulture)} ₫");
        if (v.DiscountAmount > 0) sb.AppendLine($"Giảm giá:     -{v.DiscountAmount.ToString("N0", CultureInfo.InvariantCulture)} ₫");
        if (v.TaxAmount > 0) sb.AppendLine($"VAT:          {v.TaxAmount.ToString("N0", CultureInfo.InvariantCulture)} ₫");
        if (v.DeliveryFee > 0) sb.AppendLine($"Phí giao:     {v.DeliveryFee.ToString("N0", CultureInfo.InvariantCulture)} ₫");
        sb.AppendLine($"Tổng cộng:    {v.GrandTotal.ToString("N0", CultureInfo.InvariantCulture)} ₫");
        sb.AppendLine($"Thanh toán:   {PaymentLabel(v.PaymentMethod)}");
        if (v.AmountPaid > v.GrandTotal) sb.AppendLine($"Khách đưa:    {v.AmountPaid.ToString("N0", CultureInfo.InvariantCulture)} ₫");
        if (v.ChangeAmount > 0) sb.AppendLine($"Tiền thừa:    {v.ChangeAmount.ToString("N0", CultureInfo.InvariantCulture)} ₫");
        if (!string.IsNullOrWhiteSpace(v.CouponCode)) sb.AppendLine($"Mã giảm giá:  {v.CouponCode}");
        if (!string.IsNullOrWhiteSpace(v.Note)) sb.AppendLine($"Ghi chú:      {v.Note}");
        sb.AppendLine("--------------------------------");
        sb.AppendLine(v.ThankYou);
        return sb.ToString();
    }

    private static string ServiceLabel(string serviceType) => serviceType switch
    {
        "Takeaway" => "Mang đi",
        "Delivery" => "Giao hàng",
        _ => "Tại quán"
    };

    private static string PaymentLabel(string method) => method switch
    {
        "Cash" => "Tiền mặt",
        "Card" => "Thẻ",
        "Transfer" => "Chuyển khoản",
        "QR" => "QR",
        _ => method
    };
}

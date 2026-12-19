using POS.Core.Models;

namespace POS.Application.Features.Checkout;

public sealed class CheckoutLineDto
{
    public int MenuItemId { get; set; }
    public int Quantity { get; set; } = 1;
    public bool IsCombo { get; set; }
    public string? Note { get; set; }
    public List<int> OptionValueIds { get; set; } = new();
}

public sealed class CheckoutRequestDto
{
    public string? ClientRequestId { get; set; }
    public List<CheckoutLineDto> Lines { get; set; } = new();
    public string? PhoneNumber { get; set; }
    public int? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public int? TableId { get; set; }
    public string ServiceType { get; set; } = "Dine-in";
    public string? DeliveryAddress { get; set; }
    public decimal DeliveryFee { get; set; }
    public string? CouponCode { get; set; }
    public int RedeemPoints { get; set; }
    public string? Note { get; set; }
    public string PaymentMethod { get; set; } = "Cash";
    public decimal AmountPaid { get; set; }
}

public sealed class CheckoutReceiptLineDto
{
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public string? OptionsSummary { get; set; }
}

public sealed class CheckoutReceiptDto
{
    public int OrderId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string BusinessName { get; set; } = "Hiên Xanh Coffee";
    public string Address { get; set; } = string.Empty;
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
    public List<CheckoutReceiptLineDto> Lines { get; set; } = new();
    public string Text { get; set; } = string.Empty;
}

public sealed record CheckoutExecutionResult(int OrderId, bool AlreadyExisted, CheckoutResult Result, CheckoutReceiptDto Receipt);
public sealed class CheckoutSnapshotDto
{
    public CheckoutResult Result { get; set; } = new();
    public CheckoutReceiptDto Receipt { get; set; } = new();
}
public sealed record CheckoutPricingSettings(decimal TaxRate, decimal ValuePerPoint, decimal EarnPerAmount, int EarnPoints);
public sealed record CheckoutReceiptSettings(string BusinessName, string Address, string TaxId, string ThankYou);

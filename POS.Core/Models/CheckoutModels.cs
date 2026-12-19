namespace POS.Core.Models;

public sealed class CheckoutRequest
{
    public List<CheckoutLine> Lines { get; set; } = new();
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
    public string Username { get; set; } = "Staff";
    public string? ClientRequestId { get; set; }
}

public sealed class CheckoutLine
{
    public int MenuItemId { get; set; }
    public int Quantity { get; set; } = 1;
    public bool IsCombo { get; set; }
    public string? Temperature { get; set; }
    public string? Ice { get; set; }
    public string? Sugar { get; set; }
    public string? Size { get; set; }
    public string? Note { get; set; }
    public List<int> OptionValueIds { get; set; } = new();
}

public sealed class CheckoutResult
{
    public int OrderId { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal AmountPaid { get; set; }
    public decimal ChangeAmount { get; set; }
    public string PaymentMethod { get; set; } = "Cash";
    public int PointsRedeemed { get; set; }
    public int PointsEarned { get; set; }
    public int? CustomerId { get; set; }
    public DateTime CreatedAt { get; set; }
}

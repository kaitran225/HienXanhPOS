using POS.Application.Features.Checkout;
using Xunit;

namespace POS.IntegrationTests;

public sealed class FingerprintTests
{
    [Fact]
    public void Vector_A_matches_frozen_canonical_fingerprint()
    {
        var request = new CheckoutRequestDto
        {
            ClientRequestId = "ignored-key-123",
            AmountPaid = 20000m,
            PaymentMethod = " cash ",
            ServiceType = " dine-in ",
            PhoneNumber = " 0901234567 ",
            Note = " khách quen ",
            Lines = new List<CheckoutLineDto>
            {
                new() { MenuItemId = 1, Quantity = 2, OptionValueIds = new List<int> { 2, 2 }, Note = " ít đá " }
            }
        };
        Assert.Equal("v1:3a4245b25e7a2b755a7a1799b665d80b7e394de049bea21627952fe2c5fa3864",
            RequestFingerprint.Compute(request, "Admin"));
    }

    [Fact]
    public void Vector_B_matches_frozen_canonical_fingerprint_regardless_of_line_order()
    {
        var request = new CheckoutRequestDto
        {
            ClientRequestId = "key-b-ignored",
            AmountPaid = 55000m,
            CouponCode = " code ",
            CustomerId = 7,
            CustomerName = "An",
            DeliveryFee = 5000m,
            Note = "   ",
            PaymentMethod = "transfer",
            PhoneNumber = "",
            RedeemPoints = 10,
            ServiceType = "takeaway",
            TableId = 3,
            Lines = new List<CheckoutLineDto>
            {
                new() { MenuItemId = 1, Quantity = 2, IsCombo = true, Note = " bớt đá " },
                new() { MenuItemId = 2, Quantity = 1, OptionValueIds = new List<int> { 5, 3, 3 } }
            }
        };
        Assert.Equal("v1:7fbb897d41222ed1a595d3890cd5c99d094badf0a1c3712ece3504028b0d7392",
            RequestFingerprint.Compute(request, "cashier"));
    }

    [Fact]
    public void Duplicate_identical_lines_are_not_merged_and_invalid_values_reject()
    {
        CheckoutRequestDto Make(int qty, int lines) => new()
        {
            AmountPaid = 10000m, PaymentMethod = "Cash", ServiceType = "Dine-in",
            Lines = Enumerable.Range(0, lines).Select(_ => new CheckoutLineDto { MenuItemId = 1, Quantity = qty }).ToList()
        };
        var merged = RequestFingerprint.Compute(Make(2, 1), "admin");
        var separate = RequestFingerprint.Compute(Make(1, 2), "admin");
        Assert.NotEqual(merged, separate);
        Assert.Throws<POS.Application.Common.ValidationException>(() =>
            RequestFingerprint.Compute(new CheckoutRequestDto { AmountPaid = 1, PaymentMethod = "bitcoin", Lines = new List<CheckoutLineDto> { new() { MenuItemId = 1, Quantity = 1 } } }, "admin"));
        Assert.Throws<POS.Application.Common.ValidationException>(() =>
            RequestFingerprint.Compute(new CheckoutRequestDto { AmountPaid = 1, PaymentMethod = "Cash", ServiceType = "Dine-in", CustomerId = 0, Lines = new List<CheckoutLineDto> { new() { MenuItemId = 1, Quantity = 1 } } }, "admin"));
    }
}

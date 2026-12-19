using POS.Application.Common;
using POS.Core.Models;

namespace POS.Application.Features.Checkout;

public interface ICheckoutPlanner
{
    Result<OrderTotals> Plan(CheckoutRequestDto request, string actorUsername, CheckoutPricingContext context);
}

public interface ICheckoutStore
{
    Task<Result<CheckoutExecutionResult>> ExecuteAsync(CheckoutRequestDto request, string actorUsername, string fingerprint, CancellationToken ct = default);
}

public sealed class CheckoutHandler(ICheckoutStore store)
{
    public async Task<Result<CheckoutExecutionResult>> HandleAsync(CheckoutRequestDto request, string authenticatedUsername, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(authenticatedUsername))
            return Result<CheckoutExecutionResult>.Failure(new Error("unauthorized", "Chưa đăng nhập."));
        var key = (request.ClientRequestId ?? string.Empty).Trim();
        if (key.Length is < 8 or > 64 || key.Any(c => !(char.IsLetterOrDigit(c) || c is '_' or '-')))
            return Result<CheckoutExecutionResult>.Failure(new Error("validation", "Mã yêu cầu thanh toán không hợp lệ."));
        request.ClientRequestId = key;
        if (request.Lines is null || request.Lines.Count == 0)
            return Result<CheckoutExecutionResult>.Failure(new Error("validation", "Đơn hàng chưa có sản phẩm."));
        if (request.Lines.Any(l => l.Quantity <= 0))
            return Result<CheckoutExecutionResult>.Failure(new Error("validation", "Số lượng sản phẩm phải lớn hơn 0."));
        string fingerprint;
        try
        {
            fingerprint = RequestFingerprint.Compute(request, authenticatedUsername);
        }
        catch (ValidationException ex)
        {
            return Result<CheckoutExecutionResult>.Failure(new Error("validation", ex.Message));
        }
        return await store.ExecuteAsync(request, authenticatedUsername, fingerprint, ct).ConfigureAwait(false);
    }
}

public sealed class LegacyCheckoutRequestAdapter
{
    public Result<CheckoutRequestDto> Adapt(CheckoutRequest legacy, string authenticatedUsername)
    {
        if (string.IsNullOrWhiteSpace(legacy.ClientRequestId))
            return Result<CheckoutRequestDto>.Failure(new Error("validation", "Thiếu mã yêu cầu thanh toán."));
        var dto = new CheckoutRequestDto
        {
            ClientRequestId = legacy.ClientRequestId.Trim(),
            Lines = (legacy.Lines ?? new List<CheckoutLine>()).Select(l => new CheckoutLineDto
            {
                MenuItemId = l.MenuItemId,
                Quantity = l.Quantity,
                IsCombo = l.IsCombo,
                Note = l.Note,
                OptionValueIds = l.OptionValueIds ?? new List<int>()
            }).ToList(),
            PhoneNumber = legacy.PhoneNumber,
            CustomerId = legacy.CustomerId,
            CustomerName = legacy.CustomerName,
            TableId = legacy.TableId,
            ServiceType = legacy.ServiceType,
            DeliveryAddress = legacy.DeliveryAddress,
            DeliveryFee = legacy.DeliveryFee,
            CouponCode = legacy.CouponCode,
            RedeemPoints = legacy.RedeemPoints,
            Note = legacy.Note,
            PaymentMethod = legacy.PaymentMethod,
            AmountPaid = legacy.AmountPaid
        };
        return Result<CheckoutRequestDto>.Success(dto);
    }
}

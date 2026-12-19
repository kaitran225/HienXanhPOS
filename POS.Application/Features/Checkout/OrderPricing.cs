using POS.Application.Common;
using POS.Core.Models;

namespace POS.Application.Features.Checkout;

public sealed record PricingOption(int? OptionValueId, string Label, string Value, decimal ExtraPrice);
public sealed record PricingLineInput(int MenuItemId, string Name, decimal SellPrice, int Quantity, bool IsCombo, string? Note, IReadOnlyList<PricingOption> Options);
public sealed record PricingLineResult(int MenuItemId, string Name, int Quantity, decimal UnitPrice, decimal LineTotal, bool IsCombo, string? Note, IReadOnlyList<PricingOption> Options, string? OptionsSummary);
public sealed record OrderTotals(
    decimal Subtotal, decimal DiscountAmount, decimal CouponDiscount, decimal PointsDiscount,
    decimal TaxAmount, decimal DeliveryFee, decimal GrandTotal, decimal AmountPaid, decimal ChangeAmount,
    int PointsRedeemed, int PointsEarned, string PaymentMethod, string? CouponName,
    IReadOnlyList<PricingLineResult> Lines);

public sealed record CheckoutPricingContext(
    IReadOnlyList<MenuItem> Items,
    IReadOnlyDictionary<int, IReadOnlyList<int>> ItemOptionGroupIds,
    IReadOnlyList<ProductOptionGroup> OptionGroups,
    IReadOnlyList<Discount> Discounts,
    Customer? Customer,
    IReadOnlyDictionary<int, int> StockByItem,
    IReadOnlyDictionary<int, string> TableNames,
    DateTime BusinessToday,
    CheckoutPricingSettings Settings);

public sealed class CheckoutPlanner() : ICheckoutPlanner
{
    public Result<OrderTotals> Plan(CheckoutRequestDto request, string actorUsername, CheckoutPricingContext context)
    {
        if (request.Lines.Count == 0)
            return Result<OrderTotals>.Failure(new Error("validation", "Đơn hàng chưa có sản phẩm."));
        if (request.RedeemPoints < 0)
            return Result<OrderTotals>.Failure(new Error("validation", "Điểm sử dụng không hợp lệ."));
        if (request.DeliveryFee < 0)
            return Result<OrderTotals>.Failure(new Error("validation", "Phí giao hàng không hợp lệ."));
        var payment = NormalizePayment(request.PaymentMethod);
        if (payment is null) return Result<OrderTotals>.Failure(new Error("validation", "Phương thức thanh toán không hợp lệ."));
        var serviceType = NormalizeServiceType(request.ServiceType);
        if (serviceType is null) return Result<OrderTotals>.Failure(new Error("validation", "Hình thức phục vụ không hợp lệ."));
        if (request.TableId is <= 0) return Result<OrderTotals>.Failure(new Error("validation", "Bàn không hợp lệ."));
        if (request.CustomerId is <= 0) return Result<OrderTotals>.Failure(new Error("validation", "Khách hàng không hợp lệ."));

        var items = context.Items.ToDictionary(i => i.Id);
        var groups = context.OptionGroups.ToDictionary(g => g.Id);
        var allValues = context.OptionGroups.SelectMany(g => g.Values.Select(v => (Group: g, Value: v))).ToDictionary(x => x.Value.Id);
        var stockNeeded = new Dictionary<int, int>();
        var lineResults = new List<PricingLineResult>();
        var subtotal = 0m;

        foreach (var line in request.Lines)
        {
            if (line.Quantity <= 0) return Result<OrderTotals>.Failure(new Error("validation", "Số lượng sản phẩm phải lớn hơn 0."));
            if (line.MenuItemId <= 0 || !items.TryGetValue(line.MenuItemId, out var item))
                return Result<OrderTotals>.Failure(new Error("validation", $"Không tìm thấy sản phẩm #{line.MenuItemId}."));
            if (item.SellPrice < 0) return Result<OrderTotals>.Failure(new Error("validation", "Giá bán sản phẩm không hợp lệ."));
            stockNeeded[item.Id] = stockNeeded.GetValueOrDefault(item.Id) + line.Quantity;
            var allowedGroups = context.ItemOptionGroupIds.TryGetValue(item.Id, out var linked) ? linked.ToHashSet() : new HashSet<int>();
            var options = new List<PricingOption>();
            foreach (var optionId in (line.OptionValueIds ?? new List<int>()).Distinct().OrderBy(id => id))
            {
                if (optionId <= 0 || !allValues.TryGetValue(optionId, out var found))
                    return Result<OrderTotals>.Failure(new Error("validation", $"Tuỳ chọn #{optionId} không hợp lệ."));
                if (!allowedGroups.Contains(found.Value.OptionGroupId))
                    return Result<OrderTotals>.Failure(new Error("validation", $"Tuỳ chọn {found.Value.Name} không thuộc sản phẩm {item.Name}."));
                var extra = found.Value.ExtraPrice ?? 0m;
                if (extra < 0) return Result<OrderTotals>.Failure(new Error("validation", "Giá tuỳ chọn không hợp lệ."));
                options.Add(new PricingOption(optionId, found.Group.Name, found.Value.Name, extra));
            }
            var unitPrice = item.SellPrice + options.Sum(o => o.ExtraPrice);
            var lineTotal = Round(unitPrice * line.Quantity);
            subtotal += lineTotal;
            var summary = options.Count == 0 ? null : string.Join(", ", options.Select(o => $"{o.Label}: {o.Value}"));
            lineResults.Add(new PricingLineResult(item.Id, item.Name, line.Quantity, unitPrice, lineTotal, line.IsCombo, NormalizeOptional(line.Note), options, summary));
        }

        foreach (var (itemId, needed) in stockNeeded)
        {
            if (context.StockByItem.TryGetValue(itemId, out var available) && available < needed)
                return Result<OrderTotals>.Failure(new Error("out_of_stock", $"Sản phẩm {items[itemId].Name} không đủ nguyên liệu."));
        }
        if (subtotal <= 0) return Result<OrderTotals>.Failure(new Error("validation", "Tổng tiền đơn hàng không hợp lệ."));

        decimal couponDiscount = 0m;
        string? couponName = null;
        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            var code = request.CouponCode.Trim();
            var coupon = context.Discounts.FirstOrDefault(d =>
                string.Equals(d.Name, code, StringComparison.OrdinalIgnoreCase) && !d.IsDisabled &&
                d.StartDate.Date <= context.BusinessToday && context.BusinessToday <= d.EndDate.Date);
            if (coupon is null) return Result<OrderTotals>.Failure(new Error("validation", "Mã giảm giá không hợp lệ hoặc đã hết hạn."));
            couponDiscount = Math.Min(subtotal, Round(subtotal * coupon.Percentage / 100m));
            couponName = coupon.Name;
        }

        var settings = context.Settings;
        var pointsRedeemed = 0;
        var pointsDiscount = 0m;
        if (request.RedeemPoints > 0 && context.Customer is not null && settings.ValuePerPoint > 0)
        {
            var remaining = Math.Max(0m, subtotal - couponDiscount);
            var maxByBill = (int)Math.Floor(remaining / settings.ValuePerPoint);
            pointsRedeemed = Math.Max(0, Math.Min(request.RedeemPoints, Math.Min(context.Customer.Point, maxByBill)));
            pointsDiscount = Math.Min(remaining, Round(pointsRedeemed * settings.ValuePerPoint));
        }
        var discountAmount = Math.Min(subtotal, couponDiscount + pointsDiscount);
        var taxAmount = Math.Max(0m, Round((subtotal - discountAmount) * settings.TaxRate));
        var deliveryFee = Round(Math.Max(0m, request.DeliveryFee));
        var grandTotal = subtotal - discountAmount + taxAmount + deliveryFee;
        if (grandTotal < 0) grandTotal = 0m;

        decimal amountPaid;
        decimal change;
        if (string.Equals(payment, "Cash", StringComparison.Ordinal))
        {
            amountPaid = Round(request.AmountPaid);
            if (amountPaid < grandTotal)
                return Result<OrderTotals>.Failure(new Error("insufficient_payment", "Tiền khách đưa chưa đủ."));
            change = amountPaid - grandTotal;
        }
        else
        {
            if (request.AmountPaid <= 0) amountPaid = grandTotal;
            else if (Round(request.AmountPaid) != grandTotal)
                return Result<OrderTotals>.Failure(new Error("validation", "Số tiền thanh toán không khớp tổng đơn."));
            else amountPaid = grandTotal;
            change = 0m;
        }
        var pointsEarned = request.CustomerId.HasValue && context.Customer is not null && settings.EarnPerAmount > 0
            ? (int)Math.Floor(grandTotal / settings.EarnPerAmount) * settings.EarnPoints
            : 0;
        return Result<OrderTotals>.Success(new OrderTotals(
            subtotal, discountAmount, couponDiscount, pointsDiscount, taxAmount, deliveryFee, grandTotal,
            amountPaid, change, pointsRedeemed, pointsEarned, payment, couponName, lineResults));
    }

    public static decimal Round(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);
    public static string? NormalizeOptional(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return value.Normalize(System.Text.NormalizationForm.FormC).Trim();
    }
    public static string? NormalizePayment(string? value)
    {
        var v = (value ?? string.Empty).Trim().ToLowerInvariant();
        return v switch { "cash" => "Cash", "card" => "Card", "transfer" => "Transfer", "qr" => "QR", _ => null };
    }
    public static string? NormalizeServiceType(string? value)
    {
        var v = (value ?? string.Empty).Trim().ToLowerInvariant();
        return v switch { "dine-in" or "dinein" => "Dine-in", "takeaway" => "Takeaway", "delivery" => "Delivery", _ => null };
    }
}

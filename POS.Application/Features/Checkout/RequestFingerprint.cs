using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using POS.Application.Common;

namespace POS.Application.Features.Checkout;

public static class RequestFingerprint
{
    public static string Compute(CheckoutRequestDto request, string actorUsername)
    {
        var actor = NormalizeRequired(actorUsername, "Tài khoản").ToLowerInvariant();
        var payment = NormalizePayment(request.PaymentMethod);
        var service = NormalizeServiceType(request.ServiceType);
        var coupon = NormalizeOptional(request.CouponCode)?.ToUpperInvariant();
        var customerName = NormalizeOptional(request.CustomerName);
        var address = NormalizeOptional(request.DeliveryAddress);
        var note = NormalizeOptional(request.Note);
        var phone = NormalizeOptional(request.PhoneNumber);
        if (request.Lines.Count == 0) throw new ValidationException("Đơn hàng chưa có sản phẩm.");
        if (request.CustomerId is <= 0) throw new ValidationException("Khách hàng không hợp lệ.");
        if (request.TableId is <= 0) throw new ValidationException("Bàn không hợp lệ.");
        if (request.RedeemPoints < 0) throw new ValidationException("Điểm sử dụng không hợp lệ.");

        var lineJson = new List<string>();
        foreach (var line in request.Lines)
        {
            if (line.Quantity <= 0) throw new ValidationException("Số lượng sản phẩm phải lớn hơn 0.");
            if (line.MenuItemId <= 0) throw new ValidationException("Sản phẩm không hợp lệ.");
            var optionIds = (line.OptionValueIds ?? new List<int>()).Select(id =>
            {
                if (id <= 0) throw new ValidationException("Tuỳ chọn không hợp lệ.");
                return id;
            }).Distinct().OrderBy(id => id).ToList();
            lineJson.Add(CanonicalLine(line, optionIds));
        }
        lineJson.Sort(StringComparer.Ordinal);

        using var ms = new MemoryStream();
        using (var writer = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = false, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            writer.WriteStartObject();
            writer.WriteString("actorUsername", actor);
            writer.WriteNumber("amountPaid", ToWholeDong(request.AmountPaid));
            WriteNullableString(writer, "couponCode", coupon);
            WriteNullableInt(writer, "customerId", request.CustomerId);
            WriteNullableString(writer, "customerName", customerName);
            WriteNullableString(writer, "deliveryAddress", address);
            writer.WriteNumber("deliveryFee", ToWholeDong(request.DeliveryFee));
            writer.WritePropertyName("lines");
            writer.WriteStartArray();
            foreach (var json in lineJson) writer.WriteRawValue(json);
            writer.WriteEndArray();
            WriteNullableString(writer, "note", note);
            writer.WriteString("paymentMethod", payment);
            WriteNullableString(writer, "phoneNumber", phone);
            writer.WriteNumber("redeemPoints", request.RedeemPoints);
            writer.WriteString("serviceType", service);
            WriteNullableInt(writer, "tableId", request.TableId);
            writer.WriteEndObject();
        }
        var hash = SHA256.HashData(ms.ToArray());
        return "v1:" + Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string CanonicalLine(CheckoutLineDto line, List<int> optionIds)
    {
        var note = NormalizeOptional(line.Note);
        using var ms = new MemoryStream();
        using (var writer = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = false, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            writer.WriteStartObject();
            writer.WriteBoolean("isCombo", line.IsCombo);
            writer.WriteNumber("menuItemId", line.MenuItemId);
            WriteNullableString(writer, "note", note);
            writer.WritePropertyName("optionValueIds");
            writer.WriteStartArray();
            foreach (var id in optionIds) writer.WriteNumberValue(id);
            writer.WriteEndArray();
            writer.WriteNumber("quantity", line.Quantity);
            writer.WriteEndObject();
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    private static string NormalizeRequired(string? value, string field)
    {
        var normalized = NormalizeOptional(value);
        if (normalized is null) throw new ValidationException($"{field} không được trống.");
        return normalized;
    }

    private static string NormalizePayment(string? value) =>
        CheckoutPlanner.NormalizePayment(value) ?? throw new ValidationException("Phương thức thanh toán không hợp lệ.");

    private static string NormalizeServiceType(string? value) =>
        CheckoutPlanner.NormalizeServiceType(value) ?? throw new ValidationException("Hình thức phục vụ không hợp lệ.");

    private static string? NormalizeOptional(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return value.Normalize(System.Text.NormalizationForm.FormC).Trim();
    }

    private static long ToWholeDong(decimal value)
    {
        if (value < 0) throw new ValidationException("Số tiền không được âm.");
        return (long)Math.Round(value, 0, MidpointRounding.AwayFromZero);
    }

    private static void WriteNullableString(Utf8JsonWriter writer, string name, string? value)
    {
        if (value is null) writer.WriteNull(name); else writer.WriteString(name, value);
    }

    private static void WriteNullableInt(Utf8JsonWriter writer, string name, int? value)
    {
        if (value.HasValue) writer.WriteNumber(name, value.Value); else writer.WriteNull(name);
    }
}

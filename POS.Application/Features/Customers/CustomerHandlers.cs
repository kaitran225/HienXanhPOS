using POS.Application.Common;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Application.Features.Customers;

public sealed class SearchCustomersHandler(ICustomerRepository repo)
{
    public async Task<Result<IReadOnlyList<Customer>>> HandleAsync(string? q, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(q))
            return Result<IReadOnlyList<Customer>>.Success(await repo.GetAllAsync(ct).ConfigureAwait(false));
        var term = q.Trim();
        return Result<IReadOnlyList<Customer>>.Success(await repo.SearchAsync(term, term, ct).ConfigureAwait(false));
    }
}

public sealed record SaveCustomerRequest(
    int? Id, string? Name, string? PhoneNumber, string? Email, string? Address, int? Point, string? OriginalPhone = null);

public sealed class SaveCustomerHandler(ICustomerRepository repo)
{
    public async Task<Result<int>> HandleAsync(SaveCustomerRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.PhoneNumber))
            return Result<int>.Failure(new Error("validation", "Số điện thoại không được trống."));
        var phone = request.PhoneNumber.Trim();
        var originalPhone = string.IsNullOrWhiteSpace(request.OriginalPhone) ? null : request.OriginalPhone.Trim();
        if (originalPhone is not null)
        {
            var current = await repo.GetByPhoneAsync(originalPhone, ct).ConfigureAwait(false);
            if (current is null)
                return Result<int>.Failure(new Error("not_found", "Không tìm thấy khách hàng."));
            if (!string.Equals(phone, originalPhone, StringComparison.Ordinal))
            {
                var taken = await repo.GetByPhoneAsync(phone, ct).ConfigureAwait(false);
                if (taken is not null)
                    return Result<int>.Failure(new Error("conflict", "Số điện thoại đã được dùng cho khách hàng khác."));
            }
            current.Name = string.IsNullOrWhiteSpace(request.Name) ? current.Name : request.Name.Trim();
            current.PhoneNumber = phone;
            current.Email = string.IsNullOrWhiteSpace(request.Email) ? current.Email : request.Email.Trim();
            current.Address = string.IsNullOrWhiteSpace(request.Address) ? current.Address : request.Address.Trim();
            if (request.Point.HasValue) current.Point = Math.Max(0, request.Point.Value);
            await repo.UpdateAsync(current, ct).ConfigureAwait(false);
            return Result<int>.Success(current.Id);
        }
        var existing = await repo.GetByPhoneAsync(phone, ct).ConfigureAwait(false);
        if (existing is null)
        {
            if (request.Id.HasValue)
                return Result<int>.Failure(new Error("not_found", "Không tìm thấy khách hàng."));
            var customer = new Customer
            {
                Name = string.IsNullOrWhiteSpace(request.Name) ? null : request.Name.Trim(),
                PhoneNumber = phone,
                Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
                Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim(),
                Point = Math.Max(0, request.Point ?? 0)
            };
            await repo.AddAsync(customer, ct).ConfigureAwait(false);
            return Result<int>.Success(customer.Id);
        }
        existing.Name = string.IsNullOrWhiteSpace(request.Name) ? existing.Name : request.Name.Trim();
        existing.Email = string.IsNullOrWhiteSpace(request.Email) ? existing.Email : request.Email.Trim();
        existing.Address = string.IsNullOrWhiteSpace(request.Address) ? existing.Address : request.Address.Trim();
        if (request.Point.HasValue) existing.Point = Math.Max(0, request.Point.Value);
        await repo.UpdateAsync(existing, ct).ConfigureAwait(false);
        return Result<int>.Success(existing.Id);
    }
}

public sealed class DeleteCustomerHandler(ICustomerRepository repo)
{
    public async Task<Result> HandleAsync(string phoneNumber, CancellationToken ct = default)
    {
        var phone = (phoneNumber ?? string.Empty).Trim();
        if (phone.Length == 0 || await repo.GetByPhoneAsync(phone, ct).ConfigureAwait(false) is null)
            return Result.Failure(new Error("not_found", "Không tìm thấy khách hàng."));
        await repo.DeleteByPhoneAsync(phone, ct).ConfigureAwait(false);
        return Result.Success();
    }
}

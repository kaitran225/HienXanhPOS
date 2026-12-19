using POS.Application.Abstractions;
using POS.Application.Common;
using POS.Core.Models;

namespace POS.Application.Security;

public sealed class CreateInitialAdminHandler(IUserRepository users, IPasswordHasher hasher, IBusinessClock clock)
{
    public async Task<Result<int>> HandleAsync(CreateAdminRequest request, CancellationToken ct = default)
    {
        var username = (request.Username ?? string.Empty).Trim();
        if (username.Length == 0 || string.IsNullOrWhiteSpace(request.Password))
            return Result<int>.Failure(new Error("validation", "Tên đăng nhập và mật khẩu không được trống."));
        var now = clock.UtcNow;
        var user = new AppUser
        {
            Username = username,
            DisplayName = string.IsNullOrWhiteSpace(request.DisplayName) ? username : request.DisplayName.Trim(),
            Role = UserRole.Admin,
            PasswordHash = hasher.Hash(request.Password),
            SecurityStamp = Guid.NewGuid().ToString("N"),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        var created = await users.TryCreateInitialAdminAsync(user, ct).ConfigureAwait(false);
        return created
            ? Result<int>.Success(user.Id)
            : Result<int>.Failure(new Error("exists", "Người dùng đã tồn tại."));
    }
}

public sealed class ChangePasswordHandler(IUserRepository users, IPasswordHasher hasher)
{
    public async Task<Result> HandleAsync(ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(request.UserId, ct).ConfigureAwait(false);
        if (user is null || !user.IsActive)
            return Result.Failure(new Error("not_found", "Không tìm thấy người dùng."));
        if (!hasher.Verify(user.PasswordHash, request.CurrentPassword ?? string.Empty))
            return Result.Failure(new Error("invalid_credentials", "Mật khẩu hiện tại không đúng."));
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
            return Result.Failure(new Error("validation", "Mật khẩu mới phải có ít nhất 8 ký tự."));
        var updated = await users.ChangePasswordAsync(
            user.Id, hasher.Hash(request.NewPassword), Guid.NewGuid().ToString("N"), ct).ConfigureAwait(false);
        return updated ? Result.Success() : Result.Failure(new Error("conflict", "Không thể đổi mật khẩu."));
    }
}

public sealed class RegisterUserHandler(IUserRepository users, IPasswordHasher hasher, IBusinessClock clock)
{
    public async Task<Result<int>> HandleAsync(RegisterUserRequest request, CancellationToken ct = default)
    {
        var username = (request.Username ?? string.Empty).Trim();
        if (username.Length == 0 || string.IsNullOrWhiteSpace(request.DisplayName))
            return Result<int>.Failure(new Error("validation", "Tên đăng nhập và tên hiển thị không được trống."));
        if (!UserRole.IsValid(request.Role))
            return Result<int>.Failure(new Error("validation", "Vai trò không hợp lệ."));
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            return Result<int>.Failure(new Error("validation", "Mật khẩu phải có ít nhất 8 ký tự."));
        var now = clock.UtcNow;
        var user = new AppUser
        {
            Username = username,
            DisplayName = request.DisplayName.Trim(),
            Role = request.Role!,
            PasswordHash = hasher.Hash(request.Password),
            SecurityStamp = Guid.NewGuid().ToString("N"),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        try
        {
            var id = await users.AddAsync(user, ct).ConfigureAwait(false);
            return Result<int>.Success(id);
        }
        catch (Exception ex) when (ex.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase))
        {
            return Result<int>.Failure(new Error("conflict", "Tên đăng nhập đã tồn tại."));
        }
    }
}

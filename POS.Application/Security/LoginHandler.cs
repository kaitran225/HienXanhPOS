using POS.Application.Abstractions;
using POS.Application.Common;
using POS.Core.Models;

namespace POS.Application.Security;

public sealed class LoginHandler(IUserRepository users, IPasswordHasher hasher, IBusinessClock clock, AuthPolicy policy)
{
    public const string GenericFailure = "Tên đăng nhập hoặc mật khẩu không đúng.";
    private readonly string _dummyHash = hasher.Hash("__dummy-password-not-valid__");

    public async Task<Result<AuthenticatedUser>> HandleAsync(LoginRequest request, CancellationToken ct = default)
    {
        var username = (request.Username ?? string.Empty).Trim();
        var password = request.Password ?? string.Empty;
        if (username.Length == 0 || password.Length == 0)
        {
            _ = hasher.Verify(_dummyHash, password);
            return Result<AuthenticatedUser>.Failure(new Error("invalid_credentials", GenericFailure));
        }

        var user = await users.GetByUsernameAsync(username, ct).ConfigureAwait(false);
        if (user is null)
        {
            _ = hasher.Verify(_dummyHash, password);
            return Result<AuthenticatedUser>.Failure(new Error("invalid_credentials", GenericFailure));
        }

        var verified = hasher.Verify(user.PasswordHash, password);
        var now = clock.UtcNow;
        var locked = user.LockoutUntil.HasValue && user.LockoutUntil.Value > now;
        if (!verified || !user.IsActive || locked)
        {
            if (user.IsActive && !locked)
                await users.RecordFailedLoginAsync(user.Id, now, policy.MaxFailedAttempts, policy.LockoutDuration, ct).ConfigureAwait(false);
            return Result<AuthenticatedUser>.Failure(new Error("invalid_credentials", GenericFailure));
        }

        var completed = await users.TryCompleteSuccessfulLoginAsync(user.Id, now, user.SecurityStamp, ct).ConfigureAwait(false);
        if (!completed)
            return Result<AuthenticatedUser>.Failure(new Error("invalid_credentials", GenericFailure));

        return Result<AuthenticatedUser>.Success(new AuthenticatedUser(user.Id, user.Username, user.DisplayName, user.Role, user.SecurityStamp));
    }
}

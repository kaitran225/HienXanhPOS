using POS.Core.Models;

namespace POS.Application.Abstractions;

public sealed record FailedLoginState(int FailedAttempts, DateTime? LockoutUntil, bool IsLockedOut);

public interface IUserRepository
{
    Task<AppUser?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);
    Task<AppUser?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<int> AddAsync(AppUser user, CancellationToken cancellationToken = default);
    Task<bool> TryCreateInitialAdminAsync(AppUser user, CancellationToken cancellationToken = default);
    Task<FailedLoginState?> RecordFailedLoginAsync(int userId, DateTime nowUtc, int maxAttempts, TimeSpan lockoutDuration, CancellationToken cancellationToken = default);
    Task<bool> TryCompleteSuccessfulLoginAsync(int userId, DateTime nowUtc, string expectedSecurityStamp, CancellationToken cancellationToken = default);
    Task<bool> ChangePasswordAsync(int userId, string newPasswordHash, string newSecurityStamp, CancellationToken cancellationToken = default);
    Task<bool> RotateSecurityStampAsync(int userId, string newSecurityStamp, CancellationToken cancellationToken = default);
    Task<int> CountAsync(CancellationToken cancellationToken = default);
}

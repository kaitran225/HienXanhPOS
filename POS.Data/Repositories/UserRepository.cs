using System.Globalization;
using POS.Application.Abstractions;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Data.Repositories;

public sealed class UserRepository(IDbConnectionFactory factory) : IUserRepository
{
    private static string ToDb(DateTime value) =>
        value.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private static DateTime ParseUtc(string value) =>
        DateTime.SpecifyKind(DateTime.ParseExact(value, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), DateTimeKind.Utc);

    private static AppUser ReadUser(Microsoft.Data.Sqlite.SqliteDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        Username = reader.GetString(1),
        DisplayName = reader.GetString(2),
        Role = reader.GetString(3),
        PasswordHash = reader.GetString(4),
        SecurityStamp = reader.GetString(5),
        IsActive = reader.GetInt32(6) != 0,
        FailedAttempts = reader.GetInt32(7),
        LockoutUntil = reader.IsDBNull(8) ? null : ParseUtc(reader.GetString(8)),
        CreatedAt = ParseUtc(reader.GetString(9)),
        UpdatedAt = ParseUtc(reader.GetString(10))
    };

    public async Task<AppUser?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "SELECT id, username, display_name, role, password_hash, security_stamp, is_active, failed_attempts, lockout_until, created_at, updated_at " +
            "FROM users WHERE username = @Username LIMIT 1");
        cmd.Parameters.AddWithValue("@Username", username.Trim());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadUser((Microsoft.Data.Sqlite.SqliteDataReader)reader) : null;
    }

    public async Task<AppUser?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "SELECT id, username, display_name, role, password_hash, security_stamp, is_active, failed_attempts, lockout_until, created_at, updated_at " +
            "FROM users WHERE id = @Id LIMIT 1");
        cmd.Parameters.AddWithValue("@Id", id);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadUser((Microsoft.Data.Sqlite.SqliteDataReader)reader) : null;
    }

    public async Task<int> AddAsync(AppUser user, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "INSERT INTO users (username, display_name, role, password_hash, security_stamp, is_active, created_at, updated_at) " +
            "VALUES (@Username, @DisplayName, @Role, @Hash, @Stamp, @Active, @Created, @Updated) RETURNING id");
        cmd.Parameters.AddWithValue("@Username", user.Username.Trim());
        cmd.Parameters.AddWithValue("@DisplayName", user.DisplayName.Trim());
        cmd.Parameters.AddWithValue("@Role", user.Role);
        cmd.Parameters.AddWithValue("@Hash", user.PasswordHash);
        cmd.Parameters.AddWithValue("@Stamp", user.SecurityStamp);
        cmd.Parameters.AddWithValue("@Active", user.IsActive ? 1 : 0);
        cmd.Parameters.AddWithValue("@Created", ToDb(user.CreatedAt));
        cmd.Parameters.AddWithValue("@Updated", ToDb(user.UpdatedAt));
        var id = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
        user.Id = id;
        return id;
    }

    public async Task<bool> TryCreateInitialAdminAsync(AppUser user, CancellationToken cancellationToken = default)
    {
        await using var conn = (Microsoft.Data.Sqlite.SqliteConnection)factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var tx = conn.BeginTransaction(deferred: false);
        await using var cmd = conn.CreateTextCommand(
            "INSERT INTO users (username, display_name, role, password_hash, security_stamp, is_active, created_at, updated_at) " +
            "SELECT @Username, @DisplayName, @Role, @Hash, @Stamp, 1, @Created, @Updated " +
            "WHERE NOT EXISTS (SELECT 1 FROM users) RETURNING id");
        cmd.Transaction = (Microsoft.Data.Sqlite.SqliteTransaction)tx;
        cmd.Parameters.AddWithValue("@Username", user.Username.Trim());
        cmd.Parameters.AddWithValue("@DisplayName", user.DisplayName.Trim());
        cmd.Parameters.AddWithValue("@Role", user.Role);
        cmd.Parameters.AddWithValue("@Hash", user.PasswordHash);
        cmd.Parameters.AddWithValue("@Stamp", user.SecurityStamp);
        cmd.Parameters.AddWithValue("@Created", ToDb(user.CreatedAt));
        cmd.Parameters.AddWithValue("@Updated", ToDb(user.UpdatedAt));
        var result = await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (result is null or DBNull)
        {
            await tx.RollbackAsync(cancellationToken).ConfigureAwait(false);
            return false;
        }
        user.Id = Convert.ToInt32(result);
        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    public async Task<FailedLoginState?> RecordFailedLoginAsync(int userId, DateTime nowUtc, int maxAttempts, TimeSpan lockoutDuration, CancellationToken cancellationToken = default)
    {
        var now = ToDb(nowUtc);
        var lockoutUntil = ToDb(nowUtc.Add(lockoutDuration));
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "UPDATE users SET " +
            "failed_attempts = CASE " +
            "  WHEN lockout_until IS NOT NULL AND lockout_until > @Now THEN failed_attempts " +
            "  WHEN lockout_until IS NOT NULL AND lockout_until <= @Now THEN 1 " +
            "  ELSE failed_attempts + 1 END, " +
            "lockout_until = CASE " +
            "  WHEN lockout_until IS NOT NULL AND lockout_until > @Now THEN lockout_until " +
            "  WHEN (CASE WHEN lockout_until IS NOT NULL THEN 1 ELSE failed_attempts + 1 END) >= @Max THEN @LockoutUntil " +
            "  ELSE NULL END, " +
            "updated_at = @Now " +
            "WHERE id = @Id RETURNING failed_attempts, lockout_until");
        cmd.Parameters.AddWithValue("@Now", now);
        cmd.Parameters.AddWithValue("@Max", maxAttempts);
        cmd.Parameters.AddWithValue("@LockoutUntil", lockoutUntil);
        cmd.Parameters.AddWithValue("@Id", userId);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) return null;
        var attempts = reader.GetInt32(0);
        DateTime? until = reader.IsDBNull(1) ? null : ParseUtc(reader.GetString(1));
        return new FailedLoginState(attempts, until, until.HasValue && until.Value > nowUtc);
    }

    public async Task<bool> TryCompleteSuccessfulLoginAsync(int userId, DateTime nowUtc, string expectedSecurityStamp, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "UPDATE users SET failed_attempts = 0, lockout_until = NULL, updated_at = @Now " +
            "WHERE id = @Id AND is_active = 1 AND security_stamp = @ExpectedSecurityStamp " +
            "AND (lockout_until IS NULL OR lockout_until <= @Now)");
        cmd.Parameters.AddWithValue("@Now", ToDb(nowUtc));
        cmd.Parameters.AddWithValue("@Id", userId);
        cmd.Parameters.AddWithValue("@ExpectedSecurityStamp", expectedSecurityStamp);
        return await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
    }

    public async Task<bool> ChangePasswordAsync(int userId, string newPasswordHash, string newSecurityStamp, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "UPDATE users SET password_hash = @Hash, security_stamp = @Stamp, failed_attempts = 0, lockout_until = NULL, updated_at = datetime('now') " +
            "WHERE id = @Id AND is_active = 1");
        cmd.Parameters.AddWithValue("@Hash", newPasswordHash);
        cmd.Parameters.AddWithValue("@Stamp", newSecurityStamp);
        cmd.Parameters.AddWithValue("@Id", userId);
        return await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
    }

    public async Task<bool> RotateSecurityStampAsync(int userId, string newSecurityStamp, CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand(
            "UPDATE users SET security_stamp = @Stamp, updated_at = datetime('now') WHERE id = @Id");
        cmd.Parameters.AddWithValue("@Stamp", newSecurityStamp);
        cmd.Parameters.AddWithValue("@Id", userId);
        return await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
    }

    public async Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT COUNT(*) FROM users");
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
    }
}

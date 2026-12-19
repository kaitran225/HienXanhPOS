namespace POS.Application.Security;

public static class UserRole
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Cashier = "Cashier";
    public static readonly string[] All = { Admin, Manager, Cashier };
    public static bool IsValid(string? role) => role is Admin or Manager or Cashier;
}

public sealed record AuthPolicy(int MaxFailedAttempts, TimeSpan LockoutDuration);
public sealed record LoginRequest(string Username, string Password);
public sealed record AuthenticatedUser(int Id, string Username, string DisplayName, string Role, string SecurityStamp);
public sealed record CreateAdminRequest(string Username, string Password, string? DisplayName = null);
public sealed record ChangePasswordRequest(int UserId, string CurrentPassword, string NewPassword);
public sealed record RegisterUserRequest(string Username, string DisplayName, string Role, string Password);

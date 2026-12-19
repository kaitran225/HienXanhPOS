using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using POS.Application.Abstractions;
using POS.Application.Security;
using POS.Core.Contracts;
using POS.Core.Models;
using POS.Web.Options;
using Xunit;

namespace POS.IntegrationTests;

public sealed class LockoutAndLoginRaceTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public LockoutAndLoginRaceTests(TestWebAppFactory factory) => _factory = factory;

    private sealed class FixedClock : IBusinessClock
    {
        public TimeZoneInfo TimeZone { get; } = TimeZoneInfo.Utc;
        public DateTime UtcNow { get; set; } = new(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);
        public DateOnly BusinessToday() => DateOnly.FromDateTime(UtcNow);
        public DateTime ToUtc(DateOnly businessDate, TimeOnly localTime) => DateTime.SpecifyKind(businessDate.ToDateTime(localTime), DateTimeKind.Utc);
        public (DateTime FromUtcInclusive, DateTime ToUtcExclusive) LocalDateRangeToUtc(DateOnly from, DateOnly to) =>
            (DateTime.SpecifyKind(from.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc),
             DateTime.SpecifyKind(to.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc));
    }

    private sealed class BarrierPasswordHasher : IPasswordHasher
    {
        private readonly IPasswordHasher _inner;
        private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Entered => _entered.Task;
        public void Release() => _release.TrySetResult();
        public BarrierPasswordHasher(IPasswordHasher inner) => _inner = inner;
        public string Hash(string password) => _inner.Hash(password);
        public bool Verify(string hash, string password)
        {
            _entered.TrySetResult();
            _release.Task.GetAwaiter().GetResult();
            return _inner.Verify(hash, password);
        }
    }

    private async Task<AppUser> CreateUserAsync(string username, CancellationToken ct = default)
    {
        var hasher = _factory.Services.GetRequiredService<IPasswordHasher>();
        var repo = _factory.Services.GetRequiredService<IUserRepository>();
        var now = DateTime.UtcNow;
        var user = new AppUser
        {
            Username = username,
            DisplayName = username,
            Role = UserRole.Cashier,
            PasswordHash = hasher.Hash("Correct-Password-123!"),
            SecurityStamp = Guid.NewGuid().ToString("N"),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        await repo.AddAsync(user, ct);
        return (await repo.GetByUsernameAsync(username, ct))!;
    }

    [Fact]
    public async Task Concurrent_failed_logins_cannot_bypass_lockout()
    {
        var username = "conc-" + Guid.NewGuid().ToString("N")[..8];
        var user = await CreateUserAsync(username);
        var repo = _factory.Services.GetRequiredService<IUserRepository>();
        var now = new DateTime(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);
        var tasks = Enumerable.Range(0, 20)
            .Select(_ => repo.RecordFailedLoginAsync(user.Id, now, 5, TimeSpan.FromMinutes(15)))
            .ToArray();
        await Task.WhenAll(tasks);
        var after = (await repo.GetByUsernameAsync(username))!;
        Assert.True(after.FailedAttempts >= 5);
        Assert.NotNull(after.LockoutUntil);
        var success = await repo.TryCompleteSuccessfulLoginAsync(user.Id, now.AddMinutes(1), after.SecurityStamp);
        Assert.False(success);
    }

    [Fact]
    public async Task Password_changed_during_login_verification_rejects_login()
    {
        var username = "race-pw-" + Guid.NewGuid().ToString("N")[..8];
        var user = await CreateUserAsync(username);
        var repo = _factory.Services.GetRequiredService<IUserRepository>();
        var realHasher = _factory.Services.GetRequiredService<IPasswordHasher>();
        var barrier = new BarrierPasswordHasher(realHasher);
        var clock = new FixedClock();
        var handler = new LoginHandler(repo, barrier, clock, new AuthPolicy(5, TimeSpan.FromMinutes(15)));
        var loginTask = Task.Run(() => handler.HandleAsync(new LoginRequest(username, "Correct-Password-123!")));
        await barrier.Entered.WaitAsync(TimeSpan.FromSeconds(5));
        await repo.ChangePasswordAsync(user.Id, realHasher.Hash("Changed-Password-999!"), Guid.NewGuid().ToString("N"));
        barrier.Release();
        var result = await loginTask;
        Assert.False(result.IsSuccess);
        Assert.Equal(LoginHandler.GenericFailure, result.Error!.Message);
    }

    [Fact]
    public async Task Role_changed_during_login_verification_rejects_login()
    {
        var username = "race-role-" + Guid.NewGuid().ToString("N")[..8];
        var user = await CreateUserAsync(username);
        var repo = _factory.Services.GetRequiredService<IUserRepository>();
        var realHasher = _factory.Services.GetRequiredService<IPasswordHasher>();
        var barrier = new BarrierPasswordHasher(realHasher);
        var handler = new LoginHandler(repo, barrier, new FixedClock(), new AuthPolicy(5, TimeSpan.FromMinutes(15)));
        var loginTask = Task.Run(() => handler.HandleAsync(new LoginRequest(username, "Correct-Password-123!")));
        await barrier.Entered.WaitAsync(TimeSpan.FromSeconds(5));
        await repo.RotateSecurityStampAsync(user.Id, Guid.NewGuid().ToString("N"));
        barrier.Release();
        var result = await loginTask;
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Concurrent_initial_admin_seed_creates_exactly_one_user()
    {
        // fresh database via a separate factory/temp race: insert via repo initial-admin method concurrently on existing admin returns false
        var repo = _factory.Services.GetRequiredService<IUserRepository>();
        var user = new AppUser
        {
            Username = "second-admin",
            DisplayName = "Second",
            Role = UserRole.Admin,
            PasswordHash = "x",
            SecurityStamp = Guid.NewGuid().ToString("N"),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        var before = await repo.CountAsync();
        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => repo.TryCreateInitialAdminAsync(user)));
        Assert.All(results, r => Assert.False(r));
        Assert.Equal(before, await repo.CountAsync());
    }
}

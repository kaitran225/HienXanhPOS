using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using POS.Application.Abstractions;
using POS.Application.Security;
using POS.Data.Repositories;
using POS.Web.Identity;
using POS.Web.Infrastructure.Authorization;
using POS.Web.Infrastructure.Time;
using POS.Web.Options;

namespace POS.Web.Hosting;

public static class AuthRegistration
{
    public static IServiceCollection AddPosAuth(this IServiceCollection services, IConfiguration configuration)
    {
        var auth = configuration.GetSection("Auth").Get<AuthOptions>() ?? new AuthOptions();
        services.AddSingleton<IUserRepository, UserRepository>();
        services.AddSingleton<IPasswordHasher, AspNetPasswordHasher>();
        services.AddSingleton<IBusinessClock, SystemBusinessClock>();
        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AuthOptions>>().Value;
            return new AuthPolicy(options.LockoutMaxAttempts, TimeSpan.FromMinutes(options.LockoutMinutes));
        });
        services.AddSingleton<LoginHandler>();
        services.AddSingleton<CreateInitialAdminHandler>();
        services.AddSingleton<ChangePasswordHandler>();
        services.AddSingleton<RegisterUserHandler>();
        services.AddSingleton<Infrastructure.Security.InitialAdminSeeder>();
        services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddFixedWindowLimiter("login", limiter =>
            {
                limiter.PermitLimit = 10;
                limiter.Window = TimeSpan.FromMinutes(1);
                limiter.QueueLimit = 0;
            });
            options.AddFixedWindowLimiter("admin", limiter =>
            {
                limiter.PermitLimit = 10;
                limiter.Window = TimeSpan.FromMinutes(1);
                limiter.QueueLimit = 0;
            });
            options.AddFixedWindowLimiter("music", limiter =>
            {
                limiter.PermitLimit = 3;
                limiter.Window = TimeSpan.FromMinutes(1);
                limiter.QueueLimit = 0;
            });
        });
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = string.IsNullOrWhiteSpace(auth.CookieName) ? "hx_auth" : auth.CookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = auth.CookieSecurityMode == "Always"
                    ? CookieSecurePolicy.Always
                    : CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = TimeSpan.FromHours(Math.Max(1, auth.SessionHours));
                options.SlidingExpiration = false;
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/AccessDenied";
                options.Events = new CookieAuthenticationEvents
                {
                    OnValidatePrincipal = ValidatePrincipalAsync,
                    OnRedirectToLogin = ctx => HandleRedirectAsync(ctx, StatusCodes.Status401Unauthorized, "Chưa đăng nhập.", "unauthorized"),
                    OnRedirectToAccessDenied = ctx => HandleRedirectAsync(ctx, StatusCodes.Status403Forbidden, "Bạn không có quyền truy cập.", "forbidden")
                };
            });
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            options.AddPolicy(PageAuthorizationConvention.AdminPolicy, policy => policy.RequireRole(UserRole.Admin));
            options.AddPolicy(PageAuthorizationConvention.ManagerPolicy, policy => policy.RequireRole(UserRole.Admin, UserRole.Manager));
        });
        return services;
    }

    private static async Task ValidatePrincipalAsync(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        var idValue = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = principal?.FindFirstValue(ClaimTypes.Role);
        var stamp = principal?.FindFirstValue("security_stamp");
        if (!int.TryParse(idValue, out var userId) || string.IsNullOrWhiteSpace(role) || string.IsNullOrWhiteSpace(stamp))
        {
            await RejectAsync(context);
            return;
        }
        var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
        var user = await users.GetByIdAsync(userId, context.HttpContext.RequestAborted).ConfigureAwait(false);
        if (user is null || !user.IsActive ||
            !string.Equals(user.Role, role, StringComparison.Ordinal) ||
            !string.Equals(user.SecurityStamp, stamp, StringComparison.Ordinal))
        {
            await RejectAsync(context);
        }
    }

    private static async Task RejectAsync(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme).ConfigureAwait(false);
    }

    private static Task HandleRedirectAsync(RedirectContext<CookieAuthenticationOptions> context, int status, string message, string code)
    {
        if (IsAjax(context.Request))
        {
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json; charset=utf-8";
            return context.Response.WriteAsync(JsonSerializer.Serialize(new { error = message, code }));
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    }

    private static bool IsAjax(HttpRequest request)
    {
        if (request.Path.StartsWithSegments("/api")) return true;
        if (string.Equals(request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)) return true;
        return request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
    }
}

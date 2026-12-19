using Microsoft.AspNetCore.RateLimiting;
using POS.Application.Abstractions;
using POS.Data.Repositories;
using POS.Web.Infrastructure.Time;

namespace POS.Web.Hosting;

public static class WebServicesRegistration
{
    public static IServiceCollection AddPosWebServices(this IServiceCollection services)
    {
        services.AddSingleton<IBusinessClock, SystemBusinessClock>();
        services.AddMemoryCache();
        services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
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
        return services;
    }
}

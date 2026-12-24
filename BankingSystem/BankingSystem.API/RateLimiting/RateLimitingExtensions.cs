using System.Security.Claims;
using System.Threading.RateLimiting;

namespace BankingSystem.API.RateLimiting
{
    public static class RateLimitingExtensions
    {
        public static IServiceCollection AddBankRateLimiting(this IServiceCollection services)
        {
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                // Per user once signed in: the website calls the API for everyone, so one address stands for many customers.
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                    RateLimitPartition.GetFixedWindowLimiter(UserKey(context), _ => PerMinute(100)));

                options.AddPolicy(RateLimitPolicies.Auth, context =>
                    RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => PerMinute(10)));

                options.AddPolicy(RateLimitPolicies.Sensitive, context =>
                    RateLimitPartition.GetFixedWindowLimiter(UserKey(context), _ => PerMinute(5)));

                options.AddPolicy(RateLimitPolicies.Transfer, context =>
                    RateLimitPartition.GetFixedWindowLimiter(UserKey(context), _ => PerMinute(10)));

                options.OnRejected = (context, _) =>
                {
                    var logger = context.HttpContext.RequestServices
                        .GetRequiredService<ILoggerFactory>()
                        .CreateLogger("BankingSystem.API.RateLimiting");

                    logger.LogWarning("Rate limit exceeded for {Method} {Path} from {RemoteIp}",
                        context.HttpContext.Request.Method,
                        context.HttpContext.Request.Path,
                        context.HttpContext.Connection.RemoteIpAddress);

                    return ValueTask.CompletedTask;
                };
            });

            return services;
        }

        private static FixedWindowRateLimiterOptions PerMinute(int permits) => new()
        {
            PermitLimit = permits,
            Window = TimeSpan.FromMinutes(1)
        };

        private static string ClientKey(HttpContext context) =>
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        private static string UserKey(HttpContext context) =>
            context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? ClientKey(context);
    }
}

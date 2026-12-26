using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace Library.Api.Security;

// Day 13 Step 7: settings for CORS and rate limiting, from configuration ("Security" section),
// so each environment (Development, Testing, Production) can use different values.
public class SecurityOptions
{
    public const string SectionName = "Security";

    // CORS: which WEBSITES (origins) may call this API from JavaScript in a browser.
    public string[] AllowedOrigins { get; set; } = [];

    // Rate limiting: each client may send PermitLimit requests per WindowSeconds.
    public int PermitLimit { get; set; } = 100;
    public int WindowSeconds { get; set; } = 60;
}

public static class SecuritySetup
{
    public const string FrontendCorsPolicy = "Frontend";

    public static IServiceCollection AddLibrarySecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SecurityOptions>(configuration.GetSection(SecurityOptions.SectionName));
        SecurityOptions settings = configuration.GetSection(SecurityOptions.SectionName).Get<SecurityOptions>() ?? new();

        // ── CORS (NestJS: app.enableCors({ origin: [...] })) ──
        // A BROWSER rule: a page on https://library-web.example may call us only if we say so.
        // It does NOT stop curl, Postman or another server: it is not authentication.
        services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy => policy
            .WithOrigins(settings.AllowedOrigins)          // exact origins, never "*" with credentials
            .WithMethods("GET", "POST", "PUT", "DELETE")
            .WithHeaders("Authorization", "Content-Type")
            .WithExposedHeaders("Location", "Retry-After")));   // let the browser's JS read these

        // ── RATE LIMITING (NestJS: @nestjs/throttler) ──
        // A FIXED WINDOW per client: e.g. 100 requests per 60 s. Request 101 → 429 Too Many Requests.
        // "Per client" = per logged-in user (token name), or per IP address when anonymous.
        services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                // Read the options per request (IOptions), so tests can change them with UseSetting.
                SecurityOptions current = httpContext.RequestServices.GetRequiredService<IOptions<SecurityOptions>>().Value;
                string clientKey = httpContext.User.Identity?.IsAuthenticated == true
                    ? $"user:{httpContext.User.Identity.Name}"
                    : $"ip:{httpContext.Connection.RemoteIpAddress}";

                return RateLimitPartition.GetFixedWindowLimiter(clientKey, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = current.PermitLimit,
                    Window = TimeSpan.FromSeconds(current.WindowSeconds),
                    QueueLimit = 0   // don't make requests wait: answer 429 right away
                });
            });

            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Same error format as everything else (Day 10): ProblemDetails + a Retry-After header.
            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                await context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new()
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails =
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Too many requests",
                        Detail = "You sent too many requests. Wait a moment and try again."
                    }
                });
            };
        });

        return services;
    }
}

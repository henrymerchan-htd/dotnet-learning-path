using Library.Application.Abstractions;
using Library.Infrastructure.Catalog;
using Library.Infrastructure.Data;
using Library.Infrastructure.Notifications;
using Library.Infrastructure.Queries;
using Library.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;

namespace Library.Infrastructure;

// Day 11: Infrastructure registers ITS OWN classes and plugs them into Application's sockets.
// Program.cs just calls:  builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
// This is the ONLY place that knows "ILibraryDbContext → LibraryDbContext", "IRepository<T> → EfRepository<T>".
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        // DATABASE (EF Core + SQL Server). The connection string lives in User Secrets
        // ("ConnectionStrings:Library"), never in appsettings.json.
        string connectionString = configuration.GetConnectionString("Library")
            ?? throw new InvalidOperationException("Connection string 'Library' is missing. Set it with dotnet user-secrets.");

        // AddDbContext registers LibraryDbContext as SCOPED: one per HTTP request.
        services.AddDbContext<LibraryDbContext>(options =>
        {
            options.UseSqlServer(connectionString);

            // Development only: real parameter values in the SQL log + detailed errors.
            if (environment.IsDevelopment())
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
        });

        // Day 14 Step 5: health check "sql" = "can I open a connection and run SELECT 1?"
        // (it uses this DbContext's connection string). Tag "ready": part of /health/ready only.
        services.AddHealthChecks()
            .AddDbContextCheck<LibraryDbContext>("sql", tags: ["ready"]);

        // THE SOCKET → THE PLUG.
        // "Whoever asks for ILibraryDbContext gets the LibraryDbContext of THIS request."
        // A factory (sp => ...) instead of AddScoped<ILibraryDbContext, LibraryDbContext>(): that
        // would create a SECOND DbContext per request, so LoanService (via the interface) and
        // EfRepository (via the class) would track different objects and save separately.
        services.AddScoped<ILibraryDbContext>(sp => sp.GetRequiredService<LibraryDbContext>());

        // Open generic: IRepository<Book> → EfRepository<Book>, IRepository<Loan> → EfRepository<Loan>...
        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));

        // The raw SQL report.
        services.AddScoped<IReportQueries, ReportQueries>();

        // Day 14: how reminders are "sent" (today: a log line). Singleton: it has no state.
        services.AddSingleton<IOverdueNotifier, LoggingOverdueNotifier>();

        // Day 14 Step 4: HybridCache = a two-level cache behind ONE API (GetOrCreateAsync).
        //   L1: this server's memory (always; nanoseconds)
        //   L2: a SHARED cache (Redis/SQL), only if an IDistributedCache is registered. We have
        //       none, so today it is memory only. Add Redis later = one line, NO code changes:
        //       services.AddStackExchangeRedisCache(o => o.Configuration = "...");
        // Default: entries live 5 minutes (a per-call option can change it).
        services.AddHybridCache(options =>
        {
            options.DefaultEntryOptions = new HybridCacheEntryOptions
            {
                Expiration = TimeSpan.FromMinutes(5),
                LocalCacheExpiration = TimeSpan.FromMinutes(5)
            };
        });

        // Day 14 Step 3: the Open Library HTTP client.
        // AddHttpClient<IBookCatalog, OpenLibraryCatalog> = a TYPED CLIENT: "whoever asks for IBookCatalog
        // gets an OpenLibraryCatalog with a ready HttpClient". The factory reuses the network
        // connections underneath (no `new HttpClient()` per call → no "socket exhaustion").
        var catalog = configuration.GetSection(BookCatalogOptions.SectionName).Get<BookCatalogOptions>() ?? new BookCatalogOptions();

        services.AddHttpClient<IBookCatalog, OpenLibraryCatalog>(client =>
            {
                client.BaseAddress = new Uri(catalog.BaseUrl);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(catalog.UserAgent);
            })
            // RESILIENCE = what to do when the other side is slow or broken. The "standard" handler
            // wraps EVERY call in 5 layers (outside → inside):
            //   1. rate limiter      max calls at the same time (protects US)
            //   2. total timeout     all tries together: give up after TotalTimeoutSeconds
            //   3. retry             500/502/503/504/408/429 or network error → try again
            //                        (exponential back-off + jitter: ~2s, ~4s, randomised)
            //   4. circuit breaker   too many failures → STOP calling for a while, fail instantly
            //   5. attempt timeout   ONE try: give up after AttemptTimeoutSeconds
            .AddStandardResilienceHandler(options =>
            {
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(catalog.AttemptTimeoutSeconds);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(catalog.TotalTimeoutSeconds);
                options.Retry.MaxRetryAttempts = catalog.MaxRetryAttempts;
                // The breaker looks at the last 30 s; it must be ≥ 2 × the attempt timeout (validated at startup).
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
                options.CircuitBreaker.MinimumThroughput = 5;    // judge only after 5 calls (default 100)
                options.CircuitBreaker.FailureRatio = 0.5;       // ≥ 50 % failed → open
                options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(15);
            });

        return services;
    }
}

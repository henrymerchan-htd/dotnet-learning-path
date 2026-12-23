using Library.Application.Abstractions;
using Library.Infrastructure.Data;
using Library.Infrastructure.Queries;
using Library.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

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

        return services;
    }
}

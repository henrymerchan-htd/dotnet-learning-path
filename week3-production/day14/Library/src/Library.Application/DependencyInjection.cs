using Library.Application.Queries;
using Library.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Library.Application;

// Day 11: each layer registers ITS OWN classes. Program.cs just calls
//   builder.Services.AddApplication();
// (NestJS: like a module's "providers" list.)
// "this IServiceCollection services" = an EXTENSION METHOD (Day 4): it looks like a method of
// IServiceCollection, so it reads naturally: services.AddApplication().
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Services (writes + rules). Scoped: one per HTTP request.
        services.AddScoped<IBookService, BookService>();
        services.AddScoped<ILoanService, LoanService>();
        services.AddScoped<IMemberService, MemberService>();
        services.AddScoped<IOverdueReminderService, OverdueReminderService>();   // Day 14
        services.AddScoped<IBookCatalogService, BookCatalogService>();           // Day 14 Step 3

        // Read-only query classes (LINQ over ILibraryDbContext).
        services.AddScoped<BookQueries>();
        services.AddScoped<MemberQueries>();
        services.AddScoped<LoanQueries>();

        return services;   // returning it allows chaining: services.AddApplication().AddInfrastructure(...)
    }
}

using Microsoft.AspNetCore.Authorization;

namespace Library.Api.Authorization;

public static class AuthorizationSetup
{
    // Day 13 Step 4: every policy in ONE place. (Same idea as AddApplication()/AddInfrastructure().)
    public static IServiceCollection AddLibraryAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            // A simple policy: "must have the Librarian role".
            // Could grow later (e.g. .RequireClaim("department", "library")) without touching controllers.
            options.AddPolicy(Policies.Librarian, policy => policy.RequireRole(Roles.Librarian));

            // A policy with a custom requirement; its handler needs the member id (a "resource").
            options.AddPolicy(Policies.ActForMember, policy =>
                policy.RequireAuthenticatedUser()
                      .AddRequirements(new SameMemberOrLibrarianRequirement()));
        });

        // The handler is found by DI. Singleton: it has no state.
        services.AddSingleton<IAuthorizationHandler, SameMemberOrLibrarianHandler>();

        return services;
    }
}

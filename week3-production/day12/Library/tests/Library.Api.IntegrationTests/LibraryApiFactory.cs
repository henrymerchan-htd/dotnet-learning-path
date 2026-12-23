using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Library.Api.IntegrationTests;

// Day 12 Step 5: WebApplicationFactory<Program> starts the WHOLE API (Program.cs, DI,
// middleware, controllers) IN MEMORY. No port, no Kestrel: requests go straight into the
// pipeline through a TestServer. (NestJS: Test.createTestingModule(...).createNestApplication()
// + supertest(app.getHttpServer()).)
//
// <Program> = "the app whose Program.cs to run". It points the factory at Library.Api.
public class LibraryApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // "Testing", not "Development": User Secrets (your real connection string) are only
        // loaded in Development, so tests never touch your dev database by accident.
        builder.UseEnvironment("Testing");

        // AddInfrastructure() needs a connection string. Step 5 tests never reach the database,
        // so this one points to a port where nothing listens (no password needed).
        // Step 6 replaces it with a real SQL Server in Docker (Testcontainers).
        builder.UseSetting("ConnectionStrings:Library",
            "Server=localhost,1;Database=NotUsed;Integrated Security=false;TrustServerCertificate=True;Connect Timeout=2");
    }
}

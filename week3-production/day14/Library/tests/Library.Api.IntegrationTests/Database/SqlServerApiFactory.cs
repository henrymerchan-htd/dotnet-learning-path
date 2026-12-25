using Library.Api.IntegrationTests.Authorization;
using Library.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace Library.Api.IntegrationTests.Database;

// Day 12 Step 6: the whole API + a REAL SQL Server, started by the tests themselves.
//
//   InitializeAsync:  1) docker run mssql (a NEW, empty server, random port)
//                     2) start the API pointing at it
//                     3) apply OUR migrations (tables, indexes, CHECKs, seed data)
//   ...all tests in the "Database" collection run...
//   DisposeAsync:     stop the API, delete the container (nothing left behind)
//
// IAsyncLifetime (xUnit) = async setup/teardown for a fixture. (Jest: async beforeAll / afterAll.)
public class SqlServerApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // The same image as docker-compose.yml, so it's already on your machine (no big download).
    // Testcontainers picks a free port and a throwaway sa password: nothing secret in the code.
    private readonly MsSqlContainer _sql = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public string ConnectionString => _sql.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _sql.StartAsync();   // waits until SQL Server really accepts connections

        // "Services" starts the in-memory API (ConfigureWebHost runs now, with the container's
        // connection string). Then we run the migrations like "dotnet ef database update".
        using IServiceScope scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        await db.Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");   // no User Secrets → never your dev database
        builder.UseSetting("ConnectionStrings:Library", ConnectionString);
        // Day 13 Step 7: a HIGH rate limit, so the normal tests (races send 20 requests at once)
        // never hit a random 429. RateLimitingTests sets a LOW limit on purpose.
        builder.UseSetting("Security:PermitLimit", "100000");
        // Day 14: the nightly job stays OFF in tests (a test calls the service when it wants a run).
        builder.UseSetting("OverdueReminders:Enabled", "false");
        builder.ConfigureTestServices(services => services.UseTestJwt());   // Day 13: trust test tokens
    }

    // WebApplicationFactory already has DisposeAsync (stops the API); we add "delete the container".
    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _sql.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}

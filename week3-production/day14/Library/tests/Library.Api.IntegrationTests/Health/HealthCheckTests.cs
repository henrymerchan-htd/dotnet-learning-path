using System.Net;
using System.Text.Json;
using Library.Api.BackgroundJobs;
using Library.Api.Health;
using Library.Api.IntegrationTests.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Library.Api.IntegrationTests.Health;

// Day 14 Step 5: LibraryApiFactory has NO database (its connection string points to port 1),
// which is exactly "SQL is down".
public class HealthWithoutDatabaseTests(LibraryApiFactory factory) : IClassFixture<LibraryApiFactory>
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Live_SqlDown_StillReturns200()
    {
        HttpResponseMessage response = await factory.CreateClient().GetAsync("/health/live", _ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);   // alive: restarting us would not fix SQL
    }

    [Fact]
    public async Task Ready_SqlDown_Returns503AndNamesTheFailingCheck()
    {
        HttpResponseMessage response = await factory.CreateClient().GetAsync("/health/ready", _ct);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("Unhealthy", await CheckStatusAsync(response, "sql"));
    }

    [Fact]
    public async Task HealthProbes_AreNotRateLimited()
    {
        HttpClient client = factory.WithWebHostBuilder(b => b.UseSetting("Security:PermitLimit", "2")).CreateClient();

        for (int i = 0; i < 10; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live", _ct)).StatusCode);
        }
    }

    internal static async Task<string?> CheckStatusAsync(HttpResponseMessage response, string checkName)
    {
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("checks").EnumerateArray()
            .Single(c => c.GetProperty("name").GetString() == checkName)
            .GetProperty("status").GetString();
    }
}

// With a REAL SQL Server (the shared Testcontainers database).
[Collection(DatabaseCollection.Name)]
public class HealthWithDatabaseTests(SqlServerApiFactory factory)
{
    [Fact]
    public async Task Ready_SqlUp_Returns200()
    {
        HttpResponseMessage response = await factory.CreateClient().GetAsync("/health/ready", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await HealthWithoutDatabaseTests.CheckStatusAsync(response, "sql"));
    }
}

// The custom check alone (no HTTP), like the Day 13 handler tests.
public class OverdueReminderJobHealthCheckTests
{
    private readonly OverdueReminderJobStatus _status = new();

    private Task<HealthCheckResult> CheckAsync() =>
        new OverdueReminderJobHealthCheck(_status).CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

    [Fact]
    public async Task NeverRun_IsHealthy() =>
        Assert.Equal(HealthStatus.Healthy, (await CheckAsync()).Status);

    [Fact]
    public async Task LastRunFailed_IsDegraded()
    {
        _status.RecordFailure(DateTimeOffset.UtcNow, "SqlException");

        HealthCheckResult result = await CheckAsync();

        Assert.Equal(HealthStatus.Degraded, result.Status);
        Assert.Contains("SqlException", result.Description);
    }

    [Fact]
    public async Task FailureThenSuccess_IsHealthyAgain()
    {
        _status.RecordFailure(DateTimeOffset.UtcNow, "SqlException");
        _status.RecordSuccess(DateTimeOffset.UtcNow);

        Assert.Equal(HealthStatus.Healthy, (await CheckAsync()).Status);
    }
}

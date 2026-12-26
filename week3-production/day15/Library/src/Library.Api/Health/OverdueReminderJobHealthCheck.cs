using Library.Api.BackgroundJobs;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Library.Api.Health;

// Day 14 Step 5: a CUSTOM health check. Implement IHealthCheck → return Healthy / Degraded / Unhealthy.
// (NestJS @nestjs/terminus: a class extending HealthIndicator.)
//
// Last run failed → DEGRADED, not Unhealthy: the API still answers every request fine; only the
// nightly reminders are behind. Degraded = "200, but look at me" on a dashboard.
public class OverdueReminderJobHealthCheck(OverdueReminderJobStatus status) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var (lastRunAt, succeeded, error) = status.Snapshot();
        var data = new Dictionary<string, object> { ["lastRunAt"] = lastRunAt?.ToString("O") ?? "never" };

        HealthCheckResult result = succeeded
            ? HealthCheckResult.Healthy(lastRunAt is null ? "Not run yet" : "Last run succeeded", data)
            : HealthCheckResult.Degraded($"Last run failed: {error}", data: data);

        return Task.FromResult(result);
    }
}

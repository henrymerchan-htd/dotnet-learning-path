using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Library.Api.Health;

// Day 14 Step 5: the default health answer is the plain text "Healthy". This writes JSON with
// every check, for humans and dashboards:
//   { "status": "Healthy", "totalDurationMs": 12.3,
//     "checks": [ { "name": "sql", "status": "Healthy", "durationMs": 11.9, ... } ] }
// No exception messages or stack traces: the endpoint is public.
public static class HealthResponseWriter
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping   // "+00:00", not "\u002B00:00" (safe: JSON, not HTML)
    };

    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";

        var body = new
        {
            status = report.Status.ToString(),
            totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 1),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                durationMs = Math.Round(e.Value.Duration.TotalMilliseconds, 1),
                tags = e.Value.Tags,
                data = e.Value.Data
            })
        };

        return context.Response.WriteAsync(JsonSerializer.Serialize(body, Json));
    }
}

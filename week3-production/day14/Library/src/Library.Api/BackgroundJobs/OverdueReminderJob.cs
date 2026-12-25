using Library.Application.Common;
using Library.Application.Options;
using Library.Application.Services;
using Microsoft.Extensions.Options;

namespace Library.Api.BackgroundJobs;

// Day 14: a BACKGROUND SERVICE = code that runs INSIDE the API process, next to the HTTP requests,
// for the whole life of the app. (NestJS: @nestjs/schedule + @Cron('0 2 * * *').)
//
//   app starts → ExecuteAsync starts (in the background, it doesn't block startup)
//     loop: wait until 02:00 UTC → do the work → wait again...
//   app stops (Ctrl+C, docker stop) → stoppingToken is cancelled → the loop ends cleanly
//
// This class only decides WHEN. The work (WHAT) is IOverdueReminderService in Application.
public class OverdueReminderJob : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _time;
    private readonly IOptionsMonitor<OverdueReminderOptions> _options;
    private readonly ILogger<OverdueReminderJob> _logger;
    private readonly OverdueReminderJobStatus _status;   // Day 14 Step 5: read by the health check

    // A hosted service is a SINGLETON (one for the whole app). It must NOT take scoped things
    // (DbContext, services) in its constructor: there is no HTTP request, so no scope.
    // Instead it gets IServiceScopeFactory and opens a fresh scope for each run (see RunOnceAsync).
    public OverdueReminderJob(
        IServiceScopeFactory scopeFactory,
        TimeProvider time,
        IOptionsMonitor<OverdueReminderOptions> options,
        ILogger<OverdueReminderJob> logger,
        OverdueReminderJobStatus status)
    {
        _status = status;
        _scopeFactory = scopeFactory;
        _time = time;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.CurrentValue.Enabled)
        {
            _logger.LogInformation("Overdue reminder job is disabled");
            return;
        }

        if (_options.CurrentValue.RunOnStartup)
        {
            await RunOnceAsync(stoppingToken);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            TimeSpan delay = DailySchedule.DelayUntilNext(_time.GetUtcNow(), _options.CurrentValue.RunAtUtc);
            _logger.LogInformation("Next overdue reminder run in {Delay:hh\\:mm\\:ss}", delay);

            try
            {
                // Waits using OUR TimeProvider (so tests could fast-forward it). Ctrl+C → throws.
                await Task.Delay(delay, _time, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;   // the app is stopping: leave quietly
            }

            await RunOnceAsync(stoppingToken);
        }
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            // A new scope = like a new HTTP request: a fresh DbContext, disposed at the end.
            // One long-lived DbContext would grow forever and hold stale data.
            await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
            var reminders = scope.ServiceProvider.GetRequiredService<IOverdueReminderService>();
            await reminders.SendRemindersAsync(stoppingToken);
            _status.RecordSuccess(_time.GetUtcNow());
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // stopping: fine
        }
        catch (Exception ex)
        {
            // VERY important: an exception that escapes ExecuteAsync STOPS THE WHOLE API (.NET 8+
            // default). The database being down at 2 AM must not kill the web server: log, retry tomorrow.
            _logger.LogError(ex, "Overdue reminder run failed; will retry at the next run");
            _status.RecordFailure(_time.GetUtcNow(), ex.GetType().Name);   // the type only: no secrets in /health
        }
    }
}

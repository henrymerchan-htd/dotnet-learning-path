using Library.Api.BackgroundJobs;
using Library.Application.Options;
using Library.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Library.Api.IntegrationTests.Jobs;

// Day 14 Step 8: the BackgroundService itself (the WHEN), with no web server and no database.
// The work is a fake; the clock is fake, so "wait until 02:00" takes milliseconds.
public sealed class OverdueReminderJobTests : IAsyncDisposable
{
    // Read the token WHEN USED, not once in the constructor: with [Fact(Timeout = ...)] xUnit creates
    // the token that fires at the timeout for the test METHOD (analyzer xUnit1069).
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 25, 1, 0, 0, TimeSpan.Zero));   // 01:00 UTC
    private readonly IOverdueReminderService _work = Substitute.For<IOverdueReminderService>();
    private readonly ILogger<OverdueReminderJob> _logger = Substitute.For<ILogger<OverdueReminderJob>>();
    private readonly OverdueReminderJobStatus _status = new();
    private OverdueReminderJob? _job;

    private async Task StartJobAsync(CancellationToken ct, bool enabled = true, bool runOnStartup = false)
    {
        // The job gets the work through a SCOPE, exactly like in the real app.
        ServiceProvider services = new ServiceCollection().AddScoped(_ => _work).BuildServiceProvider();
        var options = Substitute.For<IOptionsMonitor<OverdueReminderOptions>>();
        options.CurrentValue.Returns(new OverdueReminderOptions { Enabled = enabled, RunOnStartup = runOnStartup, RunAtUtc = new(2, 0) });

        _job = new OverdueReminderJob(services.GetRequiredService<IServiceScopeFactory>(), _clock, options, _logger, _status);
        await _job.StartAsync(ct);
    }

    // The job logs "Next overdue reminder run in ..." right before it starts waiting.
    // Waiting for that log line = knowing the job is now ASLEEP on our fake clock.
    private async Task WaitUntilSleepingAsync(int times)
    {
        for (int i = 0; i < 500 && LogCount("Next overdue reminder run") < times; i++)
        {
            await Task.Delay(10, Ct);
        }
        Assert.Equal(times, LogCount("Next overdue reminder run"));
    }

    private int LogCount(string text) =>
        _logger.ReceivedCalls().Count(c => c.GetMethodInfo().Name == "Log" && c.GetArguments()[2]?.ToString()?.Contains(text) == true);

    private async Task WaitForRunsAsync(int expected)
    {
        for (int i = 0; i < 500 && _work.ReceivedCalls().Count() < expected; i++)
        {
            await Task.Delay(10, Ct);
        }
        Assert.Equal(expected, _work.ReceivedCalls().Count());
    }

    [Fact(Timeout = 10_000)]   // a broken schedule could loop forever: FAIL after 10 s instead of hanging the run
    public async Task RunsAtTwoAmUtc_ThenEveryDay()
    {
        await StartJobAsync(TestContext.Current.CancellationToken);
        await WaitUntilSleepingAsync(1);

        _clock.Advance(TimeSpan.FromMinutes(59));          // 01:59 → not yet
        await Task.Delay(50, Ct);
        Assert.Empty(_work.ReceivedCalls());

        _clock.Advance(TimeSpan.FromMinutes(1));           // 02:00 → run #1
        await WaitForRunsAsync(1);
        await WaitUntilSleepingAsync(2);

        _clock.Advance(TimeSpan.FromDays(1));              // next night → run #2
        await WaitForRunsAsync(2);
    }

    [Fact(Timeout = 10_000)]
    public async Task WorkThrows_TheJobSurvives_AndHealthSaysDegraded()
    {
        _work.SendRemindersAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("SQL is down"));

        await StartJobAsync(TestContext.Current.CancellationToken, runOnStartup: true);
        await WaitUntilSleepingAsync(1);                    // it reached the loop AFTER the failure

        Assert.False(_job!.ExecuteTask!.IsCompleted);      // still alive (an escaped exception would stop the app)
        var (_, succeeded, error) = _status.Snapshot();
        Assert.False(succeeded);
        Assert.Equal(nameof(InvalidOperationException), error);
    }

    [Fact(Timeout = 10_000)]
    public async Task Disabled_NeverRuns()
    {
        await StartJobAsync(TestContext.Current.CancellationToken, enabled: false, runOnStartup: true);

        // .NET 10: StartAsync runs ExecuteAsync on a BACKGROUND thread, so wait for it to end
        // (with a limit). Disabled → it ends almost at once, by itself, without being stopped.
        await _job!.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5), Ct);
        _clock.Advance(TimeSpan.FromDays(2));
        Assert.Empty(_work.ReceivedCalls());
    }

    public async ValueTask DisposeAsync()
    {
        if (_job is not null)
        {
            await _job.StopAsync(CancellationToken.None);   // cancels stoppingToken → the loop ends
            _job.Dispose();
        }
    }
}

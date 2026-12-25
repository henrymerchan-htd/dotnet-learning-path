namespace Library.Api.BackgroundJobs;

// Day 14 Step 5: the job's "last run" notebook. A SINGLETON: the job WRITES to it after every run,
// the health check READS it. (Two threads → a lock, so nobody reads a half-written state.)
public class OverdueReminderJobStatus
{
    private readonly Lock _lock = new();
    private DateTimeOffset? _lastRunAt;
    private bool _lastRunSucceeded = true;
    private string? _lastError;

    public void RecordSuccess(DateTimeOffset at)
    {
        lock (_lock) { _lastRunAt = at; _lastRunSucceeded = true; _lastError = null; }
    }

    public void RecordFailure(DateTimeOffset at, string error)
    {
        lock (_lock) { _lastRunAt = at; _lastRunSucceeded = false; _lastError = error; }
    }

    public (DateTimeOffset? LastRunAt, bool LastRunSucceeded, string? LastError) Snapshot()
    {
        lock (_lock) { return (_lastRunAt, _lastRunSucceeded, _lastError); }
    }
}

namespace Library.Application.Services;

// Day 14: the WORK of the nightly job, separate from the scheduling (OverdueReminderJob in Api).
// The job only decides WHEN; this decides WHAT. So the same work can run from the timer,
// from a "run now" endpoint, or from a test, without waiting for 2 AM.
public interface IOverdueReminderService
{
    // Returns how many reminders were sent.
    Task<int> SendRemindersAsync(CancellationToken cancellationToken);
}

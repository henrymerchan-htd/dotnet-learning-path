using Library.Application.Abstractions;
using Library.Application.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Library.Application.Services;

// Day 14: finds overdue loans that have NOT had a reminder yet, and sends ONE reminder each.
//
//   overdue = not returned (ReturnedAt IS NULL) AND DueAt < now
//   "not reminded yet" = OverdueNoticeSentAt IS NULL
//
// Idempotent: run it 1 time or 100 times a night, each overdue loan gets exactly one reminder.
public class OverdueReminderService : IOverdueReminderService
{
    private readonly ILibraryDbContext _db;
    private readonly IOverdueNotifier _notifier;
    private readonly TimeProvider _time;
    private readonly OverdueReminderOptions _options;
    private readonly ILogger<OverdueReminderService> _logger;

    public OverdueReminderService(
        ILibraryDbContext db,
        IOverdueNotifier notifier,
        TimeProvider time,
        IOptions<OverdueReminderOptions> options,
        ILogger<OverdueReminderService> logger)
    {
        _db = db;
        _notifier = notifier;
        _time = time;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<int> SendRemindersAsync(CancellationToken cancellationToken)
    {
        DateTime now = _time.GetUtcNow().UtcDateTime;
        int sent = 0;
        int lastId = 0;   // "keyset paging": continue AFTER the last loan we looked at

        while (true)
        {
            // 1) One batch of candidates, with everything the reminder needs (JOINs, no tracking).
            List<OverdueNotice> batch = await _db.Loans
                .AsNoTracking()
                .Where(l => l.ReturnedAt == null
                         && l.DueAt < now
                         && l.OverdueNoticeSentAt == null
                         && l.Id > lastId)
                .OrderBy(l => l.Id)
                .Take(_options.BatchSize)
                .Select(l => new OverdueNotice(l.Id, l.MemberId, l.Member.Name, l.Member.Email, l.Book.Title, l.DueAt))
                .ToListAsync(cancellationToken);

            if (batch.Count == 0)
            {
                break;
            }

            foreach (OverdueNotice notice in batch)
            {
                lastId = notice.LoanId;

                // 2) CLAIM the loan first (the same trick as borrowing a book on Day 9):
                //    UPDATE Loans SET OverdueNoticeSentAt = @now
                //    WHERE Id = @id AND OverdueNoticeSentAt IS NULL AND ReturnedAt IS NULL
                //    1 row = it's ours. 0 rows = another copy of the API (or the "run now"
                //    endpoint) already claimed it, or the book came back a second ago → skip.
                int claimed = await _db.Loans
                    .Where(l => l.Id == notice.LoanId && l.OverdueNoticeSentAt == null && l.ReturnedAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(l => l.OverdueNoticeSentAt, now), cancellationToken);

                if (claimed == 0)
                {
                    continue;
                }

                // 3) Send. Claim-then-send = "AT MOST once": if sending crashes now, this member gets
                //    no reminder (we log it). Send-then-claim would be "at least once" (maybe two
                //    reminders). For a polite reminder, missing one is better than spamming.
                try
                {
                    await _notifier.NotifyAsync(notice, cancellationToken);
                    sent++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Could not send the overdue reminder for loan {LoanId}", notice.LoanId);
                }
            }
        }

        _logger.LogInformation("Overdue reminders: {Sent} sent", sent);
        return sent;
    }
}

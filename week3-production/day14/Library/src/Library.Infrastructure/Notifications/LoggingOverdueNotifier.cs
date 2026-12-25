using Library.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Notifications;

// Day 14: the "plug" for IOverdueNotifier. A learning stand-in: it writes a log line instead of
// sending an email. A real one would call SendGrid / Azure Communication Services / a queue.
// The member's email is NOT logged: emails are personal data, logs are read by many people.
public class LoggingOverdueNotifier : IOverdueNotifier
{
    private readonly ILogger<LoggingOverdueNotifier> _logger;

    public LoggingOverdueNotifier(ILogger<LoggingOverdueNotifier> logger) => _logger = logger;

    public Task NotifyAsync(OverdueNotice notice, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "📬 Reminder for loan {LoanId}: member {MemberId}, '{BookTitle}' was due {DueAt:yyyy-MM-dd}",
            notice.LoanId, notice.MemberId, notice.BookTitle, notice.DueAt);
        return Task.CompletedTask;
    }
}

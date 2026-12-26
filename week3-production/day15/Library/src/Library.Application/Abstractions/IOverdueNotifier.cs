namespace Library.Application.Abstractions;

// Day 14: "send a reminder to a member". Application says WHAT it needs (a socket, Day 11);
// Infrastructure decides HOW (today: write a log line; in a real app: email, SMS, a queue...).
// Swapping the email provider later never touches the job or the rules.
public interface IOverdueNotifier
{
    Task NotifyAsync(OverdueNotice notice, CancellationToken cancellationToken);
}

// Everything a reminder needs, loaded in ONE query (no lazy loading inside a loop).
public record OverdueNotice(
    int LoanId,
    int MemberId,
    string MemberName,
    string MemberEmail,
    string BookTitle,
    DateTime DueAt);

namespace Library.Domain.Entities;

// One borrowing: which member took which book, when, and whether it came back.
// It is the "many" side of two one-to-many relationships, so it holds TWO foreign keys.
public class Loan : IEntity
{
    public int Id { get; set; }

    public int BookId { get; set; }
    public Book Book { get; set; } = null!;   // null! = "it's filled when loaded; trust me, it's not null"

    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;

    public DateTime LoanedAt { get; set; }      // UTC
    public DateTime DueAt { get; set; }         // UTC
    public DateTime? ReturnedAt { get; set; }   // null = not returned yet

    // Day 14: when the nightly job sent the "your book is overdue" reminder (UTC).
    // null = no reminder yet. It makes the job IDEMPOTENT: running it twice sends ONE reminder.
    public DateTime? OverdueNoticeSentAt { get; set; }
}

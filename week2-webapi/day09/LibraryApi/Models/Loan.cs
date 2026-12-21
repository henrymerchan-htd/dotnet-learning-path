namespace LibraryApi.Models;

// One borrowing: which member took which book, when, and whether it came back.
// It sits on the "many" side of two one-to-many relationships, so it holds TWO foreign keys.
public class Loan : IEntity
{
    public int Id { get; set; }

    // Foreign key + navigation to Book. EF links them by name: "Book" + "Id" = BookId.
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;   // null! = "EF fills this; trust me, it's not null"

    // Foreign key + navigation to Member.
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;

    public DateTime LoanedAt { get; set; }      // UTC
    public DateTime DueAt { get; set; }         // UTC
    public DateTime? ReturnedAt { get; set; }   // null = not returned yet (nullable → NULL column)
}

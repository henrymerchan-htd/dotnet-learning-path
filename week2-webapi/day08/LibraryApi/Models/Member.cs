namespace LibraryApi.Models;

// A library member (a person who borrows books).
public class Member : IEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;   // unique (see MemberConfiguration)

    public DateTime JoinedAt { get; set; }               // stored in UTC

    // One-to-many: one member → many loans. The "many" side (Loan) holds the foreign key.
    public List<Loan> Loans { get; set; } = [];
}

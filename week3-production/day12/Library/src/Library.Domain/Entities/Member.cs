namespace Library.Domain.Entities;

// A library member (a person who borrows books).
public class Member : IEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;   // unique (enforced by the database, Infrastructure)

    public DateTime JoinedAt { get; set; }               // UTC

    // One-to-many: one member → many loans (Loan holds MemberId).
    public List<Loan> Loans { get; set; } = [];
}

namespace Library.Domain.Entities;

// DOMAIN = what things ARE. This class knows nothing about databases, EF Core or HTTP:
// no [Table], no DbContext, no JSON attributes. Those details live in the outer layers
// (Infrastructure/Data/Configurations maps it to SQL Server).
public class Book : IEntity
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    public int Year { get; set; }

    public bool IsAvailable { get; set; } = true;

    // ── Navigation properties ──────────────────────────────────────────────
    // Links to related objects (not plain values). A book has a history of loans
    // and belongs to several genres.

    // One-to-many: one book → many loans over time (Loan holds BookId).
    public List<Loan> Loans { get; set; } = [];

    // Many-to-many: one book → many genres, one genre → many books.
    public List<Genre> Genres { get; set; } = [];
}

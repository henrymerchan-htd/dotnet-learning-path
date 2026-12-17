namespace LibraryApi.Models;

public class Book : IEntity
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    public int Year { get; set; }

    public bool IsAvailable { get; set; } = true;

    // ── Navigation properties (Day 8, Step 7) ──────────────────────────────
    // They are NOT columns. They let you move from a book to its related rows in C#.
    // EF only fills them when you ask (.Include(b => b.Loans)); otherwise they stay empty.

    // One-to-many: one book → many loans over time (Loan has the BookId foreign key).
    public List<Loan> Loans { get; set; } = [];

    // Many-to-many: one book → many genres, one genre → many books (join table BookGenres).
    public List<Genre> Genres { get; set; } = [];
}

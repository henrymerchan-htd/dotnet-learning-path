namespace Library.Application.Dtos;

// One row of the "most borrowed books" report (GET /api/reports/most-borrowed).
// Filled from RAW SQL by Database.SqlQuery<T>: EF matches each SQL column to a property
// BY NAME (column "TimesBorrowed" → property TimesBorrowed). It is NOT an entity: no table, no Id.
// A class with init properties (not a positional record): EF sets the properties one by one.
public class MostBorrowedBookRow
{
    public int Rank { get; init; }
    public int BookId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Author { get; init; } = string.Empty;
    public int TimesBorrowed { get; init; }
    public DateTime LastBorrowedAt { get; init; }
}

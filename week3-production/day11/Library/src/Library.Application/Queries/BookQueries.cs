using Library.Application.Abstractions;
using Library.Application.Dtos;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Queries;

// The two ways to load RELATED data. Used by GET /api/books/{id}/details?strategy=...
public enum LoadStrategy
{
    Select,    // projection: the database returns only the needed columns (the default)
    Include    // load whole entities + their related entities, then map in C#
}

// READ-ONLY queries for books that need related data (Genres, Loans, Members).
// The generic IRepository<T> can't express "include this, then that", so query classes like
// this one use ILibraryDbContext (Day 11: the contract, not the real DbContext). Registered as Scoped (it holds the Scoped DbContext).
public class BookQueries
{
    private readonly ILibraryDbContext _db;

    public BookQueries(ILibraryDbContext db)
    {
        _db = db;
    }

    public Task<BookDetailsResponse?> GetDetailsAsync(
        int id, LoadStrategy strategy, CancellationToken cancellationToken = default)
    {
        return strategy == LoadStrategy.Include
            ? GetDetailsWithIncludeAsync(id, cancellationToken)
            : GetDetailsWithSelectAsync(id, cancellationToken);
    }

    // ── Way 1: Include / ThenInclude ─────────────────────────────────────
    // "Bring the Book, AND its Genres, AND its Loans, AND each loan's Member."
    // EF loads FULL entities (every column), then we map them to the DTO in C#.
    private async Task<BookDetailsResponse?> GetDetailsWithIncludeAsync(int id, CancellationToken cancellationToken)
    {
        Book? book = await _db.Books
            .AsNoTracking()                       // read-only: don't track all these objects
            .Include(b => b.Genres)               // Book → Genres (many-to-many, via BookGenres)
            .Include(b => b.Loans)                // Book → Loans (one-to-many)
                .ThenInclude(loan => loan.Member) //        Loan → Member (one level deeper)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

        if (book is null)
        {
            return null;
        }

        // Mapping in C# (in memory), after the data arrived.
        return new BookDetailsResponse(
            book.Id, book.Title, book.Author, book.Year, book.IsAvailable,
            book.Genres.OrderBy(g => g.Name).Select(g => g.Name).ToList(),
            book.Loans
                .OrderByDescending(l => l.LoanedAt)
                .Select(l => new BookLoanResponse(l.Id, l.Member.Name, l.LoanedAt, l.DueAt, l.ReturnedAt))
                .ToList());
    }

    // ── Way 2: Select (projection) ───────────────────────────────────────
    // "Give me exactly these values." No Include needed: using b.Genres or l.Member.Name
    // INSIDE a Select tells EF to join those tables, and only the used columns are read.
    private async Task<BookDetailsResponse?> GetDetailsWithSelectAsync(int id, CancellationToken cancellationToken)
    {
        return await _db.Books
            .Where(b => b.Id == id)
            .Select(b => new BookDetailsResponse(
                b.Id, b.Title, b.Author, b.Year, b.IsAvailable,
                b.Genres.OrderBy(g => g.Name).Select(g => g.Name).ToList(),
                b.Loans
                    .OrderByDescending(l => l.LoanedAt)
                    .Select(l => new BookLoanResponse(l.Id, l.Member.Name, l.LoanedAt, l.DueAt, l.ReturnedAt))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);
    }

    // ── Step 4: the N+1 problem ──────────────────────────────────────────
    // GET /api/books/with-genres              → fixed version (1 query)
    // GET /api/books/with-genres?naive=true   → N+1 version (1 + one query PER book)
    public Task<List<BookWithGenresResponse>> GetAllWithGenresAsync(
        bool naive, CancellationToken cancellationToken = default)
    {
        return naive
            ? GetAllWithGenresNaiveAsync(cancellationToken)
            : GetAllWithGenresFixedAsync(cancellationToken);
    }

    // ❌ WRONG: 1 query for the list + 1 query for EACH book's genres = N+1 queries.
    // 4 books → 5 queries. 1,000 books → 1,001 queries (1,001 round trips to SQL Server).
    private async Task<List<BookWithGenresResponse>> GetAllWithGenresNaiveAsync(CancellationToken cancellationToken)
    {
        // Query "1": all the books (no genres).
        List<Book> books = await _db.Books
            .AsNoTracking()
            .OrderBy(b => b.Id)
            .ToListAsync(cancellationToken);

        var result = new List<BookWithGenresResponse>();

        foreach (Book book in books)
        {
            // Query "N": a database call INSIDE a loop. This is the smell.
            List<string> genres = await _db.Genres
                .Where(g => g.Books.Any(b => b.Id == book.Id))
                .OrderBy(g => g.Name)
                .Select(g => g.Name)
                .ToListAsync(cancellationToken);

            result.Add(new BookWithGenresResponse(book.Id, book.Title, book.Author, genres));
        }

        return result;
    }

    // ✅ FIXED: one projection. EF builds ONE SQL query with a JOIN, whatever the number of books.
    private Task<List<BookWithGenresResponse>> GetAllWithGenresFixedAsync(CancellationToken cancellationToken)
    {
        return _db.Books
            .OrderBy(b => b.Id)
            .Select(b => new BookWithGenresResponse(
                b.Id, b.Title, b.Author,
                b.Genres.OrderBy(g => g.Name).Select(g => g.Name).ToList()))
            .ToListAsync(cancellationToken);
    }
}

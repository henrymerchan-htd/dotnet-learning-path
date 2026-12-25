using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Dtos;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace Library.Application.Services;

public enum BookCatalogStatus { Found, BookNotFound, NotInCatalog, CatalogUnavailable }

public record BookCatalogResult(BookCatalogStatus Status, BookCatalogResponse? Response = null);

public interface IBookCatalogService
{
    Task<BookCatalogResult> GetAsync(int bookId, CancellationToken cancellationToken);
}

// Day 14 Step 3: OUR database first (does book 3 exist?), then the OUTSIDE catalog.
// Each failure is a different answer for the client: 404 book, 404 catalog, 503 catalog down.
// Day 14 Step 4: the catalog answer is CACHED for a day (book data almost never changes, and
// each call costs ~1.5 s + Open Library's goodwill).
public class BookCatalogService : IBookCatalogService
{
    // Catalog entries live longer than the default 5 minutes.
    private static readonly HybridCacheEntryOptions CatalogEntryOptions = new()
    {
        Expiration = TimeSpan.FromHours(24),            // the shared cache (L2, e.g. Redis), if there is one
        LocalCacheExpiration = TimeSpan.FromHours(24)   // this server's memory (L1)
    };

    private readonly ILibraryDbContext _db;
    private readonly IBookCatalog _catalog;
    private readonly HybridCache _cache;

    public BookCatalogService(ILibraryDbContext db, IBookCatalog catalog, HybridCache cache)
    {
        _db = db;
        _catalog = catalog;
        _cache = cache;
    }

    public async Task<BookCatalogResult> GetAsync(int bookId, CancellationToken cancellationToken)
    {
        Book? book = await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bookId, cancellationToken);
        if (book is null)
        {
            return new BookCatalogResult(BookCatalogStatus.BookNotFound);
        }

        CatalogLookup lookup;
        try
        {
            lookup = await _cache.GetOrCreateAsync(
                CacheKeys.Catalog(book.Title, book.Author),
                async ct =>
                {
                    CatalogLookup fresh = await _catalog.FindAsync(book.Title, book.Author, ct);

                    // Cache "found" and "not found" (real answers). NEVER cache "unavailable":
                    // Open Library being down for 10 seconds must not mean "no cover" for 24 hours.
                    // Throwing is HybridCache's way to say "don't store this".
                    return fresh.Status == CatalogLookupStatus.Unavailable
                        ? throw new CatalogUnavailableException()
                        : fresh;
                },
                CatalogEntryOptions,
                tags: [CacheKeys.CatalogTag],
                cancellationToken: cancellationToken);
        }
        catch (CatalogUnavailableException)
        {
            lookup = CatalogLookup.Unavailable;
        }

        return lookup.Status switch
        {
            CatalogLookupStatus.Found => new BookCatalogResult(
                BookCatalogStatus.Found,
                new BookCatalogResponse(book.Id, book.Title, book.Author, lookup.Entry!)),
            CatalogLookupStatus.NotFound => new BookCatalogResult(BookCatalogStatus.NotInCatalog),
            _ => new BookCatalogResult(BookCatalogStatus.CatalogUnavailable)
        };
    }

    private sealed class CatalogUnavailableException : Exception;
}

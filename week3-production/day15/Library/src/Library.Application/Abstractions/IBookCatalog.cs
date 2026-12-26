namespace Library.Application.Abstractions;

// Day 14 Step 3: an OUTSIDE book catalog (today: Open Library). Application only knows this
// contract; Infrastructure has the HTTP code (OpenLibraryCatalog). Tests can fake it.
public interface IBookCatalog
{
    Task<CatalogLookup> FindAsync(string title, string author, CancellationToken cancellationToken);
}

public enum CatalogLookupStatus
{
    Found,
    NotFound,      // the catalog answered: "no such book"
    Unavailable    // the catalog is down / too slow / circuit open: "I don't know right now"
}

// Found → Entry has the data. NotFound / Unavailable → Entry is null.
public record CatalogLookup(CatalogLookupStatus Status, CatalogEntry? Entry = null)
{
    public static readonly CatalogLookup NotFound = new(CatalogLookupStatus.NotFound);
    public static readonly CatalogLookup Unavailable = new(CatalogLookupStatus.Unavailable);
}

public record CatalogEntry(
    string WorkKey,                    // "/works/OL4464385W"
    string Title,
    IReadOnlyList<string> Authors,
    int? FirstPublishYear,
    int EditionCount,
    string? CoverUrl,
    IReadOnlyList<string> Subjects);

namespace Library.Application.Common;

// Day 14 Step 4: every cache key in ONE place. A typo in a key = a cache you never invalidate.
public static class CacheKeys
{
    public static string Book(int id) => $"book:{id}";

    // Keyed by WHAT we ask Open Library (title + author), not by our book id: if a librarian edits
    // the title, the new title simply gets a new key, so nothing has to be invalidated.
    public static string Catalog(string title, string author) =>
        $"catalog:{title.Trim().ToLowerInvariant()}|{author.Trim().ToLowerInvariant()}";

    // Tags = labels on entries, so a GROUP can be removed at once: RemoveByTagAsync("catalog").
    public const string BooksTag = "books";
    public const string CatalogTag = "catalog";
}

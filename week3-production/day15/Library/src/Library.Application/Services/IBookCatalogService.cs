namespace Library.Application.Services;

// Day 14 Step 3: book + Open Library data. Day 15: moved to its own file, like IBookService.cs.
public interface IBookCatalogService
{
    Task<BookCatalogResult> GetAsync(int bookId, CancellationToken cancellationToken);
}

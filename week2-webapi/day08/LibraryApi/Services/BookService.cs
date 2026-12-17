using LibraryApi.Models;
using LibraryApi.Options;
using LibraryApi.Repositories;
using Microsoft.Extensions.Options;

namespace LibraryApi.Services;

// Business logic for books: rules, paging limits from config, logging.
// It knows nothing about HTTP; the controller translates results into status codes.
// Registered as Scoped (one per request) in Program.cs.
// Day 8: the rules are the same as Day 7; only the calls became async (await + Task<T>).
public class BookService : IBookService
{
    private readonly IRepository<Book> _repository;
    private readonly LibraryOptions _options;
    private readonly ILogger<BookService> _logger;

    public BookService(
        IRepository<Book> repository,
        IOptions<LibraryOptions> options,
        ILogger<BookService> logger)
    {
        _repository = repository;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<PagedResult<Book>> GetPageAsync(int page, int? pageSize, CancellationToken cancellationToken = default)
    {
        int safePage = Math.Max(page, 1);
        int safePageSize = Math.Clamp(pageSize ?? _options.DefaultPageSize, 1, _options.MaxPageSize);

        _logger.LogDebug(
            "Listing books: requested page {RequestedPage} size {RequestedPageSize}, using page {Page} size {PageSize}",
            page, pageSize, safePage, safePageSize);

        // Day 7 loaded ALL books and paged in memory. Now the database does the paging.
        int skip = (safePage - 1) * safePageSize;
        (IReadOnlyList<Book> items, int totalCount) = await _repository.GetPageAsync(skip, safePageSize, cancellationToken);

        return new PagedResult<Book>(items, safePage, safePageSize, totalCount);
    }

    public async Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        Book? book = await _repository.GetByIdAsync(id, cancellationToken);

        if (book is null)
        {
            _logger.LogWarning("Book {BookId} was not found", id);
        }

        return book;
    }

    public async Task<Book> CreateAsync(Book book, CancellationToken cancellationToken = default)
    {
        book.Id = 0;   // the database generates the Id (IDENTITY); ignore any Id sent by the client
        Normalize(book);
        Book created = await _repository.AddAsync(book, cancellationToken);

        _logger.LogInformation("Created book {BookId} \"{Title}\" by {Author}", created.Id, created.Title, created.Author);

        return created;
    }

    public async Task<bool> UpdateAsync(int id, Book book, CancellationToken cancellationToken = default)
    {
        book.Id = id;
        Normalize(book);
        bool updated = await _repository.UpdateAsync(book, cancellationToken);

        if (updated)
        {
            _logger.LogInformation("Updated book {BookId}", id);
        }
        else
        {
            _logger.LogWarning("Could not update book {BookId}: not found", id);
        }

        return updated;
    }

    public async Task<DeleteBookResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        Book? book = await _repository.GetByIdAsync(id, cancellationToken);

        if (book is null)
        {
            _logger.LogWarning("Could not delete book {BookId}: not found", id);
            return DeleteBookResult.NotFound;
        }

        if (!book.IsAvailable)
        {
            _logger.LogWarning("Could not delete book {BookId} \"{Title}\": it is on loan", id, book.Title);
            return DeleteBookResult.OnLoan;
        }

        // The book is already tracked by this request's DbContext, so DeleteAsync's FindAsync
        // gets it from memory: no second SELECT.
        await _repository.DeleteAsync(id, cancellationToken);
        _logger.LogInformation("Deleted book {BookId} \"{Title}\"", id, book.Title);
        return DeleteBookResult.Deleted;
    }

    private static void Normalize(Book book)
    {
        book.Title = book.Title.Trim();
        book.Author = book.Author.Trim();
    }
}

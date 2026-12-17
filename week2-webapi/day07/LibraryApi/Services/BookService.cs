using LibraryApi.Models;
using LibraryApi.Options;
using LibraryApi.Repositories;
using Microsoft.Extensions.Options;

namespace LibraryApi.Services;

// Business logic for books: rules, paging limits from config, logging.
// It knows nothing about HTTP; the controller translates results into status codes.
// Registered as Scoped (one per request) in Program.cs.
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

    public PagedResult<Book> GetPage(int page, int? pageSize)
    {
        int safePage = Math.Max(page, 1);
        int safePageSize = Math.Clamp(pageSize ?? _options.DefaultPageSize, 1, _options.MaxPageSize);

        _logger.LogDebug(
            "Listing books: requested page {RequestedPage} size {RequestedPageSize}, using page {Page} size {PageSize}",
            page, pageSize, safePage, safePageSize);

        IReadOnlyList<Book> allBooks = _repository.GetAll();

        List<Book> items = allBooks
            .OrderBy(book => book.Id)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToList();

        return new PagedResult<Book>(items, safePage, safePageSize, allBooks.Count);
    }

    public Book? GetById(int id)
    {
        Book? book = _repository.GetById(id);

        if (book is null)
        {
            _logger.LogWarning("Book {BookId} was not found", id);
        }

        return book;
    }

    public Book Create(Book book)
    {
        Normalize(book);
        Book created = _repository.Add(book);

        _logger.LogInformation("Created book {BookId} \"{Title}\" by {Author}", created.Id, created.Title, created.Author);

        return created;
    }

    public bool Update(int id, Book book)
    {
        book.Id = id;
        Normalize(book);
        bool updated = _repository.Update(book);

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

    public DeleteBookResult Delete(int id)
    {
        Book? book = _repository.GetById(id);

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

        _repository.Delete(id);
        _logger.LogInformation("Deleted book {BookId} \"{Title}\"", id, book.Title);
        return DeleteBookResult.Deleted;
    }

    private static void Normalize(Book book)
    {
        book.Title = book.Title.Trim();
        book.Author = book.Author.Trim();
    }
}

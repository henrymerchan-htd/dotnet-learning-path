using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Dtos;
using Library.Application.Options;
using Library.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Library.Application.Services;

// Business logic for books: rules, paging limits from config, logging.
// It knows nothing about HTTP; the controller translates results into status codes.
// Registered as Scoped (one per request) in Program.cs.
// Day 8: async. Day 9: reads return DTOs (BookResponse) built by a projection in SQL.
public class BookService : IBookService
{
    private readonly IRepository<Book> _repository;
    private readonly IRepository<Loan> _loanRepository;
    private readonly LibraryOptions _options;
    private readonly ILogger<BookService> _logger;

    public BookService(
        IRepository<Book> repository,
        IRepository<Loan> loanRepository,
        IOptions<LibraryOptions> options,
        ILogger<BookService> logger)
    {
        _repository = repository;
        _loanRepository = loanRepository;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<PagedResult<BookResponse>> GetPageAsync(int page, int? pageSize, CancellationToken cancellationToken = default)
    {
        int safePage = Math.Max(page, 1);
        int safePageSize = Math.Clamp(pageSize ?? _options.DefaultPageSize, 1, _options.MaxPageSize);

        _logger.LogDebug(
            "Listing books: requested page {RequestedPage} size {RequestedPageSize}, using page {Page} size {PageSize}",
            page, pageSize, safePage, safePageSize);

        // The database pages AND projects: it returns BookResponse rows, not Book entities.
        int skip = (safePage - 1) * safePageSize;
        (IReadOnlyList<BookResponse> items, int totalCount) =
            await _repository.GetPageAsync(skip, safePageSize, BookResponse.Projection, cancellationToken);

        return new PagedResult<BookResponse>(items, safePage, safePageSize, totalCount);
    }

    public async Task<BookResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        BookResponse? book = await _repository.GetByIdAsync(id, BookResponse.Projection, cancellationToken);

        if (book is null)
        {
            _logger.LogWarning("Book {BookId} was not found", id);
        }

        return book;
    }

    public async Task<BookResponse> CreateAsync(CreateBookRequest request, CancellationToken cancellationToken = default)
    {
        // Day 10: the DTO builds the entity, so Id and IsAvailable are chosen by the server.
        Book book = request.ToEntity();
        Book created = await _repository.AddAsync(book, cancellationToken);

        _logger.LogInformation("Created book {BookId} \"{Title}\" by {Author}", created.Id, created.Title, created.Author);

        // The entity is already in memory, so map it in C# (no extra query).
        return BookResponse.FromEntity(created);
    }

    public async Task<bool> UpdateAsync(int id, UpdateBookRequest request, CancellationToken cancellationToken = default)
    {
        // Day 10: LOAD → CHANGE the allowed fields → SAVE.
        // Before, the client's whole Book was copied over the row (IsAvailable included).
        Book? book = await _repository.GetByIdAsync(id, cancellationToken);

        if (book is null)
        {
            _logger.LogWarning("Could not update book {BookId}: not found", id);
            return false;
        }

        request.ApplyTo(book);   // only Title, Author, Year

        // The repository's FindAsync returns this SAME tracked object (no 2nd SELECT),
        // and SaveChanges writes only the columns that really changed.
        await _repository.UpdateAsync(book, cancellationToken);
        _logger.LogInformation("Updated book {BookId}", id);
        return true;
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

        // Day 9 Step 8: a returned book still has loan HISTORY. The FK (OnDelete Restrict) would
        // make SQL Server reject the DELETE with an exception → 500. Check first → 409 instead.
        if (await _loanRepository.AnyAsync(loan => loan.BookId == id, cancellationToken))
        {
            _logger.LogWarning("Could not delete book {BookId} \"{Title}\": it has loan history", id, book.Title);
            return DeleteBookResult.HasLoanHistory;
        }

        // The book is already tracked by this request's DbContext, so DeleteAsync's FindAsync
        // gets it from memory: no second SELECT.
        await _repository.DeleteAsync(id, cancellationToken);
        _logger.LogInformation("Deleted book {BookId} \"{Title}\"", id, book.Title);
        return DeleteBookResult.Deleted;
    }
}

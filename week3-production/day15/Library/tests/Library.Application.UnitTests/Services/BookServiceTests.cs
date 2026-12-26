using System.Linq.Expressions;
using Library.Application.Abstractions;
using Library.Application.Dtos;
using Library.Application.Options;
using Library.Application.Services;
using Library.Domain.Entities;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace Library.Application.UnitTests.Services;

// Day 12 Step 3: a UNIT test of BookService. The service is REAL; everything it NEEDS is FAKE.
//
//   BookService (real)  ──►  IRepository<Book>  (FAKE: NSubstitute)
//                       ──►  IRepository<Loan>  (FAKE)
//                       ──►  IOptions<LibraryOptions> (a real object with test values)
//                       ──►  ILogger<BookService>  (NullLogger: writes nowhere)
//
// No database, no web server: each test runs in milliseconds.
// This only works because BookService depends on INTERFACES (Day 7 + Day 11): we can plug
// a fake into the same socket. (NestJS: Test.createTestingModule + { provide, useValue: mock }.)
public class BookServiceTests
{
    private readonly IRepository<Book> _books = Substitute.For<IRepository<Book>>();   // jest.fn() for a whole interface
    private readonly IRepository<Loan> _loans = Substitute.For<IRepository<Loan>>();
    private readonly BookService _service;

    // xUnit v3: a token that is cancelled if the test run is stopped (Ctrl+C, timeout).
    // Passing it everywhere lets a stuck test stop quickly. (The xUnit1051 analyzer reminds you.)
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    // The constructor runs before EVERY test (xUnit makes a new class instance per test),
    // so every test starts with fresh fakes. (Jest: beforeEach.)
    public BookServiceTests()
    {
        var options = OptionsFactory.Create(new LibraryOptions { DefaultPageSize = 10, MaxPageSize = 50 });
        // Day 14: a REAL in-memory HybridCache (a fresh one per test, so tests never share entries).
        HybridCache cache = new ServiceCollection().AddHybridCache().Services.BuildServiceProvider().GetRequiredService<HybridCache>();
        _service = new BookService(_books, _loans, options, NullLogger<BookService>.Instance, cache);
    }

    // A helper that builds a book (the "test data builder" idea, kept small).
    private static Book ABook(int id = 3, bool isAvailable = true) =>
        new() { Id = id, Title = "Dune", Author = "Frank Herbert", Year = 1965, IsAvailable = isAvailable };

    // ─────────────────────────────── DeleteAsync: 4 outcomes ───────────────────────────────

    [Fact]
    public async Task DeleteAsync_BookDoesNotExist_ReturnsNotFound()
    {
        // Arrange: STUB = "when asked X, answer Y". (Jest: mockResolvedValue(null))
        _books.GetByIdAsync(3, Arg.Any<CancellationToken>()).Returns((Book?)null);

        // Act
        DeleteBookResult result = await _service.DeleteAsync(3, _ct);

        // Assert: the RESULT...
        Assert.Equal(DeleteBookResult.NotFound, result);
        // ...and the BEHAVIOUR: nothing was deleted. (Jest: expect(fn).not.toHaveBeenCalled())
        await _books.DidNotReceive().DeleteAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_BookIsOnLoan_ReturnsOnLoan()
    {
        _books.GetByIdAsync(3, Arg.Any<CancellationToken>()).Returns(ABook(isAvailable: false));

        DeleteBookResult result = await _service.DeleteAsync(3, _ct);

        Assert.Equal(DeleteBookResult.OnLoan, result);
        await _books.DidNotReceive().DeleteAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
        // The service stopped early: it never even asked about loan history.
        await _loans.DidNotReceive().AnyAsync(Arg.Any<Expression<Func<Loan, bool>>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_BookHasLoanHistory_ReturnsHasLoanHistory()
    {
        _books.GetByIdAsync(3, Arg.Any<CancellationToken>()).Returns(ABook());
        // Arg.Any<...>(): "whatever filter you pass, answer true".
        _loans.AnyAsync(Arg.Any<Expression<Func<Loan, bool>>>(), Arg.Any<CancellationToken>()).Returns(true);

        DeleteBookResult result = await _service.DeleteAsync(3, _ct);

        Assert.Equal(DeleteBookResult.HasLoanHistory, result);
        await _books.DidNotReceive().DeleteAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_AvailableBookWithNoHistory_DeletesIt()
    {
        _books.GetByIdAsync(3, Arg.Any<CancellationToken>()).Returns(ABook());
        _loans.AnyAsync(Arg.Any<Expression<Func<Loan, bool>>>(), Arg.Any<CancellationToken>()).Returns(false);

        DeleteBookResult result = await _service.DeleteAsync(3, _ct);

        Assert.Equal(DeleteBookResult.Deleted, result);
        // MOCK check: "DeleteAsync was called exactly once, with id 3". (Jest: toHaveBeenCalledWith(3))
        await _books.Received(1).DeleteAsync(3, Arg.Any<CancellationToken>());
    }

    // ─────────────────────────────── UpdateAsync ───────────────────────────────

    [Fact]
    public async Task UpdateAsync_BookDoesNotExist_ReturnsFalseAndSavesNothing()
    {
        _books.GetByIdAsync(99, Arg.Any<CancellationToken>()).Returns((Book?)null);

        bool updated = await _service.UpdateAsync(99, new UpdateBookRequest("X", "Y", 2000), _ct);

        Assert.False(updated);
        await _books.DidNotReceive().UpdateAsync(Arg.Any<Book>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_ChangesOnlyTitleAuthorYear_NeverIsAvailable()
    {
        Book onLoan = ABook(isAvailable: false);
        _books.GetByIdAsync(3, Arg.Any<CancellationToken>()).Returns(onLoan);

        bool updated = await _service.UpdateAsync(3, new UpdateBookRequest(" Dune Messiah ", "F. Herbert", 1969), _ct);

        Assert.True(updated);
        Assert.Equal("Dune Messiah", onLoan.Title);   // trimmed
        Assert.Equal("F. Herbert", onLoan.Author);
        Assert.Equal(1969, onLoan.Year);
        Assert.False(onLoan.IsAvailable);             // the Day 10 bug stays fixed: PUT can't "free" a book
        await _books.Received(1).UpdateAsync(onLoan, Arg.Any<CancellationToken>());   // the SAME object was saved
    }

    // ─────────────────────────────── CreateAsync ───────────────────────────────

    [Fact]
    public async Task CreateAsync_SavesAnAvailableBook_AndReturnsTheNewId()
    {
        // Returns(call => ...): compute the answer from the arguments.
        // Here we pretend to be the database: it sets the Id and gives the same entity back.
        _books.AddAsync(Arg.Any<Book>(), Arg.Any<CancellationToken>())
              .Returns(call =>
              {
                  Book saved = call.Arg<Book>();
                  saved.Id = 42;
                  return saved;
              });

        BookResponse response = await _service.CreateAsync(new CreateBookRequest(" Dune ", "Frank Herbert", 1965), _ct);

        Assert.Equal(new BookResponse(42, "Dune", "Frank Herbert", 1965, true), response);   // records compare by VALUE
        // Arg.Is(...): check WHAT was passed in. (Jest: toHaveBeenCalledWith(expect.objectContaining({...})))
        await _books.Received(1).AddAsync(
            Arg.Is<Book>(b => b.Title == "Dune" && b.IsAvailable && b.Id == 42),
            Arg.Any<CancellationToken>());
    }

    // ─────────────────────────────── GetPageAsync: paging rules ───────────────────────────────

    // Fakes + [Theory]: check the skip/take the service sends to the repository.
    [Theory]
    [InlineData(1, null, 0, 10)]     // no pageSize → DefaultPageSize (10)
    [InlineData(3, 10, 20, 10)]      // page 3 → skip 2 pages
    [InlineData(0, 10, 0, 10)]       // page 0 → treated as page 1
    [InlineData(-5, 10, 0, 10)]      // negative page → page 1
    [InlineData(1, 500, 0, 50)]      // too big → MaxPageSize (50)
    [InlineData(1, 0, 0, 1)]         // too small → 1
    public async Task GetPageAsync_ClampsPageAndPageSize(int page, int? pageSize, int expectedSkip, int expectedTake)
    {
        _books.GetPageAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<Expression<Func<Book, BookResponse>>>(), Arg.Any<CancellationToken>())
              .Returns(((IReadOnlyList<BookResponse>)[], 0));

        var result = await _service.GetPageAsync(page, pageSize, _ct);

        await _books.Received(1).GetPageAsync(
            expectedSkip, expectedTake, Arg.Any<Expression<Func<Book, BookResponse>>>(), Arg.Any<CancellationToken>());
        Assert.Equal(expectedTake, result.PageSize);
    }
}

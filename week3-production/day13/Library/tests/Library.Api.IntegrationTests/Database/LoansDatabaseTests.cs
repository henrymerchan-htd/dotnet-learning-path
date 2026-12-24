using System.Net;
using System.Net.Http.Json;
using Library.Application.Dtos;
using Library.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using Library.Api.IntegrationTests.Authorization;

namespace Library.Api.IntegrationTests.Database;

// Day 12 Step 7: LoanService for real: transactions, ExecuteUpdateAsync, SaveChanges.
// This is what Step 4 said we could NOT unit test.
[Collection(DatabaseCollection.Name)]
public class LoansDatabaseTests(SqlServerApiFactory factory)
{
    private const int SeedMemberId = 1;   // Ana Torres, from the seed migration
    // Day 13: a librarian can act for ANY member, so the Day 12 tests keep working unchanged.
    private readonly HttpClient _client = factory.CreateClientAs(TestUsers.Librarian);
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Borrow_Return_Borrow_TheWholeLifecycle()
    {
        BookResponse book = await _client.CreateBookAsync(_ct);

        // 1. Borrow → 201, and the book is no longer available
        HttpResponseMessage borrow = await _client.BorrowAsync(book.Id, SeedMemberId, _ct);
        Assert.Equal(HttpStatusCode.Created, borrow.StatusCode);
        LoanListItemResponse loan = await borrow.ReadAsync<LoanListItemResponse>(_ct);
        Assert.Equal(LoanStatus.Open, loan.Status);
        Assert.False((await _client.GetFromJsonAsync<BookResponse>($"/api/books/{book.Id}", _ct))!.IsAvailable);

        // 2. Borrow the same book again → 409 (the atomic UPDATE ... WHERE IsAvailable = 1 found 0 rows)
        HttpResponseMessage second = await _client.BorrowAsync(book.Id, SeedMemberId, _ct);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("Book not available", (await second.ReadAsync<ProblemDetails>(_ct)).Title);

        // 3. Return → 204, available again; returning twice → 409
        Assert.Equal(HttpStatusCode.NoContent, (await _client.PostAsync($"/api/loans/{loan.LoanId}/return", null, _ct)).StatusCode);
        Assert.True((await _client.GetFromJsonAsync<BookResponse>($"/api/books/{book.Id}", _ct))!.IsAvailable);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.PostAsync($"/api/loans/{loan.LoanId}/return", null, _ct)).StatusCode);

        // 4. Borrow again → 201 (a NEW loan)
        HttpResponseMessage third = await _client.BorrowAsync(book.Id, SeedMemberId, _ct);
        Assert.Equal(HttpStatusCode.Created, third.StatusCode);
        Assert.NotEqual(loan.LoanId, (await third.ReadAsync<LoanListItemResponse>(_ct)).LoanId);
    }

    [Theory]
    [InlineData(int.MaxValue, SeedMemberId, "Book not found")]
    [InlineData(2, int.MaxValue, "Member not found")]
    public async Task Borrow_UnknownBookOrMember_Returns404(int bookId, int memberId, string expectedTitle)
    {
        HttpResponseMessage response = await _client.BorrowAsync(bookId, memberId, _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(expectedTitle, (await response.ReadAsync<ProblemDetails>(_ct)).Title);
    }

    // THE Day 9 race: 10 members click "borrow" on the same book at the SAME moment.
    // Only the database's atomic UPDATE can guarantee exactly ONE winner.
    [Fact]
    public async Task Borrow_SameBookTenTimesInParallel_ExactlyOneWins()
    {
        BookResponse book = await _client.CreateBookAsync(_ct);

        // Task.WhenAll = Promise.all: all 10 requests are in flight at once.
        HttpResponseMessage[] responses = await Task.WhenAll(
            Enumerable.Range(0, 10).Select(_ => _client.BorrowAsync(book.Id, SeedMemberId, _ct)));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(9, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Renew_AddsTheDaysToTheOldDueDate()
    {
        BookResponse book = await _client.CreateBookAsync(_ct);
        LoanListItemResponse loan = await (await _client.BorrowAsync(book.Id, SeedMemberId, _ct)).ReadAsync<LoanListItemResponse>(_ct);

        HttpResponseMessage response = await _client.PostAsJsonAsync($"/api/loans/{loan.LoanId}/renew", new { days = 7 }, _ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        LoanListItemResponse renewed = await response.ReadAsync<LoanListItemResponse>(_ct);
        Assert.Equal(loan.DueAt.AddDays(7), renewed.DueAt, TimeSpan.FromMilliseconds(10));   // SQL datetime2 precision
    }

    // TIME TRAVEL with FakeTimeProvider: the reason we injected TimeProvider on Day 9.
    [Fact]
    public async Task Renew_OverdueLoan_Returns409()
    {
        // A copy of the API whose clock WE control. It uses the same SQL Server container.
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        HttpClient client = factory
            .WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(clock)))
            .CreateClientAs(TestUsers.Librarian);

        BookResponse book = await client.CreateBookAsync(_ct);
        LoanListItemResponse loan = await (await client.BorrowAsync(book.Id, SeedMemberId, _ct)).ReadAsync<LoanListItemResponse>(_ct);

        clock.Advance(TimeSpan.FromDays(15));   // 15 days later... (the loan is for 14)

        HttpResponseMessage response = await client.PostAsJsonAsync($"/api/loans/{loan.LoanId}/renew", new { days = 7 }, _ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Loan is overdue", (await response.ReadAsync<ProblemDetails>(_ct)).Title);
        LoanListItemResponse? after = await client.GetFromJsonAsync<LoanListItemResponse>($"/api/loans/{loan.LoanId}", ApiClientExtensions.Json, _ct);
        Assert.Equal(LoanStatus.Overdue, after!.Status);   // LoanQueries calculates the status from "now" in SQL
    }

    [Fact]
    public async Task SearchLoans_FiltersAndPagesInSql()
    {
        BookResponse book = await _client.CreateBookAsync(_ct);
        await _client.BorrowAsync(book.Id, SeedMemberId, _ct);

        var page = await _client.GetFromJsonAsync<Library.Application.Common.PagedResult<LoanListItemResponse>>(
            $"/api/loans?bookId={book.Id}&status=Open&sort=DueAt&direction=Asc", ApiClientExtensions.Json, _ct);

        LoanListItemResponse only = Assert.Single(page!.Items);   // the filter ran in SQL
        Assert.Equal(book.Id, only.BookId);
        Assert.Equal(book.Title, only.BookTitle);                 // the JOIN to Books
        Assert.Equal("Ana Torres", only.MemberName);              // the JOIN to Members
    }

    // ── Day 13 Step 5: the member rule against the REAL database (the loan's owner is in SQL) ──

    [Fact]
    public async Task Member_CanBorrowRenewAndReturn_TheirOwnLoan()
    {
        HttpClient luis = factory.CreateClientAs(TestUsers.Member2);
        BookResponse book = await _client.CreateBookAsync(_ct);   // the librarian adds a book

        HttpResponseMessage borrow = await luis.BorrowAsync(book.Id, memberId: 2, _ct);
        Assert.Equal(HttpStatusCode.Created, borrow.StatusCode);
        int loanId = (await borrow.ReadAsync<LoanListItemResponse>(_ct)).LoanId;

        Assert.Equal(HttpStatusCode.OK, (await luis.PostAsJsonAsync($"/api/loans/{loanId}/renew", new { days = 3 }, _ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await luis.PostAsync($"/api/loans/{loanId}/return", null, _ct)).StatusCode);
    }

    [Fact]
    public async Task Member_CannotReturnOrRenew_SomeoneElsesLoan_ButALibrarianCan()
    {
        BookResponse book = await _client.CreateBookAsync(_ct);
        int loanId = (await (await _client.BorrowAsync(book.Id, memberId: 1, _ct)).ReadAsync<LoanListItemResponse>(_ct)).LoanId;
        HttpClient luis = factory.CreateClientAs(TestUsers.Member2);   // member 2; the loan is member 1's

        Assert.Equal(HttpStatusCode.Forbidden, (await luis.PostAsJsonAsync($"/api/loans/{loanId}/renew", new { days = 3 }, _ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await luis.PostAsync($"/api/loans/{loanId}/return", null, _ct)).StatusCode);
        Assert.False((await _client.GetFromJsonAsync<BookResponse>($"/api/books/{book.Id}", _ct))!.IsAvailable);   // nothing changed

        HttpClient member1 = factory.CreateClientAs(TestUsers.Member1);   // the owner can
        Assert.Equal(HttpStatusCode.NoContent, (await member1.PostAsync($"/api/loans/{loanId}/return", null, _ct)).StatusCode);
    }

    [Fact]
    public async Task Member_ReturningALoanThatDoesNotExist_Gets404()
    {
        HttpClient luis = factory.CreateClientAs(TestUsers.Member2);

        HttpResponseMessage response = await luis.PostAsync($"/api/loans/{int.MaxValue}/return", null, _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);   // 404 before 403 (see the Step 4 design note)
    }
}

using System.Net;
using System.Net.Http.Json;
using Library.Api.IntegrationTests.Authorization;
using Library.Application.Dtos;
using Library.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace Library.Api.IntegrationTests;

// Day 12 Step 5: the REAL HTTP pipeline + controller, but a FAKE IBookService.
// Tests "does the controller turn each service result into the right HTTP response?"
// without a database. (NestJS: .overrideProvider(BooksService).useValue(mock).)
public class BooksControllerWithFakeServiceTests : IClassFixture<LibraryApiFactory>
{
    private readonly IBookService _bookService = Substitute.For<IBookService>();
    private readonly HttpClient _client;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public BooksControllerWithFakeServiceTests(LibraryApiFactory factory)
    {
        // WithWebHostBuilder: a COPY of the app with extra settings, just for this class.
        // ConfigureTestServices runs AFTER Program.cs, so this registration WINS over AddApplication()'s.
        _client = factory
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.AddScoped(_ => _bookService)))
            .CreateClientAs(TestUsers.Librarian);   // Day 13: DELETE/POST need a librarian
    }

    [Fact]
    public async Task GetById_ServiceReturnsNull_Returns404ProblemDetails()
    {
        _bookService.GetByIdAsync(99, Arg.Any<CancellationToken>()).Returns((BookResponse?)null);

        HttpResponseMessage response = await _client.GetAsync("/api/books/99", _ct);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(_ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Book not found", problem!.Title);
        Assert.Equal("Book 99 was not found.", problem.Detail);
        Assert.Equal("GET /api/books/99", problem.Instance);   // AddProblemDetails customization (Day 10)
    }

    [Fact]
    public async Task GetById_ServiceReturnsBook_Returns200WithJson()
    {
        _bookService.GetByIdAsync(3, Arg.Any<CancellationToken>())
                    .Returns(new BookResponse(3, "Dune", "Frank Herbert", 1965, true));

        BookResponse? book = await _client.GetFromJsonAsync<BookResponse>("/api/books/3", _ct);

        Assert.Equal(new BookResponse(3, "Dune", "Frank Herbert", 1965, true), book);
    }

    [Theory]
    [InlineData(DeleteBookResult.Deleted, HttpStatusCode.NoContent)]
    [InlineData(DeleteBookResult.NotFound, HttpStatusCode.NotFound)]
    [InlineData(DeleteBookResult.OnLoan, HttpStatusCode.Conflict)]
    [InlineData(DeleteBookResult.HasLoanHistory, HttpStatusCode.Conflict)]
    public async Task Delete_MapsEachServiceResultToAStatusCode(DeleteBookResult result, HttpStatusCode expected)
    {
        _bookService.DeleteAsync(3, Arg.Any<CancellationToken>()).Returns(result);

        HttpResponseMessage response = await _client.DeleteAsync("/api/books/3", _ct);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task PostBook_Invalid_NeverCallsTheService()
    {
        await _client.PostAsJsonAsync("/api/books", new { title = "", author = "X", year = 3000 }, _ct);

        // Validation stopped the request at the door: the action (and the service) never ran.
        await _bookService.DidNotReceive().CreateAsync(Arg.Any<CreateBookRequest>(), Arg.Any<CancellationToken>());
    }
}

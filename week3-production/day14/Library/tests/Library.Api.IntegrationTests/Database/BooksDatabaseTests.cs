using System.Net;
using System.Net.Http.Json;
using Library.Application.Dtos;
using Microsoft.AspNetCore.Mvc;

using Library.Api.IntegrationTests.Authorization;

namespace Library.Api.IntegrationTests.Database;

// Day 12 Step 7: /api/books end to end, against the REAL SQL Server container.
// HTTP → BooksController → BookService → EfRepository → SQL Server → back as JSON.
[Collection(DatabaseCollection.Name)]
public class BooksDatabaseTests(SqlServerApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClientAs(TestUsers.Librarian);   // Day 13: writes need a librarian
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_Returns201WithLocation_AndTheBookCanBeReadBack()
    {
        // Act 1: create
        HttpResponseMessage response = await _client.PostAsJsonAsync(
            "/api/books", new { title = "  Dune  ", author = "Frank Herbert", year = 1965, isAvailable = false, id = 999 }, _ct);

        // Assert: 201 + Location header + the body
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        BookResponse created = await response.ReadAsync<BookResponse>(_ct);
        Assert.Equal($"/api/books/{created.Id}", response.Headers.Location?.AbsolutePath);
        Assert.NotEqual(999, created.Id);          // the client can't choose the Id (Day 10)...
        Assert.True(created.IsAvailable);          // ...or IsAvailable
        Assert.Equal("Dune", created.Title);       // trimmed

        // Act 2: read it back through the Location → it was REALLY saved in SQL Server
        BookResponse? readBack = await _client.GetFromJsonAsync<BookResponse>(response.Headers.Location, _ct);
        Assert.Equal(created, readBack);
    }

    [Fact]
    public async Task Update_ChangesTheRowInTheDatabase()
    {
        BookResponse book = await _client.CreateBookAsync(_ct);

        HttpResponseMessage response = await _client.PutAsJsonAsync(
            $"/api/books/{book.Id}", new UpdateBookRequest("New title", "New author", 2001), _ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        BookResponse? after = await _client.GetFromJsonAsync<BookResponse>($"/api/books/{book.Id}", _ct);
        Assert.Equal(new BookResponse(book.Id, "New title", "New author", 2001, true), after);
    }

    [Fact]
    public async Task Delete_RemovesTheRow_ThenGetReturns404()
    {
        BookResponse book = await _client.CreateBookAsync(_ct);

        HttpResponseMessage delete = await _client.DeleteAsync($"/api/books/{book.Id}", _ct);
        HttpResponseMessage get = await _client.GetAsync($"/api/books/{book.Id}", _ct);

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    // The seed data from the migrations: book 3 is on loan, book 1 has a returned loan.
    [Theory]
    [InlineData(3, "Book is on loan")]
    [InlineData(1, "Book has loan history")]
    public async Task Delete_BookWithLoans_Returns409AndKeepsTheBook(int seedBookId, string expectedTitle)
    {
        HttpResponseMessage response = await _client.DeleteAsync($"/api/books/{seedBookId}", _ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(expectedTitle, (await response.ReadAsync<ProblemDetails>(_ct)).Title);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/books/{seedBookId}", _ct)).StatusCode);
    }
}

using System.Net;
using System.Net.Http.Json;
using Library.Api.IntegrationTests.Authorization;
using Library.Api.IntegrationTests.Database;
using Library.Application.Abstractions;
using Library.Application.Dtos;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace Library.Api.IntegrationTests.Caching;

// Day 14 Step 4: the cache must NEVER show old data after a write.
// The trick in every test: READ FIRST (so the book is in the cache), THEN change it, THEN read again.
// (The Day 12 tests never read before writing, so they could not catch a missing invalidation.)
[Collection(DatabaseCollection.Name)]
public class CachingTests(SqlServerApiFactory factory)
{
    private const int SeedMemberId = 1;
    private readonly HttpClient _client = factory.CreateClientAs(TestUsers.Librarian);
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private Task<BookResponse?> GetBookAsync(int id) => _client.GetFromJsonAsync<BookResponse>($"/api/books/{id}", _ct);

    [Fact]
    public async Task BorrowAndReturn_AfterTheBookWasCached_ShowTheNewAvailability()
    {
        BookResponse book = await _client.CreateBookAsync(_ct);
        Assert.True((await GetBookAsync(book.Id))!.IsAvailable);          // now cached: available

        HttpResponseMessage borrow = await _client.BorrowAsync(book.Id, SeedMemberId, _ct);
        Assert.Equal(HttpStatusCode.Created, borrow.StatusCode);
        Assert.False((await GetBookAsync(book.Id))!.IsAvailable);         // not the cached "true"

        LoanListItemResponse loan = await borrow.ReadAsync<LoanListItemResponse>(_ct);
        await _client.PostAsync($"/api/loans/{loan.LoanId}/return", null, _ct);
        Assert.True((await GetBookAsync(book.Id))!.IsAvailable);          // not the cached "false"
    }

    [Fact]
    public async Task Update_AfterTheBookWasCached_ShowsTheNewTitle()
    {
        BookResponse book = await _client.CreateBookAsync(_ct);
        await GetBookAsync(book.Id);                                      // cache it

        string newTitle = $"Renamed {Guid.NewGuid():N}";
        HttpResponseMessage update = await _client.PutAsJsonAsync($"/api/books/{book.Id}",
            new UpdateBookRequest(newTitle, "Test Author", 2020), _ct);
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        Assert.Equal(newTitle, (await GetBookAsync(book.Id))!.Title);
    }

    [Fact]
    public async Task Delete_AfterTheBookWasCached_Returns404()
    {
        BookResponse book = await _client.CreateBookAsync(_ct);
        await GetBookAsync(book.Id);                                      // cache it

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"/api/books/{book.Id}", _ct)).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/books/{book.Id}", _ct)).StatusCode);
    }

    [Fact]
    public async Task Create_AnIdThatWasCachedAsNotFound_IsFoundAfterwards()
    {
        BookResponse first = await _client.CreateBookAsync(_ct);
        int nextId = first.Id + 1;
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/books/{nextId}", _ct)).StatusCode);   // "null" cached

        BookResponse second = await _client.CreateBookAsync(_ct);
        Assert.SkipUnless(second.Id == nextId, "SQL Server skipped an identity value; the test needs consecutive ids.");

        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/books/{nextId}", _ct)).StatusCode);
    }

    // ── The catalog cache: a FAKE Open Library that counts the calls ─────────────────────────

    private HttpClient ClientWithCatalog(IBookCatalog catalog) =>
        factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton(catalog))).CreateClient();

    [Fact]
    public async Task Catalog_SecondCall_IsServedFromTheCache()
    {
        var catalog = Substitute.For<IBookCatalog>();
        catalog.FindAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new CatalogLookup(CatalogLookupStatus.Found, new CatalogEntry("/works/X", "T", ["A"], 2000, 1, null, [])));
        HttpClient client = ClientWithCatalog(catalog);
        BookResponse book = await _client.CreateBookAsync(_ct);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/books/{book.Id}/catalog", _ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/books/{book.Id}/catalog", _ct)).StatusCode);

        await catalog.Received(1).FindAsync(book.Title, book.Author, Arg.Any<CancellationToken>());   // ONE outside call
    }

    [Fact]
    public async Task Catalog_Unavailable_IsNotCached()
    {
        var catalog = Substitute.For<IBookCatalog>();
        catalog.FindAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(CatalogLookup.Unavailable, new CatalogLookup(CatalogLookupStatus.Found,
                new CatalogEntry("/works/X", "T", ["A"], 2000, 1, null, [])));   // 1st call down, 2nd OK
        HttpClient client = ClientWithCatalog(catalog);
        BookResponse book = await _client.CreateBookAsync(_ct);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync($"/api/books/{book.Id}/catalog", _ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/books/{book.Id}/catalog", _ct)).StatusCode);   // retried, not a cached 503

        await catalog.Received(2).FindAsync(book.Title, book.Author, Arg.Any<CancellationToken>());
    }
}

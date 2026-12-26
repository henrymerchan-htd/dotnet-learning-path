using System.Net;
using Library.Application.Abstractions;
using Library.Infrastructure.Catalog;
using Microsoft.Extensions.Logging.Abstractions;

namespace Library.Api.IntegrationTests.Catalog;

// Day 14 Step 8: the typed client ALONE, on a fake network: URL building, JSON reading, and
// "every failure becomes Unavailable, never an exception". (No retries here: those live in the
// DI pipeline, tested in CatalogResilienceTests.)
public class OpenLibraryCatalogTests
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static OpenLibraryCatalog Catalog(StubHttpHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://openlibrary.test/") }, NullLogger<OpenLibraryCatalog>.Instance);

    [Fact]
    public async Task Found_MapsTheFields()
    {
        var handler = new StubHttpHandler((_, _) => StubHttpHandler.Json(StubHttpHandler.OneDoc));

        CatalogLookup result = await Catalog(handler).FindAsync("Clean Code", "Robert C. Martin", _ct);

        Assert.Equal(CatalogLookupStatus.Found, result.Status);
        Assert.Equal("/works/OL1W", result.Entry!.WorkKey);
        Assert.Equal(2008, result.Entry.FirstPublishYear);
        Assert.Equal("https://covers.openlibrary.org/b/id/42-M.jpg", result.Entry.CoverUrl);
        Assert.Equal(5, result.Entry.Subjects.Count);              // capped at 5
    }

    [Fact]
    public async Task FindAsync_SpecialCharacters_AreEscapedInTheQuery()
    {
        var handler = new StubHttpHandler((_, _) => StubHttpHandler.Json("""{ "docs": [] }"""));

        await Catalog(handler).FindAsync("Tom & Jerry?", "A B", _ct);

        string query = handler.Requests.Single().Query;
        Assert.Contains("title=Tom%20%26%20Jerry%3F", query);      // "&" can't break the query string
        Assert.Contains("author=A%20B", query);
    }

    [Fact]
    public async Task NoDocs_IsNotFound()
    {
        var handler = new StubHttpHandler((_, _) => StubHttpHandler.Json("""{ "docs": [] }"""));

        Assert.Equal(CatalogLookupStatus.NotFound, (await Catalog(handler).FindAsync("x", "y", _ct)).Status);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, CatalogLookupStatus.Unavailable)]
    [InlineData(HttpStatusCode.ServiceUnavailable, CatalogLookupStatus.Unavailable)]
    [InlineData(HttpStatusCode.NotFound, CatalogLookupStatus.NotFound)]
    public async Task ErrorStatus_IsMapped(HttpStatusCode status, CatalogLookupStatus expected)
    {
        var handler = new StubHttpHandler((_, _) => new HttpResponseMessage(status));

        Assert.Equal(expected, (await Catalog(handler).FindAsync("x", "y", _ct)).Status);
    }

    [Fact]
    public async Task GarbageJson_IsUnavailable_NotAnException()
    {
        var handler = new StubHttpHandler((_, _) => StubHttpHandler.Json("<html>oops</html>"));

        Assert.Equal(CatalogLookupStatus.Unavailable, (await Catalog(handler).FindAsync("x", "y", _ct)).Status);
    }

    [Fact]
    public async Task NetworkError_IsUnavailable_NotAnException()
    {
        var handler = new StubHttpHandler((_, _) => throw new HttpRequestException("connection refused"));

        Assert.Equal(CatalogLookupStatus.Unavailable, (await Catalog(handler).FindAsync("x", "y", _ct)).Status);
    }

    [Fact]
    public async Task CallerCancelled_Throws_BecauseItIsNotTheCatalogsFault()
    {
        var handler = new StubHttpHandler((_, _) => StubHttpHandler.Json(StubHttpHandler.OneDoc));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Catalog(handler).FindAsync("x", "y", cts.Token));
    }
}

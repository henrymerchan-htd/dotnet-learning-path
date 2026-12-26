using System.Globalization;
using System.Net;
using Library.Api.IntegrationTests.Authorization;
using Library.Api.IntegrationTests.Database;
using Library.Application.Abstractions;
using Library.Application.Dtos;
using Library.Infrastructure.Catalog;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Library.Api.IntegrationTests.Catalog;

// Day 14 Step 8: the REAL pipeline from Infrastructure/DependencyInjection.cs (typed client +
// standard resilience handler), with only the LAST piece swapped: the network.
//   GET /api/books/{id}/catalog → BookCatalogService → OpenLibraryCatalog → retry/timeout/breaker → STUB
[Collection(DatabaseCollection.Name)]
public class CatalogResilienceTests(SqlServerApiFactory factory)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private HttpClient ClientWithNetwork(StubHttpHandler handler, int maxRetries = 2) => factory
        .WithWebHostBuilder(b =>
        {
            b.UseSetting("BookCatalog:MaxRetryAttempts", maxRetries.ToString(CultureInfo.InvariantCulture));
            // Same typed client name → this ADDS to the real registration: "use this handler
            // as the network". The resilience handler stays in front of it.
            b.ConfigureTestServices(s => s.AddHttpClient<IBookCatalog, OpenLibraryCatalog>()
                .ConfigurePrimaryHttpMessageHandler(() => handler));
        })
        .CreateClient();

    [Fact]
    public async Task FirstTryFails_TheRetryFixesIt()
    {
        var handler = new StubHttpHandler((call, _) => call == 1
            ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            : StubHttpHandler.Json(StubHttpHandler.OneDoc));
        BookResponse book = await factory.CreateClientAs(TestUsers.Librarian).CreateBookAsync(_ct);

        HttpResponseMessage response = await ClientWithNetwork(handler).GetAsync($"/api/books/{book.Id}/catalog", _ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);   // the user never saw the 503
        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task AlwaysFails_GivesUpAfterTheRetries_AndAnswers503()
    {
        var handler = new StubHttpHandler((_, _) => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        BookResponse book = await factory.CreateClientAs(TestUsers.Librarian).CreateBookAsync(_ct);

        HttpResponseMessage response = await ClientWithNetwork(handler, maxRetries: 1).GetAsync($"/api/books/{book.Id}/catalog", _ct);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(2, handler.Calls);                          // 1 try + 1 retry, then stop
    }
}

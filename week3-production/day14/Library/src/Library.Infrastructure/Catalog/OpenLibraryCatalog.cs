using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Library.Application.Abstractions;
using Microsoft.Extensions.Logging;
using Polly;

namespace Library.Infrastructure.Catalog;

// Day 14 Step 3: a TYPED CLIENT. IHttpClientFactory creates the HttpClient, already set up
// (BaseAddress, User-Agent, retries, timeouts: see DependencyInjection.cs) and passes it in.
// This class only says WHICH URL to call and HOW to read the answer.
// (NestJS: a service that injects HttpService from @nestjs/axios.)
public class OpenLibraryCatalog : IBookCatalog
{
    private readonly HttpClient _http;
    private readonly ILogger<OpenLibraryCatalog> _logger;

    public OpenLibraryCatalog(HttpClient http, ILogger<OpenLibraryCatalog> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<CatalogLookup> FindAsync(string title, string author, CancellationToken cancellationToken)
    {
        // Uri.EscapeDataString: "Domain-Driven Design" → "Domain-Driven%20Design" (never glue raw text into a URL).
        string url = $"search.json?title={Uri.EscapeDataString(title)}&author={Uri.EscapeDataString(author)}"
                   + "&limit=1&fields=key,title,author_name,first_publish_year,edition_count,cover_i,subject";

        try
        {
            using HttpResponseMessage response = await _http.GetAsync(url, cancellationToken);

            // Retries already happened INSIDE GetAsync (the resilience handler). If we still get an
            // error status here, the catalog is really unhappy.
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Open Library answered {StatusCode}", (int)response.StatusCode);
                return response.StatusCode == HttpStatusCode.NotFound ? CatalogLookup.NotFound : CatalogLookup.Unavailable;
            }

            SearchResponse? body = await response.Content.ReadFromJsonAsync<SearchResponse>(cancellationToken);
            SearchDoc? doc = body?.Docs.FirstOrDefault();
            if (doc is null)
            {
                return CatalogLookup.NotFound;
            }

            return new CatalogLookup(CatalogLookupStatus.Found, new CatalogEntry(
                doc.Key,
                doc.Title,
                doc.AuthorName ?? [],
                doc.FirstPublishYear,
                doc.EditionCount ?? 0,
                doc.CoverId is int id ? $"https://covers.openlibrary.org/b/id/{id}-M.jpg" : null,
                (doc.Subject ?? []).Take(5).ToList()));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;   // OUR caller gave up (client disconnected): not the catalog's fault, let it bubble
        }
        catch (Exception ex) when (ex is HttpRequestException      // network error, DNS, refused
                                       or ExecutionRejectedException // Polly: timeout or circuit OPEN
                                       or TaskCanceledException      // HttpClient's own timeout
                                       or JsonException)             // the catalog sent garbage
        {
            // A broken OUTSIDE service must not become a 500 in OUR API: answer "unavailable" (→ 503).
            _logger.LogWarning(ex, "Open Library is unavailable ({Error})", ex.GetType().Name);
            return CatalogLookup.Unavailable;
        }
    }

    // Only the fields we read. Open Library uses snake_case → [JsonPropertyName].
    private sealed record SearchResponse([property: JsonPropertyName("docs")] List<SearchDoc> Docs);

    private sealed record SearchDoc(
        [property: JsonPropertyName("key")] string Key,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("author_name")] List<string>? AuthorName,
        [property: JsonPropertyName("first_publish_year")] int? FirstPublishYear,
        [property: JsonPropertyName("edition_count")] int? EditionCount,
        [property: JsonPropertyName("cover_i")] int? CoverId,
        [property: JsonPropertyName("subject")] List<string>? Subject);
}

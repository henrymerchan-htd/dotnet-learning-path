using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Library.Application.Dtos;

namespace Library.Api.IntegrationTests.Database;

// Day 12 Step 7: small helpers so each test reads like a story.
public static class ApiClientExtensions
{
    // The API writes enums as TEXT ("Open", "Overdue") with JsonStringEnumConverter (Day 9),
    // so the test must read them the same way.
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // Each test creates ITS OWN book with a unique title, so tests never depend on each other's data.
    public static async Task<BookResponse> CreateBookAsync(this HttpClient client, CancellationToken ct, string? title = null)
    {
        var request = new CreateBookRequest(title ?? $"Test book {Guid.NewGuid():N}", "Test Author", 2020);
        HttpResponseMessage response = await client.PostAsJsonAsync("/api/books", request, ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<BookResponse>(ct))!;
    }

    public static Task<HttpResponseMessage> BorrowAsync(this HttpClient client, int bookId, int memberId, CancellationToken ct) =>
        client.PostAsJsonAsync("/api/loans", new BorrowBookRequest(bookId, memberId), ct);

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response, CancellationToken ct) =>
        (await response.Content.ReadFromJsonAsync<T>(Json, ct))!;
}

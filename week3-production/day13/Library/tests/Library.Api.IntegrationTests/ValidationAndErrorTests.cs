using System.Net;
using System.Net.Http.Json;
using Library.Api.IntegrationTests.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.IntegrationTests;

// Day 12 Step 5: real HTTP requests through the real pipeline:
//   routing → [ApiController] validation → ProblemDetails → status codes.
// None of these reach the database: they are stopped at the door (Day 10).
//
// IClassFixture<LibraryApiFactory>: xUnit creates the factory ONCE for all tests in this class
// and passes it to the constructor. Starting the app takes ~1 s, so we share it ON PURPOSE.
// (Jest: beforeAll(() => app = await createApp()).)
public class ValidationAndErrorTests : IClassFixture<LibraryApiFactory>
{
    private readonly HttpClient _client;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public ValidationAndErrorTests(LibraryApiFactory factory)
    {
        // An HttpClient wired straight into the in-memory server. (supertest(app.getHttpServer()))
        // Day 13: a librarian, so the POSTs get past [Authorize] and reach VALIDATION (else: 401 first).
        _client = factory.CreateClientAs(TestUsers.Librarian);
    }

    // Step 2's finding: the rules on RECORD parameters can only be tested here, through HTTP.
    [Theory]
    [InlineData("""{ "title": "Dune", "author": "Frank Herbert", "year": 3000 }""", "Year")]
    [InlineData("""{ "title": "Dune", "author": "Frank Herbert", "year": 1449 }""", "Year")]
    [InlineData("""{ "title": "Dune", "author": "Frank Herbert" }""", "Year")]                // missing int → 0
    [InlineData("""{ "title": "", "author": "Frank Herbert", "year": 1965 }""", "Title")]
    [InlineData("""{ "author": "Frank Herbert", "year": 1965 }""", "Title")]                 // missing
    [InlineData("""{ "title": "Dune", "author": "   ", "year": 1965 }""", "Author")]
    public async Task PostBook_InvalidBody_Returns400WithTheFieldInErrors(string json, string expectedField)
    {
        // Act
        HttpResponseMessage response = await _client.PostAsync(
            "/api/books", new StringContent(json, System.Text.Encoding.UTF8, "application/json"), _ct);

        // Assert: status + content type + body
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(_ct);
        Assert.NotNull(problem);
        Assert.Equal(400, problem.Status);
        Assert.Contains(expectedField, problem.Errors.Keys);   // e.g. errors.Year
    }

    [Fact]
    public async Task PostBook_TwoBadFields_ReportsBoth()
    {
        // PostAsJsonAsync: serializes an object to JSON for you (camelCase, like the API).
        HttpResponseMessage response = await _client.PostAsJsonAsync(
            "/api/books", new { title = "", author = "Frank Herbert", year = 3000 }, _ct);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(_ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["Title", "Year"], problem!.Errors.Keys.Order());
        Assert.Equal("Year must be between 1450 and 2100.", Assert.Single(problem.Errors["Year"]));
    }

    [Fact]
    public async Task PostMember_InvalidEmail_Returns400()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync(
            "/api/members", new { name = "Ana", email = "not-an-email" }, _ct);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(_ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Email", problem!.Errors.Keys);
    }

    [Theory]
    [InlineData("/api/loans?from=2026-02-01&to=2026-01-01", "To")]     // IValidatableObject (from > to)
    [InlineData("/api/loans?page=0", "Page")]                           // [Range]
    [InlineData("/api/reports/most-borrowed?top=100", "Top")]           // 1–50
    public async Task GetWithBadQuery_Returns400(string url, string expectedField)
    {
        HttpResponseMessage response = await _client.GetAsync(url, _ct);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(_ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(expectedField, problem!.Errors.Keys);
    }

    [Fact]
    public async Task UnknownUrl_Returns404ProblemDetails()
    {
        HttpResponseMessage response = await _client.GetAsync("/api/nothing-here", _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);   // UseStatusCodePages
    }

    [Fact]
    public async Task WrongHttpMethod_Returns405ProblemDetails()
    {
        HttpResponseMessage response = await _client.PatchAsync("/api/books/1", content: null, _ct);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}

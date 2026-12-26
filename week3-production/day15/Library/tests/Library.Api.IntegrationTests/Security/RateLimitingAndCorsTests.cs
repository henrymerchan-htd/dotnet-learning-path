using System.Net;
using System.Net.Http.Json;
using Library.Api.IntegrationTests.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Library.Api.IntegrationTests.Security;

// Day 13 Step 7: rate limiting and CORS through the real pipeline. No database needed:
// /api/me and the CORS preflight never reach a service.
public class RateLimitingAndCorsTests(LibraryApiFactory factory) : IClassFixture<LibraryApiFactory>
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    // A COPY of the API with a TINY limit: 3 requests per minute per client.
    // Its settings are applied after the factory's (UseSetting "100000"), so they win.
    // Each copy has its own limiter, so tests don't use up each other's requests.
    private WebApplicationFactory<Program> LowLimitApi() =>
        factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("Security:PermitLimit", "3");
            b.UseSetting("Security:WindowSeconds", "60");
        });

    [Fact]
    public async Task FourthRequestInTheWindow_Returns429WithRetryAfter()
    {
        HttpClient luis = LowLimitApi().CreateClientAs(TestUsers.Member2);

        HttpStatusCode[] codes = new HttpStatusCode[4];
        for (int i = 0; i < 4; i++)
        {
            codes[i] = (await luis.GetAsync("/api/me", _ct)).StatusCode;
        }
        HttpResponseMessage rejected = await luis.GetAsync("/api/me", _ct);

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], codes);
        Assert.NotNull(rejected.Headers.RetryAfter);                                         // "try again in N s"
        Assert.Equal("Too many requests", (await rejected.Content.ReadFromJsonAsync<ProblemDetails>(_ct))!.Title);
    }

    [Fact]
    public async Task RateLimit_TwoUsers_EachHasTheirOwnLimit()
    {
        var api = LowLimitApi();
        HttpClient luis = api.CreateClientAs(TestUsers.Member2);
        HttpClient ana = api.CreateClientAs(TestUsers.Librarian);

        for (int i = 0; i < 3; i++)
        {
            await luis.GetAsync("/api/me", _ct);   // Luis uses up HIS 3
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, (await luis.GetAsync("/api/me", _ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ana.GetAsync("/api/me", _ct)).StatusCode);   // Ana still has hers
    }

    [Fact]
    public async Task CorsPreflight_FromAllowedOrigin_GetsTheHeaders_UnknownOriginDoesNot()
    {
        var api = factory.WithWebHostBuilder(b => b.UseSetting("Security:AllowedOrigins:0", "https://library-web.example"));
        HttpClient client = api.CreateClient();

        HttpResponseMessage allowed = await client.SendAsync(Preflight("https://library-web.example"), _ct);
        HttpResponseMessage unknown = await client.SendAsync(Preflight("https://evil.example"), _ct);

        Assert.Equal("https://library-web.example", allowed.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.False(unknown.Headers.Contains("Access-Control-Allow-Origin"));   // → the browser blocks the call
    }

    // What a browser sends BEFORE a cross-site POST with a token: "may I?"
    private static HttpRequestMessage Preflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/books");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        return request;
    }
}

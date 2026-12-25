using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace Library.Api.IntegrationTests.Authorization;

// Day 13 Step 5: WHO can call WHAT. None of these reach the database: authentication and
// authorization run BEFORE the action (or, for borrow, before the service is called).
public class AuthorizationTests(LibraryApiFactory factory) : IClassFixture<LibraryApiFactory>
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static HttpRequestMessage Request(string method, string url) => new(new HttpMethod(method), url)
    {
        // A VALID body, so a 400 can't hide the 401/403 we're testing.
        Content = JsonContent.Create(url.Contains("renew") ? new { days = 7 }
            : url.Contains("loans") ? new { bookId = 1, memberId = 1 }
            : url.Contains("members") ? new { name = "X", email = "x@example.com" }
            : (object)new { title = "T", author = "A", year = 2000 })
    };

    // ── 401: no token on ANY write ──
    [Theory]
    [InlineData("POST", "/api/books")]
    [InlineData("PUT", "/api/books/1")]
    [InlineData("DELETE", "/api/books/1")]
    [InlineData("POST", "/api/members")]
    [InlineData("POST", "/api/loans")]
    [InlineData("POST", "/api/loans/1/return")]
    [InlineData("POST", "/api/loans/1/renew")]
    public async Task Writes_WithoutToken_Return401(string method, string url)
    {
        HttpResponseMessage response = await factory.CreateClient().SendAsync(Request(method, url), _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Bearer", response.Headers.WwwAuthenticate.Single().Scheme);   // "send me a Bearer token"
    }

    // ── 403: a member (logged in, not a librarian) on librarian-only endpoints ──
    [Theory]
    [InlineData("POST", "/api/books")]
    [InlineData("PUT", "/api/books/1")]
    [InlineData("DELETE", "/api/books/1")]
    [InlineData("POST", "/api/members")]
    public async Task LibrarianEndpoints_AsMember_Return403(string method, string url)
    {
        HttpResponseMessage response = await factory.CreateClientAs(TestUsers.Member2).SendAsync(Request(method, url), _ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // ── 403: the ActForMember policy (resource-based) ──
    [Fact]
    public async Task Borrow_ForAnotherMember_Returns403()
    {
        HttpClient luis = factory.CreateClientAs(TestUsers.Member2);   // member_id = 2

        HttpResponseMessage response = await luis.PostAsJsonAsync("/api/loans", new { bookId = 1, memberId = 1 }, _ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ── Authentication comes BEFORE validation ──
    [Fact]
    public async Task InvalidBody_WithoutToken_Returns401_Not400()
    {
        HttpResponseMessage response = await factory.CreateClient()
            .PostAsJsonAsync("/api/books", new { title = "", year = 3000 }, _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);   // strangers learn nothing about our rules
    }

    // ── /api/me: what the API reads from a token ──
    [Fact]
    public async Task Me_WithValidToken_ReturnsTheClaims()
    {
        JsonElement me = await factory.CreateClientAs(TestUsers.Member2).GetFromJsonAsync<JsonElement>("/api/me", _ct);

        Assert.Equal("luis", me.GetProperty("name").GetString());
        Assert.Contains(me.GetProperty("claims").EnumerateArray(),
            c => c.GetProperty("type").GetString() == "member_id" && c.GetProperty("value").GetString() == "2");
    }

    // ── Bad tokens: each check of Step 1 ("signature, issuer, audience, not expired") ──
    public static TheoryData<string, string> BadTokens => new()
    {
        { TestAuth.CreateToken(TestUsers.Librarian, expires: DateTime.UtcNow.AddMinutes(-1)), "expired" },
        { TestAuth.CreateToken(TestUsers.Librarian, issuer: "evil-issuer"), "wrong issuer" },
        { TestAuth.CreateToken(TestUsers.Librarian, audience: "payments-api"), "wrong audience" },
        { TestAuth.CreateToken(TestUsers.Librarian, key: new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32))), "signed with another key" },
        { "not.a.jwt", "garbage" },
    };

    [Theory]
    [MemberData(nameof(BadTokens))]
    public async Task Me_WithBadToken_Returns401(string token, string why)
    {
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        HttpResponseMessage response = await client.GetAsync("/api/me", _ct);

        Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{why}: got {(int)response.StatusCode}");
        Assert.Contains("invalid_token", response.Headers.WwwAuthenticate.ToString());
    }

    // ── A tampered token: change the payload, keep the old signature ──
    [Fact]
    public async Task Me_WithTamperedPayload_Returns401()
    {
        string[] parts = TestAuth.CreateToken(TestUsers.Member2).Split('.');
        // Re-encode the payload with an extra "role": "Librarian" — a member trying to promote themselves.
        string json = System.Text.Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(parts[1]));
        string forged = Base64UrlEncoder.Encode(json.Replace("\"member_id\"", "\"role\":\"Librarian\",\"member_id\""));
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", $"{parts[0]}.{forged}.{parts[2]}");

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/books", new { title = "T", author = "A", year = 2000 }, _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);   // the signature no longer matches
    }
}

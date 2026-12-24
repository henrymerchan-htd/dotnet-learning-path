using System.Net;
using System.Net.Http.Json;
using Library.Application.Dtos;
using Microsoft.AspNetCore.Mvc;

using Library.Api.IntegrationTests.Authorization;

namespace Library.Api.IntegrationTests.Database;

// Day 12 Step 7: the unique index on Members.Email, for real.
[Collection(DatabaseCollection.Name)]
public class MembersDatabaseTests(SqlServerApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClientAs(TestUsers.Librarian);   // Day 13: writes need a librarian
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static string UniqueEmail() => $"member-{Guid.NewGuid():N}@example.com";

    [Fact]
    public async Task Create_SameEmailTwice_SecondIs409_EvenWithDifferentCase()
    {
        string email = UniqueEmail();

        HttpResponseMessage first = await _client.PostAsJsonAsync("/api/members", new CreateMemberRequest("Ana", email), _ct);
        HttpResponseMessage second = await _client.PostAsJsonAsync("/api/members", new CreateMemberRequest("Ana 2", $"  {email.ToUpperInvariant()} "), _ct);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("Email already in use", (await second.ReadAsync<ProblemDetails>(_ct)).Title);   // the service's check
    }

    // The race from Day 10: 20 requests with the SAME new email at the same moment.
    // Some are stopped by the service's AnyAsync check; others pass it at the same time and
    // only the UNIQUE INDEX stops them (SQL error 2601 → DatabaseExceptionHandler → 409).
    // Which path each one takes is luck, so we assert what must ALWAYS be true:
    // exactly one 201, everything else 409, and NEVER a 500.
    [Fact]
    public async Task Create_SameEmailInParallel_OneCreated_RestConflict_NeverA500()
    {
        string email = UniqueEmail();

        HttpResponseMessage[] responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(i =>
            _client.PostAsJsonAsync("/api/members", new CreateMemberRequest($"Racer {i}", email), _ct)));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(19, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        // Not asserted (it's luck), just written to the test output so you can see both paths.
        string[] titles = await Task.WhenAll(responses
            .Where(r => r.StatusCode == HttpStatusCode.Conflict)
            .Select(async r => (await r.ReadAsync<ProblemDetails>(_ct)).Title!));
        foreach (var group in titles.GroupBy(t => t))
        {
            TestContext.Current.TestOutputHelper?.WriteLine($"{group.Count()} × \"{group.Key}\"");
        }
    }
}

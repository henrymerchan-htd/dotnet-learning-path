using System.Net;
using System.Text;

namespace Library.Api.IntegrationTests.Catalog;

// Day 14 Step 8: a FAKE network. HttpClient sends every request through a "handler";
// this one never touches the internet: it records the request and answers what the test says.
// (NestJS: nock / msw intercepting axios.)
public sealed class StubHttpHandler(Func<int, HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    private int _calls;
    public List<Uri> Requests { get; } = [];
    public int Calls => _calls;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        int call = Interlocked.Increment(ref _calls);
        lock (Requests) { Requests.Add(request.RequestUri!); }
        return Task.FromResult(respond(call, request));
    }

    public static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    public const string OneDoc = """
        { "docs": [ { "key": "/works/OL1W", "title": "Clean Code", "author_name": ["Robert C. Martin"],
                      "first_publish_year": 2008, "edition_count": 13, "cover_i": 42,
                      "subject": ["a", "b", "c", "d", "e", "f", "g"] } ] }
        """;
}

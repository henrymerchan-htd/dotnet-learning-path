// =====================================================================
//  Day 5 BUILD: an async console app that fetches data from
//  3 endpoints IN PARALLEL and prints a summary.
//  HttpClient + System.Text.Json → records, Task.WhenAll, CancellationToken
//  Needs internet. Uses the free fake API https://jsonplaceholder.typicode.com
//  Run: dotnet run
// =====================================================================

using System.Diagnostics;
using System.Net.Http.Json;      // GetFromJsonAsync: download + deserialize in one call

// One HttpClient for the whole app (creating one per request wastes connections).
// In ASP.NET apps you'd use IHttpClientFactory instead (Week 3, Day 14).
using var http = new HttpClient
{
    BaseAddress = new Uri("https://jsonplaceholder.typicode.com/"),
    Timeout = TimeSpan.FromSeconds(10)
};

using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));   // give up after 15 s overall
var watch = Stopwatch.StartNew();

try
{
    // 1. START all three requests (no await yet), so they run at the same time.
    Task<List<User>?> usersTask = http.GetFromJsonAsync<List<User>>("users", cts.Token);
    Task<List<Post>?> postsTask = http.GetFromJsonAsync<List<Post>>("posts", cts.Token);
    Task<List<Todo>?> todosTask = http.GetFromJsonAsync<List<Todo>>("todos", cts.Token);

    // 2. Wait for ALL of them (≈ Promise.all).
    await Task.WhenAll(usersTask, postsTask, todosTask);

    // 3. Every task has finished, so awaiting them again returns immediately with the result.
    List<User> users = await usersTask ?? [];
    List<Post> posts = await postsTask ?? [];
    List<Todo> todos = await todosTask ?? [];

    Console.WriteLine($"Fetched 3 endpoints in parallel in {watch.ElapsedMilliseconds} ms");
    Console.WriteLine($"{users.Count} users, {posts.Count} posts, {todos.Count} todos\n");

    // 4. Summary with LINQ: posts and completed todos per user
    var summary = users
        .Select(u => new
        {
            u.Name,
            Posts = posts.Count(p => p.UserId == u.Id),
            Done = todos.Count(t => t.UserId == u.Id && t.Completed),
            Total = todos.Count(t => t.UserId == u.Id)
        })
        .OrderByDescending(x => x.Done);

    foreach (var row in summary)
    {
        Console.WriteLine($"{row.Name,-26} posts: {row.Posts,2}   todos done: {row.Done,2}/{row.Total}");
    }
}
catch (HttpRequestException ex)                       // network error or non-success status code
{
    Console.WriteLine($"HTTP error: {ex.Message}");
}
catch (OperationCanceledException)                    // our 15 s token, or HttpClient's timeout
{
    Console.WriteLine("The requests took too long and were cancelled.");
}

// =====================================================================
//  TYPES: records matching the JSON. Only the fields we need;
//  extra JSON fields are ignored. Names match case-insensitively
//  ("userId" in JSON → UserId here).
// =====================================================================
public record User(int Id, string Name, string Email);

public record Post(int Id, int UserId, string Title);

public record Todo(int Id, int UserId, string Title, bool Completed);

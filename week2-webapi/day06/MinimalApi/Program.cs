// =====================================================================
//  Day 6: the SAME /books CRUD as LibraryApi, written as a Minimal API.
//  No controllers: endpoints are lambdas mapped directly in Program.cs
//  (like a plain Express app.get(...)). Recognise this style; ask the
//  team which one the project uses.
//  Run: dotnet watch   → http://localhost:5102/api/books
// =====================================================================

using Microsoft.AspNetCore.Http.HttpResults;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton<BookStore>();          // in-memory data, shared by all requests

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                                // /openapi/v1.json
}

// A route GROUP: every endpoint below starts with /api/books (like [Route] on a controller).
RouteGroupBuilder books = app.MapGroup("/api/books");

// GET /api/books?author=martin   (author comes from the query string)
books.MapGet("/", (BookStore store, string? author) =>
{
    IEnumerable<Book> result = store.GetAll();
    if (!string.IsNullOrWhiteSpace(author))
    {
        result = result.Where(b => b.Author.Contains(author, StringComparison.OrdinalIgnoreCase));
    }
    return TypedResults.Ok(result.ToList());
});

// GET /api/books/5   (id comes from the route; the store is injected by DI)
// Results<Ok<Book>, NotFound> = "returns 200 with a Book OR 404" (also documented in OpenAPI)
books.MapGet("/{id:int}", Results<Ok<Book>, NotFound> (int id, BookStore store) =>
{
    Book? book = store.GetById(id);
    return book is null ? TypedResults.NotFound() : TypedResults.Ok(book);
})
.WithName("GetBookById");                            // a name, so POST can link to it

// POST /api/books   (the Book comes from the JSON body)
books.MapPost("/", (Book book, BookStore store) =>
{
    Book created = store.Add(book);
    return TypedResults.CreatedAtRoute(created, "GetBookById", new { id = created.Id });   // 201 + Location
});

// PUT /api/books/5
books.MapPut("/{id:int}", Results<NoContent, NotFound> (int id, Book book, BookStore store) =>
    store.Update(id, book) ? TypedResults.NoContent() : TypedResults.NotFound());

// DELETE /api/books/5
books.MapDelete("/{id:int}", Results<NoContent, NotFound> (int id, BookStore store) =>
    store.Delete(id) ? TypedResults.NoContent() : TypedResults.NotFound());

app.Run();


// =====================================================================
//  TYPES
// =====================================================================
public record Book(int Id, string Title, string Author, int Year);

// A tiny thread-safe in-memory store (one instance for the whole app: Singleton).
public class BookStore
{
    private readonly Dictionary<int, Book> _books = new();
    private readonly Lock _lock = new();
    private int _nextId = 1;

    public BookStore()
    {
        Add(new Book(0, "Clean Code", "Robert C. Martin", 2008));
        Add(new Book(0, "Refactoring", "Martin Fowler", 1999));
    }

    public IReadOnlyList<Book> GetAll()
    {
        lock (_lock) return _books.Values.ToList();
    }

    public Book? GetById(int id)
    {
        lock (_lock) return _books.GetValueOrDefault(id);
    }

    public Book Add(Book book)
    {
        lock (_lock)
        {
            Book created = book with { Id = _nextId++ };   // records are immutable: copy with the new Id
            _books[created.Id] = created;
            return created;
        }
    }

    public bool Update(int id, Book book)
    {
        lock (_lock)
        {
            if (!_books.ContainsKey(id)) return false;
            _books[id] = book with { Id = id };            // the URL decides which book
            return true;
        }
    }

    public bool Delete(int id)
    {
        lock (_lock) return _books.Remove(id);
    }
}

using System.Diagnostics;
using Library.Api.Authorization;
using Library.Application.Common;
using Library.Application.Dtos;
using Library.Application.Queries;
using Library.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

// The controller only handles HTTP: routes, reading the request, choosing status codes.
// All business rules live in IBookService (Services/BookService.cs).
// Day 8: actions are async. ASP.NET Core fills the CancellationToken parameter automatically;
// it is cancelled if the client disconnects, which also cancels the SQL query.
// Action names keep NO "Async" suffix: MVC strips "Async" from action names, so
// CreatedAtAction(nameof(GetByIdAsync)) would fail with "No route matches the supplied values".
// Day 10 Step 5: every error is a ProblemDetails via Problem(statusCode, title, detail).
//   title  = the KIND of problem, always the same text ("Book not found") → clients can rely on it
//   detail = THIS occurrence, with the specifics ("Book 99 was not found.") → for humans
// NotFound("text") / Conflict("text") are NOT used anymore: they return text/plain.
// Day 10 Step 8: [ProducesResponseType] = the CONTRACT of each action, for the docs (OpenAPI/Swagger)
// and for whoever calls the API: "these are the status codes I can return, and this is the body".
// They change NOTHING at runtime; they only describe. Every action can also return 500 (class level).
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[ApiController]
[Route("api/[controller]")]
public class BooksController : ControllerBase
{
    private readonly IBookService _bookService;

    public BooksController(IBookService bookService)
    {
        _bookService = bookService;
    }

    // GET /api/books?page=1&pageSize=10
    [AllowAnonymous]   // Day 13: reads are public
    [HttpGet]
    [ProducesResponseType<PagedResult<BookResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<BookResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int? pageSize = null,
        CancellationToken cancellationToken = default)
    {
        PagedResult<BookResponse> result = await _bookService.GetPageAsync(page, pageSize, cancellationToken);
        return Ok(result);
    }

    // GET /api/books/5
    [AllowAnonymous]   // Day 13: reads are public
    [HttpGet("{id:int}")]
    [ProducesResponseType<BookResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        BookResponse? book = await _bookService.GetByIdAsync(id, cancellationToken);

        if (book is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Book not found",
                detail: $"Book {id} was not found.");
        }

        return Ok(book);
    }

    // Day 14 Step 3: GET /api/books/3/catalog → our book + Open Library's data (cover, subjects...).
    // Calls an OUTSIDE service over HTTP, so a new error: 503 when that service is down.
    [AllowAnonymous]
    [HttpGet("{id:int}/catalog")]
    [ProducesResponseType<BookCatalogResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<BookCatalogResponse>> GetCatalog(
        int id,
        [FromServices] IBookCatalogService catalog,
        CancellationToken cancellationToken)
    {
        BookCatalogResult result = await catalog.GetAsync(id, cancellationToken);

        return result.Status switch
        {
            BookCatalogStatus.Found => Ok(result.Response),
            BookCatalogStatus.BookNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Book not found",
                detail: $"Book {id} was not found."),
            BookCatalogStatus.NotInCatalog => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Not in catalog",
                detail: $"Open Library has no entry for book {id}."),
            _ => Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Catalog unavailable",
                detail: "The book catalog is not answering right now. Try again later.")
        };
    }

    // GET /api/books/3/details                    → Select (projection, the default)
    // GET /api/books/3/details?strategy=include   → Include / ThenInclude
    // [FromServices]: inject BookQueries into this ONE action instead of the constructor.
    [AllowAnonymous]   // Day 13: reads are public
    [HttpGet("{id:int}/details")]
    [ProducesResponseType<BookDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookDetailsResponse>> GetDetails(
        int id,
        [FromServices] BookQueries bookQueries,
        [FromQuery] LoadStrategy strategy = LoadStrategy.Select,
        CancellationToken cancellationToken = default)
    {
        BookDetailsResponse? details = await bookQueries.GetDetailsAsync(id, strategy, cancellationToken);

        if (details is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Book not found",
                detail: $"Book {id} was not found.");
        }

        return Ok(details);
    }

    // GET /api/books/with-genres              → 1 query (projection)
    // GET /api/books/with-genres?naive=true   → N+1 queries (watch the SQL log!)
    // No conflict with "{id:int}": "with-genres" is not an int, so it can't match that route.
    [AllowAnonymous]   // Day 13: reads are public
    [HttpGet("with-genres")]
    [ProducesResponseType<List<BookWithGenresResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<BookWithGenresResponse>>> GetAllWithGenres(
        [FromServices] BookQueries bookQueries,
        [FromQuery] bool naive = false,
        CancellationToken cancellationToken = default)
    {
        List<BookWithGenresResponse> books = await bookQueries.GetAllWithGenresAsync(naive, cancellationToken);
        return Ok(books);
    }

    // POST /api/books
    // Day 10: the body is a CreateBookRequest (title, author, year), not the Book entity.
    [Authorize(Policy = Policies.Librarian)]   // Day 13: only librarians (no token → 401, not a librarian → 403)
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [HttpPost]
    [ProducesResponseType<BookResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BookResponse>> Create([FromBody] CreateBookRequest request, CancellationToken cancellationToken)
    {
        BookResponse created = await _bookService.CreateAsync(request, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    // PUT /api/books/5
    // Day 10: the Id comes from the URL; the body (UpdateBookRequest) has no Id and no IsAvailable.
    [Authorize(Policy = Policies.Librarian)]   // Day 13: only librarians (no token → 401, not a librarian → 403)
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateBookRequest request, CancellationToken cancellationToken)
    {
        bool updated = await _bookService.UpdateAsync(id, request, cancellationToken);

        if (!updated)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Book not found",
                detail: $"Book {id} was not found.");
        }

        return NoContent();
    }

    // DELETE /api/books/5
    [Authorize(Policy = Policies.Librarian)]   // Day 13: only librarians (no token → 401, not a librarian → 403)
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        DeleteBookResult result = await _bookService.DeleteAsync(id, cancellationToken);

        return result switch
        {
            DeleteBookResult.Deleted => NoContent(),
            DeleteBookResult.NotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Book not found",
                detail: $"Book {id} was not found."),
            DeleteBookResult.OnLoan => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Book is on loan",
                detail: $"Book {id} is on loan and can't be deleted."),
            DeleteBookResult.HasLoanHistory => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Book has loan history",
                detail: $"Book {id} has loan history and can't be deleted."),
            // Day 10 Step 6: a value we forgot to handle is a BUG → throw; the global handler
            // logs it and sends a clean 500 ProblemDetails.
            _ => throw new UnreachableException($"Unhandled DeleteBookResult: {result}")
        };
    }
}

using LibraryApi.Models;
using LibraryApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryApi.Controllers;

// The controller only handles HTTP: routes, reading the request, choosing status codes.
// All business rules live in IBookService (Services/BookService.cs).
// Day 8: actions are async. ASP.NET Core fills the CancellationToken parameter automatically;
// it is cancelled if the client disconnects, which also cancels the SQL query.
// Action names keep NO "Async" suffix: MVC strips "Async" from action names, so
// CreatedAtAction(nameof(GetByIdAsync)) would fail with "No route matches the supplied values".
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
    [HttpGet]
    public async Task<ActionResult<PagedResult<Book>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int? pageSize = null,
        CancellationToken cancellationToken = default)
    {
        PagedResult<Book> result = await _bookService.GetPageAsync(page, pageSize, cancellationToken);
        return Ok(result);
    }

    // GET /api/books/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Book>> GetById(int id, CancellationToken cancellationToken)
    {
        Book? book = await _bookService.GetByIdAsync(id, cancellationToken);

        if (book is null)
        {
            return NotFound();
        }

        return Ok(book);
    }

    // POST /api/books
    [HttpPost]
    public async Task<ActionResult<Book>> Create([FromBody] Book book, CancellationToken cancellationToken)
    {
        Book created = await _bookService.CreateAsync(book, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    // PUT /api/books/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] Book book, CancellationToken cancellationToken)
    {
        bool updated = await _bookService.UpdateAsync(id, book, cancellationToken);

        if (!updated)
        {
            return NotFound();
        }

        return NoContent();
    }

    // DELETE /api/books/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        DeleteBookResult result = await _bookService.DeleteAsync(id, cancellationToken);

        return result switch
        {
            DeleteBookResult.Deleted => NoContent(),
            DeleteBookResult.NotFound => NotFound(),
            DeleteBookResult.OnLoan => Conflict("This book is on loan and can't be deleted."),
            _ => StatusCode(500)
        };
    }
}

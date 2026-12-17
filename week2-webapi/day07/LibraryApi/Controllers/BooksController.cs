using LibraryApi.Models;
using LibraryApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryApi.Controllers;

// The controller only handles HTTP: routes, reading the request, choosing status codes.
// All business rules live in IBookService (Services/BookService.cs).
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
    public ActionResult<PagedResult<Book>> GetAll([FromQuery] int page = 1, [FromQuery] int? pageSize = null)
    {
        PagedResult<Book> result = _bookService.GetPage(page, pageSize);
        return Ok(result);
    }

    // GET /api/books/5
    [HttpGet("{id:int}")]
    public ActionResult<Book> GetById(int id)
    {
        Book? book = _bookService.GetById(id);

        if (book is null)
        {
            return NotFound();
        }

        return Ok(book);
    }

    // POST /api/books
    [HttpPost]
    public ActionResult<Book> Create([FromBody] Book book)
    {
        Book created = _bookService.Create(book);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    // PUT /api/books/5
    [HttpPut("{id:int}")]
    public IActionResult Update(int id, [FromBody] Book book)
    {
        bool updated = _bookService.Update(id, book);

        if (!updated)
        {
            return NotFound();
        }

        return NoContent();
    }

    // DELETE /api/books/5
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        DeleteBookResult result = _bookService.Delete(id);

        return result switch
        {
            DeleteBookResult.Deleted => NoContent(),
            DeleteBookResult.NotFound => NotFound(),
            DeleteBookResult.OnLoan => Conflict("This book is on loan and can't be deleted."),
            _ => StatusCode(500)
        };
    }
}

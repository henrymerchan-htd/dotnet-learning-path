using LibraryApi.Models;
using LibraryApi.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace LibraryApi.Controllers;

// [ApiController]: automatic 400 for bad input, standard error bodies.
// [Route("api/[controller]")]: base URL = class name minus "Controller" → /api/books
// ControllerBase gives us Ok(), NotFound(), NoContent(), CreatedAtAction()...
[ApiController]
[Route("api/[controller]")]
public class BooksController : ControllerBase
{
    // The repository is INJECTED (registered in Program.cs). The controller only knows the
    // interface, so the storage can be swapped (e.g. EF Core on Day 8) without touching this file.
    private readonly IRepository<Book> _repository;

    public BooksController(IRepository<Book> repository)
    {
        _repository = repository;
    }

    // GET /api/books
    [HttpGet]
    public ActionResult<IEnumerable<Book>> GetAll()
    {
        IReadOnlyList<Book> books = _repository.GetAll();
        return Ok(books);
    }

    // GET /api/books/5
    [HttpGet("{id:int}")]
    public ActionResult<Book> GetById(int id)
    {
        Book? book = _repository.GetById(id);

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
        Book created = _repository.Add(book);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    // PUT /api/books/5
    [HttpPut("{id:int}")]
    public IActionResult Update(int id, [FromBody] Book book)
    {
        book.Id = id;

        bool updated = _repository.Update(book);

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
        bool deleted = _repository.Delete(id);

        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}

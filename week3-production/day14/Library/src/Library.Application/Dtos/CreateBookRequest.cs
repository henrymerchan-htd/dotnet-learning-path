using System.ComponentModel.DataAnnotations;
using Library.Domain.Entities;

namespace Library.Application.Dtos;

// Day 10 Step 2: REQUEST DTO for POST /api/books.
// Only the fields the CLIENT is allowed to choose. There is no Id (the database creates it)
// and no IsAvailable (only borrow/return change it). If the client sends "id" or
// "isAvailable" in the JSON, they are simply ignored: there is no property to put them in.
//
// Day 10 Step 3: VALIDATION with data annotations (System.ComponentModel.DataAnnotations).
// The attributes are RULES. [ApiController] checks them BEFORE the action runs; if any rule
// fails, the action never runs and the client gets a 400 ValidationProblemDetails.
// The limits match the database (HasMaxLength(200/150), CK_Books_Year 1450–2100), so a bad
// value is stopped at the door (400) instead of crashing in SQL Server (500).
// Records: put the attributes on the constructor PARAMETERS (not [property: ...]).
public record CreateBookRequest(
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(200, ErrorMessage = "Title can't be longer than {1} characters.")]
    string Title,

    [Required(ErrorMessage = "Author is required.")]
    [StringLength(150, ErrorMessage = "Author can't be longer than {1} characters.")]
    string Author,

    [Range(1450, 2100, ErrorMessage = "Year must be between {1} and {2}.")]
    int Year)
{
    // Request → new entity. The server decides the rest: a new book is always available.
    public Book ToEntity() => new()
    {
        Title = Title.Trim(),
        Author = Author.Trim(),
        Year = Year,
        IsAvailable = true
    };
}

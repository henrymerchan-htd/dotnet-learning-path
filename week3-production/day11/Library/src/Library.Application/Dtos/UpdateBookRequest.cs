using System.ComponentModel.DataAnnotations;
using Library.Domain.Entities;

namespace Library.Application.Dtos;

// Day 10 Step 2: REQUEST DTO for PUT /api/books/5.
// The Id comes from the URL, not the body. IsAvailable is not here, so a PUT can
// never "free" a borrowed book (that was the Day 9 known gap).
// Same fields as CreateBookRequest today, but a separate type: create and update
// often grow apart later (e.g. a field you can set once but never change).
// Day 10 Step 3: same rules as CreateBookRequest (see the comments there).
public record UpdateBookRequest(
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(200, ErrorMessage = "Title can't be longer than {1} characters.")]
    string Title,

    [Required(ErrorMessage = "Author is required.")]
    [StringLength(150, ErrorMessage = "Author can't be longer than {1} characters.")]
    string Author,

    [Range(1450, 2100, ErrorMessage = "Year must be between {1} and {2}.")]
    int Year)
{
    // Copy ONLY the editable fields onto an existing (tracked) entity.
    // Everything else on the entity (Id, IsAvailable, Loans, Genres) stays as it was.
    public void ApplyTo(Book book)
    {
        book.Title = Title.Trim();
        book.Author = Author.Trim();
        book.Year = Year;
    }
}

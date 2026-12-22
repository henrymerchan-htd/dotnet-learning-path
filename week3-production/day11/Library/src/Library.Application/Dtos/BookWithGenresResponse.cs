namespace Library.Application.Dtos;

// RESPONSE DTO for GET /api/books/with-genres: a LIST of books, each with its genre names.
// Used in Step 4 to show (and fix) the N+1 problem.
public record BookWithGenresResponse(
    int Id,
    string Title,
    string Author,
    IReadOnlyList<string> Genres);

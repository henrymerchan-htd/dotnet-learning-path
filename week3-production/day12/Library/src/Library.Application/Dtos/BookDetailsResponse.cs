using Library.Domain.Entities;

namespace Library.Application.Dtos;

// RESPONSE DTO for GET /api/books/{id}/details: a book WITH its related data.
// Related data is flattened to what the client needs: genre NAMES (not Genre objects),
// and for each loan the member's NAME (not the whole Member).
public record BookDetailsResponse(
    int Id,
    string Title,
    string Author,
    int Year,
    bool IsAvailable,
    IReadOnlyList<string> Genres,
    IReadOnlyList<BookLoanResponse> Loans);

// One loan of this book, as seen from the book's page.
public record BookLoanResponse(
    int LoanId,
    string MemberName,
    DateTime LoanedAt,
    DateTime DueAt,
    DateTime? ReturnedAt);

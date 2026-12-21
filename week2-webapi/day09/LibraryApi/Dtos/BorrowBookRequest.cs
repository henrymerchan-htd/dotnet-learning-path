namespace LibraryApi.Dtos;

// REQUEST DTO for POST /api/loans: "member X wants to borrow book Y".
// Only the two Ids the client is allowed to choose. LoanedAt / DueAt are set by the server.
// (Day 10 adds validation rules to request DTOs.)
public record BorrowBookRequest(int BookId, int MemberId);

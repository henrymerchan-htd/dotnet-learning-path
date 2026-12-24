using System.ComponentModel.DataAnnotations;

namespace Library.Application.Dtos;

// REQUEST DTO for POST /api/loans: "member X wants to borrow book Y".
// Only the two Ids the client is allowed to choose. LoanedAt / DueAt are set by the server.
// Day 10 Step 3: Ids start at 1. A missing Id arrives as 0 (the default for int), so this
// rule also catches "forgot to send bookId" → 400 instead of a pointless database lookup.
public record BorrowBookRequest(
    [Range(1, int.MaxValue, ErrorMessage = "BookId must be a positive number.")]
    int BookId,

    [Range(1, int.MaxValue, ErrorMessage = "MemberId must be a positive number.")]
    int MemberId);

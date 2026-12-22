using Library.Domain.Entities;
using Library.Domain.Enums;

namespace Library.Application.Dtos;

// RESPONSE DTO for GET /api/members/{id}/loans: a member and the books they borrowed.
public record MemberLoansResponse(
    int MemberId,
    string MemberName,
    IReadOnlyList<MemberLoanResponse> Loans);

// One loan, as seen from the member's page: the BOOK's title (not the whole Book) + the status.
public record MemberLoanResponse(
    int LoanId,
    int BookId,
    string BookTitle,
    DateTime LoanedAt,
    DateTime DueAt,
    DateTime? ReturnedAt,
    LoanStatus Status);   // sent as "Open" / "Returned" / "Overdue" (JsonStringEnumConverter in Program.cs)

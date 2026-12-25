using System.Linq.Expressions;
using Library.Domain.Entities;
using Library.Domain.Enums;

namespace Library.Application.Dtos;

// RESPONSE DTO: one row of GET /api/loans.
public record LoanListItemResponse(
    int LoanId,
    int BookId,
    string BookTitle,
    int MemberId,
    string MemberName,
    DateTime LoanedAt,
    DateTime DueAt,
    DateTime? ReturnedAt,
    LoanStatus Status,
    DateTime? OverdueNoticeSentAt)   // Day 14: set by the nightly reminder job
{
    // The projection, built for a given "now" (the status depends on the current time).
    // A METHOD that returns an Expression: `now` is captured, and EF sends it as a SQL parameter (@now).
    public static Expression<Func<Loan, LoanListItemResponse>> Projection(DateTime now) =>
        l => new LoanListItemResponse(
            l.Id,
            l.BookId,
            l.Book.Title,                 // JOIN Books
            l.MemberId,
            l.Member.Name,                // JOIN Members
            l.LoanedAt,
            l.DueAt,
            l.ReturnedAt,
            l.ReturnedAt != null ? LoanStatus.Returned
                : l.DueAt < now ? LoanStatus.Overdue
                : LoanStatus.Open,
            l.OverdueNoticeSentAt);
}

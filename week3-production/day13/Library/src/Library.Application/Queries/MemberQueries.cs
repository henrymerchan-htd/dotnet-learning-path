using Library.Application.Abstractions;
using Library.Application.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Queries;

// READ-ONLY queries for members. Same pattern as BookQueries: DbContext + projection to DTOs.
public class MemberQueries
{
    private readonly ILibraryDbContext _db;
    private readonly TimeProvider _timeProvider;

    // TimeProvider instead of DateTime.UtcNow: in tests we can pass a FAKE clock
    // ("pretend today is 2026-12-20") and check that a loan becomes Overdue.
    public MemberQueries(ILibraryDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    // Returns null if the member doesn't exist (→ 404).
    // A member with no loans returns an EMPTY list (→ 200 with "loans": []).
    public Task<MemberLoansResponse?> GetLoansAsync(int memberId, CancellationToken cancellationToken = default)
    {
        // Read "now" ONCE, in C#. It goes to SQL as a parameter (@now), so every loan
        // in this response is compared with the same instant.
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;

        // Start from Members (not Loans): that way "member not found" (null)
        // and "member with no loans" (empty list) are different results.
        return _db.Members
            .Where(m => m.Id == memberId)
            .Select(m => new MemberLoansResponse(
                m.Id,
                m.Name,
                m.Loans
                    .OrderByDescending(l => l.LoanedAt)          // newest first
                    .Select(l => new MemberLoanResponse(
                        l.Id,
                        l.BookId,
                        l.Book.Title,                            // Loan → Book: EF adds the JOIN
                        l.LoanedAt,
                        l.DueAt,
                        l.ReturnedAt,
                        // The status is calculated IN SQL (EF turns this into CASE WHEN ... END).
                        l.ReturnedAt != null ? LoanStatus.Returned
                            : l.DueAt < now ? LoanStatus.Overdue
                            : LoanStatus.Open))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);
    }
}

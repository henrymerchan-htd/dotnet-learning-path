using Library.Application.Abstractions;
using Library.Application.Dtos;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Library.Infrastructure.Queries;

// REPORTS: read-only queries where hand-written SQL is the clearest tool.
// Day 11: implements IReportQueries (Application). The SQL text is SQL Server-specific → Infrastructure.
public class ReportQueries : IReportQueries
{
    private readonly LibraryDbContext _db;

    public ReportQueries(LibraryDbContext db)
    {
        _db = db;
    }

    // "Which books were borrowed the most between two dates?"
    // Raw SQL because it uses SQL Server features that LINQ doesn't express well:
    //   WITH ... (a CTE: a named step)   and   RANK() OVER (...) (ties share the same rank: 1, 2, 2, 4).
    public async Task<List<MostBorrowedBookRow>> GetMostBorrowedAsync(
        int top, DateTime? from, DateTime? to, CancellationToken cancellationToken = default)
    {
        // No dates → the whole history.
        DateTime fromDate = from ?? DateTime.MinValue;
        DateTime toDate = to ?? DateTime.MaxValue;

        // $"..." with {placeholders}: EF does NOT paste the values into the text.
        // Each {value} becomes a SQL PARAMETER (@p0, @p1, @p2) → safe from SQL injection.
        return await _db.Database.SqlQuery<MostBorrowedBookRow>($"""
            WITH LoanCounts AS (
                SELECT l.BookId,
                       COUNT(*)        AS TimesBorrowed,
                       MAX(l.LoanedAt) AS LastBorrowedAt
                FROM Loans AS l
                WHERE l.LoanedAt >= {fromDate} AND l.LoanedAt <= {toDate}
                GROUP BY l.BookId
            )
            SELECT TOP ({top})
                   CAST(RANK() OVER (ORDER BY c.TimesBorrowed DESC) AS int) AS [Rank],
                   b.Id AS BookId,
                   b.Title,
                   b.Author,
                   c.TimesBorrowed,
                   c.LastBorrowedAt
            FROM LoanCounts AS c
            INNER JOIN Books AS b ON b.Id = c.BookId
            ORDER BY [Rank], b.Title
            """).ToListAsync(cancellationToken);
        // ⚠️ Don't add LINQ (.Where, .OrderBy...) after a query like this one: EF would wrap
        // it as a subquery, and SQL Server doesn't allow a WITH (CTE) inside a subquery.
    }
}

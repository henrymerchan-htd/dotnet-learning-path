using Library.Application.Dtos;

namespace Library.Application.Abstractions;

// Day 11: the report is hand-written SQL Server SQL (CTE + RANK() OVER). SQL TEXT is a
// database detail, so the implementation lives in Infrastructure (ReportQueries).
// Application only knows "I can ask for the most borrowed books".
public interface IReportQueries
{
    Task<List<MostBorrowedBookRow>> GetMostBorrowedAsync(
        int top, DateTime? from, DateTime? to, CancellationToken cancellationToken = default);
}

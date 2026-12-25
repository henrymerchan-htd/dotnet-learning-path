using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Dtos;
using Library.Application.Options;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Library.Application.Queries;

// READ-ONLY queries for loans: search with filters, sorting and paging.
public class LoanQueries
{
    private readonly ILibraryDbContext _db;
    private readonly TimeProvider _timeProvider;
    private readonly LibraryOptions _options;

    public LoanQueries(ILibraryDbContext db, TimeProvider timeProvider, IOptions<LibraryOptions> options)
    {
        _db = db;
        _timeProvider = timeProvider;
        _options = options.Value;
    }

    // GET /api/loans/5 (also the Location of a newly created loan).
    public Task<LoanListItemResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        return _db.Loans
            .Where(l => l.Id == id)
            .Select(LoanListItemResponse.Projection(now))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<LoanListItemResponse>> SearchAsync(
        LoanSearchParameters search, CancellationToken cancellationToken = default)
    {
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        int page = Math.Max(search.Page, 1);
        int pageSize = Math.Clamp(search.PageSize ?? _options.DefaultPageSize, 1, _options.MaxPageSize);

        // 1) START: "all loans". Nothing runs yet: an IQueryable is a query DESCRIPTION.
        // TagWith: adds a SQL comment "-- Loan search" on top of the query, so you can find it
        // in the log (and in SQL Server's monitoring tools) among hundreds of queries.
        IQueryable<Loan> query = _db.Loans.TagWith("Loan search");

        // 2) FILTER: add a WHERE only for the filters the client sent.
        if (search.MemberId is not null)
        {
            query = query.Where(l => l.MemberId == search.MemberId);
        }

        if (search.BookId is not null)
        {
            query = query.Where(l => l.BookId == search.BookId);
        }

        if (search.From is not null)
        {
            query = query.Where(l => l.LoanedAt >= search.From);
        }

        if (search.To is not null)
        {
            query = query.Where(l => l.LoanedAt <= search.To);
        }

        // The status is calculated, so each status becomes its own condition.
        query = search.Status switch
        {
            LoanStatus.Returned => query.Where(l => l.ReturnedAt != null),
            LoanStatus.Overdue => query.Where(l => l.ReturnedAt == null && l.DueAt < now),
            LoanStatus.Open => query.Where(l => l.ReturnedAt == null && l.DueAt >= now),
            _ => query    // null: no status filter
        };

        // 3) COUNT: total rows that match the filters (BEFORE paging). Query #1.
        int totalCount = await query.CountAsync(cancellationToken);

        // 4) SORT: the chosen column, then Id as a TIE-BREAKER so paging is stable
        //    (two loans with the same date always come in the same order).
        bool asc = search.Direction == SortDirection.Asc;
        IOrderedQueryable<Loan> ordered = search.Sort switch
        {
            LoanSortBy.DueAt => asc ? query.OrderBy(l => l.DueAt) : query.OrderByDescending(l => l.DueAt),
            LoanSortBy.BookTitle => asc ? query.OrderBy(l => l.Book.Title) : query.OrderByDescending(l => l.Book.Title),
            LoanSortBy.MemberName => asc ? query.OrderBy(l => l.Member.Name) : query.OrderByDescending(l => l.Member.Name),
            _ => asc ? query.OrderBy(l => l.LoanedAt) : query.OrderByDescending(l => l.LoanedAt)
        };
        query = asc ? ordered.ThenBy(l => l.Id) : ordered.ThenByDescending(l => l.Id);

        // 5) PAGE + PROJECT + RUN. Query #2.
        List<LoanListItemResponse> items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(LoanListItemResponse.Projection(now))
            .ToListAsync(cancellationToken);

        return new PagedResult<LoanListItemResponse>(items, page, pageSize, totalCount);
    }
}

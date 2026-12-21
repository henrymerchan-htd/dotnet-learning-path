using LibraryApi.Models;

namespace LibraryApi.Dtos;

// QUERY PARAMETERS for GET /api/loans, gathered in ONE class.
// [FromQuery] on a class: ASP.NET Core fills each property from the query string by name.
//   /api/loans?status=Overdue&memberId=2&from=2026-12-01&sort=DueAt&direction=Asc&page=1&pageSize=10
// Every filter is OPTIONAL (nullable): if the client doesn't send it, we don't filter by it.
// NestJS equivalent: @Query() query: LoanSearchDto
public class LoanSearchParameters
{
    // Filters
    public LoanStatus? Status { get; set; }    // Open / Returned / Overdue
    public int? MemberId { get; set; }
    public int? BookId { get; set; }
    public DateTime? From { get; set; }        // LoanedAt >= From
    public DateTime? To { get; set; }          // LoanedAt <= To

    // Sorting
    public LoanSortBy Sort { get; set; } = LoanSortBy.LoanedAt;
    public SortDirection Direction { get; set; } = SortDirection.Desc;

    // Paging
    public int Page { get; set; } = 1;
    public int? PageSize { get; set; }         // null → DefaultPageSize from config
}

// The columns the client is ALLOWED to sort by. An enum (not a free string) means the
// client can never inject a column name: any other value is rejected with a 400.
public enum LoanSortBy
{
    LoanedAt,
    DueAt,
    BookTitle,
    MemberName
}

public enum SortDirection
{
    Asc,
    Desc
}

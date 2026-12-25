using System.ComponentModel.DataAnnotations;
using Library.Domain.Enums;

namespace Library.Application.Dtos;

// QUERY PARAMETERS for GET /api/loans, gathered in ONE class.
// [FromQuery] on a class: ASP.NET Core fills each property from the query string by name.
//   /api/loans?status=Overdue&memberId=2&from=2026-12-01&sort=DueAt&direction=Asc&page=1&pageSize=10
// Every filter is OPTIONAL (nullable): if the client doesn't send it, we don't filter by it.
// NestJS equivalent: @Query() query: LoanSearchDto
//
// Day 10 Step 4: IValidatableObject = "this class has rules that need SEVERAL properties".
// [ApiController] calls Validate(...) automatically (after the single-field attributes pass),
// so the controller no longer needs its own "if (from > to) return BadRequest(...)".
public class LoanSearchParameters : IValidatableObject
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
    [Range(1, int.MaxValue, ErrorMessage = "Page must be 1 or more.")]
    public int Page { get; set; } = 1;
    public int? PageSize { get; set; }         // null → DefaultPageSize from config

    // CROSS-FIELD rule: needs From AND To, so it can't be an attribute on one property.
    // Each "yield return" is one error. Return nothing → valid.
    // The second argument says which field(s) the error belongs to (the key in "errors").
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From is not null && To is not null && From > To)
        {
            yield return new ValidationResult("'to' must be on or after 'from'.", [nameof(To)]);
        }
    }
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

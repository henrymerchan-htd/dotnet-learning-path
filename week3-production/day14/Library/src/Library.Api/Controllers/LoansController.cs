using System.Diagnostics;
using Library.Api.Authorization;
using Library.Application.Common;
using Library.Application.Dtos;
using Library.Application.Queries;
using Library.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

// Reads go to LoanQueries (fetch and shape). Writes go to ILoanService (rules + transactions).
// Day 10 Step 5: errors are ProblemDetails (see the note in BooksController).
// Day 10 Step 8: [ProducesResponseType] = the CONTRACT of each action, for the docs (OpenAPI/Swagger)
// and for whoever calls the API: "these are the status codes I can return, and this is the body".
// They change NOTHING at runtime; they only describe. Every action can also return 500 (class level).
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[ApiController]
[Route("api/[controller]")]
public class LoansController : ControllerBase
{
    private readonly LoanQueries _loanQueries;
    private readonly ILoanService _loanService;
    private readonly IAuthorizationService _authorization;

    public LoansController(LoanQueries loanQueries, ILoanService loanService, IAuthorizationService authorization)
    {
        _loanQueries = loanQueries;
        _loanService = loanService;
        _authorization = authorization;
    }

    // Day 13 Step 4: RESOURCE-BASED authorization. [Authorize(Policy = ...)] can't be used here,
    // because the attribute runs BEFORE we know the member (it's in the body, or in the loan row).
    // So the action asks IAuthorizationService itself, passing the member id as the "resource".
    private async Task<bool> CanActForMemberAsync(int memberId) =>
        (await _authorization.AuthorizeAsync(User, memberId, Policies.ActForMember)).Succeeded;

    // GET /api/loans?status=Overdue&memberId=2&from=2026-12-01&to=2026-12-31&sort=DueAt&direction=Asc&page=1&pageSize=10
    [AllowAnonymous]   // Day 13: reads are public
    [HttpGet]
    [ProducesResponseType<PagedResult<LoanListItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<LoanListItemResponse>>> Search(
        [FromQuery] LoanSearchParameters search,
        CancellationToken cancellationToken)
    {
        // Day 10 Step 4: the "from <= to" check moved INTO LoanSearchParameters.Validate.
        // If it fails, [ApiController] returns 400 before this line runs.
        PagedResult<LoanListItemResponse> result = await _loanQueries.SearchAsync(search, cancellationToken);
        return Ok(result);
    }

    // GET /api/loans/5
    [AllowAnonymous]   // Day 13: reads are public
    [HttpGet("{id:int}")]
    [ProducesResponseType<LoanListItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LoanListItemResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        LoanListItemResponse? loan = await _loanQueries.GetByIdAsync(id, cancellationToken);
        if (loan is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Loan not found",
                detail: $"Loan {id} was not found.");
        }

        return Ok(loan);
    }

    // POST /api/loans   body: { "bookId": 2, "memberId": 1 }   → borrow a book
    // Day 13: any logged-in user may call it (no token → 401); Step 4: only for THEIR member, or a librarian (else 403).
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [HttpPost]
    [ProducesResponseType<LoanListItemResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LoanListItemResponse>> Borrow(
        [FromBody] BorrowBookRequest request,
        CancellationToken cancellationToken)
    {
        // Day 13 Step 4: Luis (member 2) can borrow for member 2, not for member 1.
        if (!await CanActForMemberAsync(request.MemberId))
        {
            return Forbid();   // → 403 (UseStatusCodePages turns it into ProblemDetails)
        }

        BorrowResult result = await _loanService.BorrowAsync(request.BookId, request.MemberId, cancellationToken);

        switch (result.Status)
        {
            case BorrowStatus.BookNotFound:
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Book not found",
                    detail: $"Book {request.BookId} was not found.");
            case BorrowStatus.MemberNotFound:
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Member not found",
                    detail: $"Member {request.MemberId} was not found.");
            case BorrowStatus.BookNotAvailable:
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Book not available",
                    detail: $"Book {request.BookId} is already on loan.");
        }

        // 201 Created + Location: /api/loans/{id} + the new loan in the body.
        LoanListItemResponse? created = await _loanQueries.GetByIdAsync(result.LoanId!.Value, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.LoanId }, created);
    }

    // POST /api/loans/5/return   → return a book
    // POST (not PUT/PATCH): it's an ACTION with rules, not "replace these fields".
    // Day 13: any logged-in user may call it (no token → 401); Step 4: only for THEIR member, or a librarian (else 403).
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [HttpPost("{id:int}/return")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Return(int id, CancellationToken cancellationToken)
    {
        // Day 13 Step 4: whose loan is it? Load it first, then check the member.
        LoanListItemResponse? existing = await _loanQueries.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Loan not found",
                detail: $"Loan {id} was not found.");
        }
        if (!await CanActForMemberAsync(existing.MemberId))
        {
            return Forbid();
        }

        ReturnStatus status = await _loanService.ReturnAsync(id, cancellationToken);

        return status switch
        {
            ReturnStatus.Returned => NoContent(),
            ReturnStatus.LoanNotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Loan not found",
                detail: $"Loan {id} was not found."),
            ReturnStatus.AlreadyReturned => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Loan already returned",
                detail: $"Loan {id} was already returned."),
            _ => throw new UnreachableException($"Unhandled ReturnStatus: {status}")
        };
    }

    // POST /api/loans/5/renew   body: { "days": 7 }   → keep the book longer
    // Day 10 Step 9. The controller only ASKS the service and TRANSLATES the answer to HTTP.
    // Day 13: any logged-in user may call it (no token → 401); Step 4: only for THEIR member, or a librarian (else 403).
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [HttpPost("{id:int}/renew")]
    [ProducesResponseType<LoanListItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LoanListItemResponse>> Renew(
        int id,
        [FromBody] RenewLoanRequest request,
        CancellationToken cancellationToken)
    {
        // Day 13 Step 4: whose loan is it? Load it first, then check the member.
        LoanListItemResponse? existing = await _loanQueries.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Loan not found",
                detail: $"Loan {id} was not found.");
        }
        if (!await CanActForMemberAsync(existing.MemberId))
        {
            return Forbid();
        }

        // 1. Ask the service (it checks the rules and saves).
        RenewStatus status = await _loanService.RenewAsync(id, request.Days, cancellationToken);

        // 2. Errors → ProblemDetails.
        switch (status)
        {
            case RenewStatus.LoanNotFound:
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Loan not found",
                    detail: $"Loan {id} was not found.");
            case RenewStatus.AlreadyReturned:
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Loan already returned",
                    detail: $"Loan {id} was already returned, so it can't be renewed.");
            case RenewStatus.Overdue:
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Loan is overdue",
                    detail: $"Loan {id} is overdue. Return the book before renewing.");
            case RenewStatus.Renewed:
                break;
            default:
                throw new UnreachableException($"Unhandled RenewStatus: {status}");
        }

        // 3. Success → 200 + the loan with its NEW due date (read fresh, as the client sees it).
        LoanListItemResponse? renewed = await _loanQueries.GetByIdAsync(id, cancellationToken);
        return Ok(renewed);
    }
}

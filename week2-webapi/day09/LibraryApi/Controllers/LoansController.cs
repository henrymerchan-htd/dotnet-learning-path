using LibraryApi.Dtos;
using LibraryApi.Models;
using LibraryApi.Queries;
using LibraryApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryApi.Controllers;

// Reads go to LoanQueries (fetch and shape). Writes go to ILoanService (rules + transactions).
[ApiController]
[Route("api/[controller]")]
public class LoansController : ControllerBase
{
    private readonly LoanQueries _loanQueries;
    private readonly ILoanService _loanService;

    public LoansController(LoanQueries loanQueries, ILoanService loanService)
    {
        _loanQueries = loanQueries;
        _loanService = loanService;
    }

    // GET /api/loans?status=Overdue&memberId=2&from=2026-12-01&to=2026-12-31&sort=DueAt&direction=Asc&page=1&pageSize=10
    [HttpGet]
    public async Task<ActionResult<PagedResult<LoanListItemResponse>>> Search(
        [FromQuery] LoanSearchParameters search,
        CancellationToken cancellationToken)
    {
        // A simple check that needs two fields. Day 10 moves validation to its own place.
        if (search.From is not null && search.To is not null && search.From > search.To)
        {
            return BadRequest("'from' must be before 'to'.");
        }

        PagedResult<LoanListItemResponse> result = await _loanQueries.SearchAsync(search, cancellationToken);
        return Ok(result);
    }

    // GET /api/loans/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<LoanListItemResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        LoanListItemResponse? loan = await _loanQueries.GetByIdAsync(id, cancellationToken);
        return loan is null ? NotFound() : Ok(loan);
    }

    // POST /api/loans   body: { "bookId": 2, "memberId": 1 }   → borrow a book
    [HttpPost]
    public async Task<ActionResult<LoanListItemResponse>> Borrow(
        [FromBody] BorrowBookRequest request,
        CancellationToken cancellationToken)
    {
        BorrowResult result = await _loanService.BorrowAsync(request.BookId, request.MemberId, cancellationToken);

        switch (result.Status)
        {
            case BorrowStatus.BookNotFound:
                return NotFound($"Book {request.BookId} was not found.");
            case BorrowStatus.MemberNotFound:
                return NotFound($"Member {request.MemberId} was not found.");
            case BorrowStatus.BookNotAvailable:
                return Conflict("This book is already on loan.");
        }

        // 201 Created + Location: /api/loans/{id} + the new loan in the body.
        LoanListItemResponse? created = await _loanQueries.GetByIdAsync(result.LoanId!.Value, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.LoanId }, created);
    }

    // POST /api/loans/5/return   → return a book
    // POST (not PUT/PATCH): it's an ACTION with rules, not "replace these fields".
    [HttpPost("{id:int}/return")]
    public async Task<IActionResult> Return(int id, CancellationToken cancellationToken)
    {
        ReturnStatus status = await _loanService.ReturnAsync(id, cancellationToken);

        return status switch
        {
            ReturnStatus.Returned => NoContent(),
            ReturnStatus.LoanNotFound => NotFound(),
            ReturnStatus.AlreadyReturned => Conflict("This loan was already returned."),
            _ => StatusCode(500)
        };
    }
}

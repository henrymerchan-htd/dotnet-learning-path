using Library.Api.Authorization;
using Library.Application.Dtos;
using Library.Application.Queries;
using Library.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

// Members. The loans read goes to MemberQueries (related data).
// Day 10 Step 7: create + get by id go through IMemberService (rule: unique email).
// Day 10 Step 8: [ProducesResponseType] = the CONTRACT of each action, for the docs (OpenAPI/Swagger)
// and for whoever calls the API: "these are the status codes I can return, and this is the body".
// They change NOTHING at runtime; they only describe. Every action can also return 500 (class level).
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[ApiController]
[Route("api/[controller]")]
public class MembersController : ControllerBase
{
    private readonly MemberQueries _memberQueries;
    private readonly IMemberService _memberService;

    public MembersController(MemberQueries memberQueries, IMemberService memberService)
    {
        _memberQueries = memberQueries;
        _memberService = memberService;
    }

    // GET /api/members/5
    [AllowAnonymous]   // Day 13: reads are public
    [HttpGet("{id:int}")]
    [ProducesResponseType<MemberResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MemberResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        MemberResponse? member = await _memberService.GetByIdAsync(id, cancellationToken);

        if (member is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Member not found",
                detail: $"Member {id} was not found.");
        }

        return Ok(member);
    }

    // POST /api/members   body: { "name": "Eva Ruiz", "email": "eva@example.com" }
    [Authorize(Policy = Policies.Librarian)]   // Day 13: only librarians (no token → 401, not a librarian → 403)
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [HttpPost]
    [ProducesResponseType<MemberResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MemberResponse>> Create(
        [FromBody] CreateMemberRequest request,
        CancellationToken cancellationToken)
    {
        CreateMemberResult result = await _memberService.CreateAsync(request, cancellationToken);

        if (result.Status == CreateMemberStatus.EmailTaken)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Email already in use",
                detail: $"A member with the email '{request.NormalizedEmail}' already exists.");
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Member!.Id }, result.Member);
    }

    // GET /api/members/1/loans
    [AllowAnonymous]   // Day 13: reads are public
    [HttpGet("{id:int}/loans")]
    [ProducesResponseType<MemberLoansResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MemberLoansResponse>> GetLoans(int id, CancellationToken cancellationToken)
    {
        MemberLoansResponse? result = await _memberQueries.GetLoansAsync(id, cancellationToken);

        if (result is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Member not found",
                detail: $"Member {id} was not found.");
        }

        return Ok(result);
    }
}

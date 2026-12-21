using LibraryApi.Dtos;
using LibraryApi.Queries;
using Microsoft.AspNetCore.Mvc;

namespace LibraryApi.Controllers;

// Read endpoints for members. It talks to MemberQueries directly: there are no business
// rules here yet (just "fetch and shape"), so there is no MemberService.
[ApiController]
[Route("api/[controller]")]
public class MembersController : ControllerBase
{
    private readonly MemberQueries _memberQueries;

    // Constructor injection this time (not [FromServices]): every action in this
    // controller will use MemberQueries.
    public MembersController(MemberQueries memberQueries)
    {
        _memberQueries = memberQueries;
    }

    // GET /api/members/1/loans
    [HttpGet("{id:int}/loans")]
    public async Task<ActionResult<MemberLoansResponse>> GetLoans(int id, CancellationToken cancellationToken)
    {
        MemberLoansResponse? result = await _memberQueries.GetLoansAsync(id, cancellationToken);

        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }
}

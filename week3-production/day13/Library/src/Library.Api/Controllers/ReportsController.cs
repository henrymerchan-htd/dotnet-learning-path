using Library.Application.Abstractions;
using Library.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

// Day 10 Step 8: [ProducesResponseType] = the CONTRACT of each action, for the docs (OpenAPI/Swagger)
// and for whoever calls the API: "these are the status codes I can return, and this is the body".
// They change NOTHING at runtime; they only describe. Every action can also return 500 (class level).
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
// Day 13: every report is a read → the whole controller is public.
[AllowAnonymous]
[ApiController]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly IReportQueries _reportQueries;

    public ReportsController(IReportQueries reportQueries)
    {
        _reportQueries = reportQueries;
    }

    // GET /api/reports/most-borrowed?top=5&from=2026-01-01&to=2026-12-31
    // Day 10 Step 4: the 3 query values moved into MostBorrowedParameters, which validates
    // itself (top 1–50, from <= to). Invalid → 400 before this action runs.
    // top=100 used to be silently changed to 50; now the client is TOLD it's wrong.
    [HttpGet("most-borrowed")]
    [ProducesResponseType<List<MostBorrowedBookRow>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<MostBorrowedBookRow>>> MostBorrowed(
        [FromQuery] MostBorrowedParameters parameters,
        CancellationToken cancellationToken = default)
    {
        List<MostBorrowedBookRow> rows = await _reportQueries.GetMostBorrowedAsync(
            parameters.Top, parameters.From, parameters.To, cancellationToken);
        return Ok(rows);
    }
}

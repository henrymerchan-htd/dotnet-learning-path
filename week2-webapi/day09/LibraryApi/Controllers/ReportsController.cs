using LibraryApi.Dtos;
using LibraryApi.Queries;
using Microsoft.AspNetCore.Mvc;

namespace LibraryApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly ReportQueries _reportQueries;

    public ReportsController(ReportQueries reportQueries)
    {
        _reportQueries = reportQueries;
    }

    // GET /api/reports/most-borrowed?top=5&from=2026-01-01&to=2026-12-31
    [HttpGet("most-borrowed")]
    public async Task<ActionResult<List<MostBorrowedBookRow>>> MostBorrowed(
        [FromQuery] int top = 5,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        if (from is not null && to is not null && from > to)
        {
            return BadRequest("'from' must be before 'to'.");
        }

        int safeTop = Math.Clamp(top, 1, 50);
        List<MostBorrowedBookRow> rows = await _reportQueries.GetMostBorrowedAsync(safeTop, from, to, cancellationToken);
        return Ok(rows);
    }
}

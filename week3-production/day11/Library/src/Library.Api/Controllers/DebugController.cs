using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

// Day 10 Step 6: LEARNING ONLY. An endpoint that throws on purpose, so we can watch the
// global exception handler at work. It refuses to run outside Development.
// [ApiExplorerSettings(IgnoreApi = true)]: hidden from OpenAPI / Swagger.
[ApiController]
[Route("api/debug")]
[ApiExplorerSettings(IgnoreApi = true)]
public class DebugController : ControllerBase
{
    private readonly IHostEnvironment _environment;

    public DebugController(IHostEnvironment environment)
    {
        _environment = environment;
    }

    // GET /api/debug/throw
    [HttpGet("throw")]
    public IActionResult Throw()
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        throw new InvalidOperationException("Something broke on purpose (Day 10 Step 6 demo).");
    }
}

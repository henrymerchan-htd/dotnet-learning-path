using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

// Day 13 Step 2: "who am I?" A tiny endpoint to SEE what the API reads from a token.
// [Authorize] = "you must be authenticated" (NestJS: @UseGuards(AuthGuard('jwt'))).
// No token / a bad token → 401 before this code runs.
[ApiController]
[Route("api/me")]
[Authorize]
public class MeController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Get()
    {
        // User = the ClaimsPrincipal built from the token by UseAuthentication (NestJS: req.user).
        return Ok(new
        {
            Name = User.Identity?.Name,
            IsAuthenticated = User.Identity?.IsAuthenticated,
            Roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value),
            Claims = User.Claims.Select(c => new { c.Type, c.Value })
        });
    }
}

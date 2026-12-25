using Library.Api.Authorization;
using Library.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

// Day 14: "run the nightly job NOW" (librarians only). Useful for support and for demos:
// it calls the SAME service as the background job, so there is no second copy of the rules.
[ApiController]
[Route("api/jobs")]
[Authorize(Policy = Policies.Librarian)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class JobsController : ControllerBase
{
    private readonly IOverdueReminderService _reminders;

    public JobsController(IOverdueReminderService reminders) => _reminders = reminders;

    // POST /api/jobs/overdue-reminders → { "sent": 1 }
    [HttpPost("overdue-reminders")]
    [ProducesResponseType<OverdueRemindersRunResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<OverdueRemindersRunResponse>> RunOverdueReminders(CancellationToken cancellationToken)
    {
        int sent = await _reminders.SendRemindersAsync(cancellationToken);
        return Ok(new OverdueRemindersRunResponse(sent));
    }
}

public record OverdueRemindersRunResponse(int Sent);

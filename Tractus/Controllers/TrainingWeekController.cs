using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tractus.Dtos;
using Tractus.Mapping;
using Tractus.Services;

namespace Tractus.Controllers;

/* Presentation layer for TrainingWeek resources. AssignSession returns 200 with the
 * updated TrainingWeekResponse rather than 204 No Content — assigning an existing
 * session to a week is a state change on an existing resource (same shape as
 * SessionController.MarkDone), not the creation of a new one, so returning the
 * resulting resource matches this repo's own established pattern more closely than an
 * empty response would.
 *
 * NOTE (phase-12): [Authorize] here as well — training programming data, same reasoning
 * as Session and User/UserProfile. */
[ApiController]
[Route("[controller]")]
[Authorize]
public class TrainingWeekController : ControllerBase
{
    private readonly ITrainingWeekService trainingWeekService;
    private readonly ISessionService sessionService;

    public TrainingWeekController(ITrainingWeekService trainingWeekService, ISessionService sessionService)
    {
        this.trainingWeekService = trainingWeekService;
        this.sessionService = sessionService;
    }

    /// <summary>Returns a single training week by id, or 404 if no week has that id.</summary>
    /// <param name="id">The training week's id.</param>
    [HttpGet("{id}")]
    public async Task<ActionResult<TrainingWeekResponse>> GetById([FromRoute] Guid id)
    {
        var week = await trainingWeekService.GetByIdAsync(id);
        return week is null ? NotFound() : Ok(week.ToResponse());
    }

    /// <summary>Starts a new, empty programmed training week.</summary>
    /// <param name="request">The week's number and start date.</param>
    [HttpPost]
    public async Task<ActionResult<TrainingWeekResponse>> Create([FromBody] TrainingWeekRequest request)
    {
        var week = request.ToEntity();
        await trainingWeekService.AddAsync(week);
        return CreatedAtAction(nameof(GetById), new { id = week.Id }, week.ToResponse());
    }

    /// <summary>Assigns an existing session to an existing training week.</summary>
    /// <param name="weekId">The training week's id.</param>
    /// <param name="sessionId">The session's id.</param>
    [HttpPost("{weekId}/sessions/{sessionId}")]
    public async Task<ActionResult<TrainingWeekResponse>> AssignSession([FromRoute] Guid weekId, [FromRoute] Guid sessionId)
    {
        await trainingWeekService.AssignSessionAsync(weekId, sessionId);
        var week = await trainingWeekService.GetByIdAsync(weekId);
        return Ok(week!.ToResponse());
    }

    /// <summary>Returns just the sessions assigned to a training week, without the week envelope.</summary>
    /// <param name="id">The training week's id.</param>
    // SOLUTION (phase-11 Challenge 5, stretch): reuses SessionResponse — the same DTO
    // SessionController already returns — instead of requiring a client to fetch the
    // whole TrainingWeekResponse just to see which sessions it contains.
    [HttpGet("{id}/sessions")]
    public async Task<ActionResult<IEnumerable<SessionResponse>>> GetSessions([FromRoute] Guid id)
    {
        var week = await trainingWeekService.GetByIdAsync(id);
        if (week is null)
        {
            return NotFound();
        }

        return Ok(week.Sessions.Select(session => session.ToResponse(sessionService.ComputeSiRisk)));
    }
}

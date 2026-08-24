using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tractus.Domain;
using Tractus.Dtos;
using Tractus.Mapping;
using Tractus.Security;
using Tractus.Services;

namespace Tractus.Controllers;

/* Presentation layer for Session resources — the one controller in this branch with
 * GET, POST, and PATCH actions together, per the phase-08 code goal. Same rule as
 * ExerciseController: bind, call the service, map, return, nothing else.
 *
 * NOTE (phase-12): [Authorize] here, with no [AllowAnonymous] anywhere in this file —
 * unlike Exercise, session data is training-specific and every action requires a token,
 * matching the Java branch's catch-all `.anyRequest().authenticated()`. */
[ApiController]
[Route("[controller]")]
[Authorize]
public class SessionController : ControllerBase
{
    private readonly ISessionService sessionService;

    public SessionController(ISessionService sessionService)
    {
        this.sessionService = sessionService;
    }

    /* NOTE (phase-13): owner-scoped — returns only the caller's own sessions. The sub
     * claim is extracted here, in the controller, and passed to the service as a plain
     * string; the service never touches ClaimsPrincipal or Spring/ASP.NET Core security
     * types at all, staying testable without a security context. */
    /// <summary>Returns every session belonging to the authenticated caller, with entries and each entry's SiRisk.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SessionResponse>>> GetAll()
    {
        var sessions = await sessionService.FindAllForUserAsync(User.GetSub());
        return Ok(sessions.Select(session => session.ToResponse(sessionService.ComputeSiRisk)));
    }

    /* NOTE (phase-13): deliberately NOT owner-scoped — any authenticated caller who
     * knows this id can still read this session. This is an IDOR (Insecure Direct
     * Object Reference): authenticated, but not authorised. Left exactly as-is on
     * purpose — phase-14 adds the ownership assertion this action is still missing.
     * Contrast with GetAll() above: that endpoint never accepts an id from the caller at
     * all, so there's nothing to check; here, the caller supplies the id and this action
     * currently trusts it without verifying who actually owns it. */
    /// <summary>Returns a single session by id, or 404 if no session has that id.</summary>
    /// <param name="id">The session's id.</param>
    [HttpGet("{id}")]
    public async Task<ActionResult<SessionResponse>> GetById([FromRoute] Guid id)
    {
        var session = await sessionService.GetByIdAsync(id);
        return session is null ? NotFound() : Ok(session.ToResponse(sessionService.ComputeSiRisk));
    }

    /* NOTE (phase-13): the owning profile is set inside the service, resolved from the
     * caller's own sub — SessionRequest has no field for it at all, so there is nothing
     * in the request body a client could tamper with to create a session under someone
     * else's profile. */
    /// <summary>Starts a new, empty session on the given date, owned by the authenticated caller.</summary>
    /// <param name="request">The session's date.</param>
    [HttpPost]
    public async Task<ActionResult<SessionResponse>> Create([FromBody] SessionRequest request)
    {
        var session = await sessionService.CreateForUserAsync(request.ToEntity(), User.GetSub());
        return CreatedAtAction(nameof(GetById), new { id = session.Id }, session.ToResponse(sessionService.ComputeSiRisk));
    }

    /// <summary>Adds a new entry to an existing session.</summary>
    /// <param name="id">The session's id.</param>
    /// <param name="request">The exercise and prescription for the new entry.</param>
    /* POST, not PUT — adding to a collection, not replacing the session. The session
     * itself isn't being replaced; a new entry is being appended to it.
     * POST /Session/{id}/entries is the idiomatic REST shape for appending to a
     * sub-resource, mirrored directly from the Java branch's identical reasoning. */
    [HttpPost("{id}/entries")]
    public async Task<ActionResult<SessionResponse>> AddEntry([FromRoute] Guid id, [FromBody] SessionEntryRequest request)
    {
        await sessionService.AddEntryToSessionAsync(id, request.ExerciseId, request.Mode, request.Laterality,
            request.Sets, request.Reps, request.Resistance, request.ResistanceUnit, request.DistanceM, request.TimeMin);

        var session = await sessionService.GetByIdAsync(id);
        return CreatedAtAction(nameof(GetById), new { id }, session!.ToResponse(sessionService.ComputeSiRisk));
    }

    /// <summary>Marks a session entry done or not done.</summary>
    /// <param name="sessionId">The session's id.</param>
    /// <param name="entryId">The entry's id.</param>
    /// <param name="request">The new done state.</param>
    /* PATCH, not PUT — see the phase-08 README's Evaluate goal. Marking an entry done
     * changes one field on an entry that already fully exists; PUT implies replacing
     * the whole resource. MarkDoneRequest carries only the field actually changing. */
    [HttpPatch("{sessionId}/entries/{entryId}/done")]
    public async Task<ActionResult<SessionEntryResponse>> MarkDone(
        [FromRoute] Guid sessionId, [FromRoute] Guid entryId, [FromBody] MarkDoneRequest request)
    {
        var entry = await sessionService.MarkEntryDoneAsync(sessionId, entryId, request.Done);
        return Ok(entry.ToResponse(sessionService.ComputeSiRisk(entry)));
    }

    /// <summary>Deletes a session, and (via cascade delete) every entry it contains.</summary>
    /// <param name="id">The session's id.</param>
    /// <returns>204 No Content on success, 404 if no session has that id.</returns>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteById([FromRoute] Guid id)
    {
        var session = await sessionService.GetByIdAsync(id);
        if (session is null)
        {
            return NotFound();
        }

        sessionService.Delete(session);
        return NoContent();
    }

    /// <summary>Returns a count of entries at each SiRisk level for one session.</summary>
    /// <param name="sessionId">The session's id.</param>
    // SOLUTION (phase-08 Challenge 5, stretch): a thin pass-through to
    // ISessionService.SummarizeSiRiskAsync() — the controller's entire job here is
    // still just bind, call the service, return.
    [HttpGet("{sessionId}/si-risk-summary")]
    public async Task<ActionResult<IReadOnlyDictionary<SiRiskLevel, int>>> GetSiRiskSummary([FromRoute] Guid sessionId)
    {
        return Ok(await sessionService.SummarizeSiRiskAsync(sessionId));
    }
}

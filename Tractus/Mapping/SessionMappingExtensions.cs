using Mapster;
using Tractus.Domain;
using Tractus.Dtos;

namespace Tractus.Mapping;

/* Compare this file to the previous commit. entry.Adapt<SessionEntryResponse>() handles
 * every scalar field, including flattening Exercise.Id/Exercise.Name into
 * ExerciseId/ExerciseName by Mapster's naming convention — no configuration needed for
 * that either. SiRisk still can't be generated: it needs a call back into
 * SessionService, which no mapper (hand-rolled or generated) can do on its own. It's set
 * explicitly, after the adapt, via a record `with` expression — the smallest possible
 * amount of code left once the boilerplate is gone.
 *
 * session.Adapt<SessionResponse>() only actually earns its keep for Id/Date — Entries
 * gets overwritten immediately afterward for the same SiRisk reason. Session has so few
 * scalar fields that hand-writing this one would arguably be just as clear; it's kept
 * on Mapster here for consistency with ExerciseMappingExtensions, not because it saves
 * meaningful code. */
public static class SessionMappingExtensions
{
    public static SessionEntryResponse ToResponse(this SessionEntry entry, SiRiskLevel siRisk)
    {
        var response = entry.Adapt<SessionEntryResponse>();
        return response with { SiRisk = siRisk };
    }

    public static SessionResponse ToResponse(this Session session, Func<SessionEntry, SiRiskLevel> computeSiRisk)
    {
        var response = session.Adapt<SessionResponse>();
        return response with { Entries = session.Entries.Select(e => e.ToResponse(computeSiRisk(e))).ToList() };
    }

    public static Session ToEntity(this SessionRequest request) => new(Guid.NewGuid(), request.Date);
}

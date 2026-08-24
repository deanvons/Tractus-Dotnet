using Tractus.Domain;
using Tractus.Dtos;

namespace Tractus.Mapping;

/* Hand-rolled, same reasoning as ExerciseMappingExtensions. SiRisk is passed in as a
 * parameter, computed by the caller (SessionService.ComputeSiRisk()) rather than derived
 * here — no mapper, hand-rolled or generated, can call back into a service on its own. */
public static class SessionMappingExtensions
{
    public static SessionEntryResponse ToResponse(this SessionEntry entry, SiRiskLevel siRisk) =>
        new(entry.Id, entry.Exercise.Id, entry.Exercise.Name, entry.Mode, entry.Laterality,
            entry.Done, entry.Sets, entry.Reps, entry.Resistance, entry.ResistanceUnit,
            entry.DistanceM, entry.TimeMin, siRisk);

    public static SessionResponse ToResponse(this Session session, Func<SessionEntry, SiRiskLevel> computeSiRisk) =>
        new(session.Id, session.Date, session.Entries.Select(e => e.ToResponse(computeSiRisk(e))).ToList());

    public static Session ToEntity(this SessionRequest request) => new(Guid.NewGuid(), request.Date);
}

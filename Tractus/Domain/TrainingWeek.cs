using System.ComponentModel.DataAnnotations;

namespace Tractus.Domain;

/* Represents a programmed training week — a grouping of Session objects under a week
 * number and a start date.
 *
 * DELIBERATE (see review-flags.md, "Phase 01 — TrainingWeek introduced a phase earlier
 * than in Java"): the Java reference repo doesn't introduce TrainingWeek as a class
 * until phase-10. The .NET phase plan introduces it here instead, alongside the other
 * five domain classes, so this class was designed from the PRD's one-line description
 * ("a grouping of sessions into a programmed week") rather than ported from a reference
 * implementation.
 *
 * NOTE (phase-10): now a real EF Core entity — see TractusDbContext.OnModelCreating()
 * for the Session relationship configuration. Session.TrainingWeekId is a shadow
 * property, same pattern as SessionEntry's ExerciseId/SessionId since phase-05. */
public class TrainingWeek
{
    // Id, WeekNumber, and StartDate are private-set auto-properties — see the phase-05
    // README for why phase-01's readonly fields became this shape instead.
    public Guid Id { get; private set; }

    /* SOLUTION (phase-10 Challenge 3): a training week number should be between 1 and
     * 52. Verified empirically: `dotnet ef migrations add` after adding this still
     * scaffolds a migration file (the command always creates one), but its Up()/Down()
     * bodies are empty — [Range] is a validation-only attribute, read by ASP.NET Core's
     * model validation, never by EF Core's migration pipeline. No CHECK constraint, no
     * schema change of any kind. (The empirical migration used to confirm this was
     * removed via `dotnet ef migrations remove` — nothing to see in this branch's
     * Migrations/ folder from this challenge.) */
    [Range(1, 52)]
    public int WeekNumber { get; private set; }

    public DateOnly StartDate { get; private set; }

    /* sessions is the backing field EF Core populates directly for the Sessions
     * navigation — same pattern as Session.entries since phase-05. The list reference
     * itself never changes after construction; only its contents do, via AddSession()
     * or EF Core materializing rows into it. */
    private readonly List<Session> sessions = new();

    public TrainingWeek(Guid id, int weekNumber, DateOnly startDate)
    {
        Id = id;
        WeekNumber = weekNumber;
        StartDate = startDate;
    }

    // NOTE: EF Core materialization constructor.
    private TrainingWeek()
    {
    }

    public void AddSession(Session session) => sessions.Add(session);

    public IReadOnlyList<Session> Sessions => sessions.AsReadOnly();

    /* SOLUTION (phase-10 Challenge 5, stretch): derived, never stored — same principle
     * SessionService.ComputeSiRisk() established in phase-07, just expressed as a
     * property instead of a service method since it needs no repository call. Verified
     * empirically alongside Challenge 3, same result: EF Core doesn't map this into the
     * model at all — a get-only property with an expression body (no setter, no
     * backing field of its own) doesn't match EF Core's convention for "this is a
     * column," so scaffolding a migration after adding this produces an empty one, same
     * as WeekNumber's [Range] above. */
    public int TotalSessions => sessions.Count;

    public override string ToString() =>
        $"TrainingWeek{{WeekNumber={WeekNumber}, StartDate={StartDate}, Sessions={sessions.Count}}}";
}

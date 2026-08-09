namespace Tractus.Domain;

/* Represents a programmed training week — a grouping of Session objects under a week
 * number and a start date.
 *
 * DELIBERATE (see review-flags.md, "Phase 01 — TrainingWeek introduced a phase earlier
 * than in Java"): the Java reference repo doesn't introduce TrainingWeek as a class
 * until phase-10. The .NET phase plan introduces it here instead, alongside the other
 * five domain classes, so this class was designed from the PRD's one-line description
 * ("a grouping of sessions into a programmed week") rather than ported from a reference
 * implementation. It follows the same ownership pattern as UserProfile.Sessions below,
 * for consistency within this phase.
 *
 * No foreign key exists yet — Session has no reference back to the TrainingWeek that
 * contains it. That arrives in phase-10, once EF Core is in the picture and a real
 * schema needs to express the relationship both ways. For now, this is exactly the same
 * kind of in-memory, one-directional composition as every other relationship in this
 * phase. */
public class TrainingWeek
{
    // Id, WeekNumber, and StartDate are readonly — a training week's identity, its
    // position in a program, and when it starts do not change after construction.
    private readonly Guid id;
    private readonly int weekNumber;
    private readonly DateOnly startDate;

    private readonly List<Session> sessions;

    public TrainingWeek(Guid id, int weekNumber, DateOnly startDate)
    {
        this.id = id;
        this.weekNumber = weekNumber;
        this.startDate = startDate;
        sessions = new List<Session>();
    }

    public void AddSession(Session session) => sessions.Add(session);

    public Guid Id => id;
    public int WeekNumber => weekNumber;
    public DateOnly StartDate => startDate;
    public IReadOnlyList<Session> Sessions => sessions.AsReadOnly();

    public override string ToString() =>
        $"TrainingWeek{{WeekNumber={weekNumber}, StartDate={startDate}, Sessions={sessions.Count}}}";
}

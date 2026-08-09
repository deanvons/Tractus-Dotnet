namespace Tractus.Domain;

/* Represents a single planned or completed exercise within a session.
 *
 * A SessionEntry serves as both plan and log — it exists before the session happens
 * (Done: false) and is updated when the athlete completes it (Done: true).
 *
 * Mode declares the prescription — how the entry is structured and which measurement
 * fields are meaningful (see Mode.cs). Laterality declares which side the movement is
 * performed on. Both are enums here, not strings — the phase-plan calls these out
 * explicitly as the closed-value fields this phase should enumise (see the phase-01
 * README's "Why we made this decision" for the full reasoning, and review-flags.md for
 * the judgment call this required, since neither field had a direct precedent to port).
 *
 * Resistance is kept as a number so the service layer can do arithmetic in a later
 * phase (e.g. summing load across a session). ResistanceUnit lives separately so kg,
 * W, or anything else the sport demands can be expressed without losing the queryable
 * number.
 *
 * SessionId and ExerciseId — the two foreign keys this entity needs — are configured as
 * shadow properties in TractusDbContext.OnModelCreating. Neither appears anywhere in
 * this file; EF Core tracks them without a corresponding C# property at all. */
public class SessionEntry
{
    // Id, Exercise, Mode, and Laterality are private-set auto-properties — the identity
    // of an entry, which exercise it refers to, its prescription type, and which side
    // it's performed on are still not meant to change after construction; see the
    // phase-05 README for why they can't stay readonly fields the way phase-01 had them.
    public Guid Id { get; private set; }
    public Exercise Exercise { get; private set; } = null!;
    public Mode Mode { get; private set; }
    public Laterality Laterality { get; private set; }

    public SessionEntry(Guid id, Exercise exercise, Mode mode, Laterality laterality,
        bool done, int sets, int reps, double resistance, string resistanceUnit,
        double distanceM, double timeMin)
    {
        Id = id;
        Exercise = exercise;
        Mode = mode;
        Laterality = laterality;
        Done = done;
        Sets = sets;
        Reps = reps;
        Resistance = resistance;
        ResistanceUnit = resistanceUnit;
        DistanceM = distanceM;
        TimeMin = timeMin;
    }

    // NOTE: EF Core materialization constructor.
    private SessionEntry()
    {
    }

    // Done and every measurement field below are plain mutable auto-properties —
    // correcting a logged value or marking an entry complete are legitimate operations
    // on an entry that already exists. This is the direct contrast with Exercise, where
    // mutation only happens through the named Reclassify() method.
    public bool Done { get; set; }
    public int Sets { get; set; }
    public int Reps { get; set; }
    public double Resistance { get; set; }
    public string ResistanceUnit { get; set; } = null!;
    public double DistanceM { get; set; }
    public double TimeMin { get; set; }

    public override string ToString()
    {
        var status = Done ? "[done]   " : "[pending]";
        var measurement = "";
        if (Sets > 0) measurement += $"{Sets} sets  ";
        if (Reps > 0) measurement += $"{Reps} reps  ";
        if (TimeMin > 0) measurement += $"{TimeMin} min  ";
        if (DistanceM > 0) measurement += $"{DistanceM} m  ";
        if (Resistance > 0) measurement += $"{Resistance} {ResistanceUnit}";

        return $"  {status}  {Exercise.Name,-22}  {Mode,-14}  {Laterality,-9}  {measurement.Trim()}";
    }
}

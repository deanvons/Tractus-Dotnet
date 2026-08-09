namespace Tractus.Domain;

/* Represents a single planned or completed exercise within a session.
 *
 * A SessionEntry serves as both plan and log — it exists before the session happens
 * (Done: false) and is updated when the athlete completes it (Done: true).
 *
 * Mode declares the prescription — how the entry is structured and which measurement
 * fields are meaningful (see Mode.cs). Laterality declares which side the movement is
 * performed on. Both are enums here, not strings — the phase-plan calls these out
 * explicitly as the closed-value fields this phase should enumise (see the phase
 * README's "Why we made this decision" for the full reasoning, and review-flags.md for
 * the judgment call this required, since neither field had a direct precedent to port).
 *
 * Resistance is kept as a number so the service layer can do arithmetic in a later
 * phase (e.g. summing load across a session). ResistanceUnit lives separately so kg,
 * W, or anything else the sport demands can be expressed without losing the queryable
 * number. */
public class SessionEntry
{
    // Id, Exercise, Mode, and Laterality are readonly — the identity of an entry, which
    // exercise it refers to, its prescription type, and which side it's performed on
    // never change after construction.
    private readonly Guid id;
    private readonly Exercise exercise;
    private readonly Mode mode;
    private readonly Laterality laterality;

    public SessionEntry(Guid id, Exercise exercise, Mode mode, Laterality laterality,
        bool done, int sets, int reps, double resistance, string resistanceUnit,
        double distanceM, double timeMin)
    {
        this.id = id;
        this.exercise = exercise;
        this.mode = mode;
        this.laterality = laterality;
        Done = done;
        Sets = sets;
        Reps = reps;
        Resistance = resistance;
        ResistanceUnit = resistanceUnit;
        DistanceM = distanceM;
        TimeMin = timeMin;
    }

    public Guid Id => id;
    public Exercise Exercise => exercise;
    public Mode Mode => mode;
    public Laterality Laterality => laterality;

    // Done and every measurement field below are plain mutable auto-properties —
    // correcting a logged value or marking an entry complete are legitimate operations
    // on an entry that already exists. This is the direct contrast with Exercise, where
    // every field is readonly.
    public bool Done { get; set; }
    public int Sets { get; set; }
    public int Reps { get; set; }
    public double Resistance { get; set; }
    public string ResistanceUnit { get; set; }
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

        return $"  {status}  {exercise.Name,-22}  {mode,-14}  {laterality,-9}  {measurement.Trim()}";
    }
}

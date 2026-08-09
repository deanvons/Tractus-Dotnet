namespace Tractus.Domain;

/* NOTE: Mode is a closed set of prescription types for a SessionEntry — how the entry
 * is structured and which measurement fields are meaningful for it. SetRep uses Sets +
 * Reps + Resistance. SetTime uses Sets + TimeMin + DistanceM. Emom uses Sets + Reps with
 * an implied interval. SetRepPerSide is SetRep performed unilaterally (see Laterality).
 * Not every field on SessionEntry is populated for every mode. */
public enum Mode
{
    SetRep,
    SetRepPerSide,
    Emom,
    SetTime
}

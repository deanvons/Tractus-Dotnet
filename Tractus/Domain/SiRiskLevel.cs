namespace Tractus.Domain;

/* A derived risk level for a single SessionEntry's load on the SI (sacroiliac) joint —
 * never stored, always computed by SessionService.ComputeSiRisk() from a SessionEntry's
 * Laterality and its Exercise's MovementPredictability. See the phase-07 README for the
 * full reasoning and review-flags.md for how this compares to the Java branch. */
public enum SiRiskLevel
{
    Low,
    LowMedium,
    Medium,
    MediumHigh,
    High
}

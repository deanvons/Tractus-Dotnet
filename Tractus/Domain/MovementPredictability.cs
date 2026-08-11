namespace Tractus.Domain;

// How controlled or externally-driven a movement is — a catalogue-level attribute of an
// Exercise, unlike Laterality (which varies per use and lives on SessionEntry instead).
// Feeds into SessionService.ComputeSiRisk() alongside a SessionEntry's own Laterality.
public enum MovementPredictability
{
    Controlled,
    Dynamic,
    Unpredictable
}

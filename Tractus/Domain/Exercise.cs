using System.ComponentModel.DataAnnotations;

namespace Tractus.Domain;

/* Represents a single exercise in the Tractus catalogue.
 *
 * At this stage the model is intentionally flat — Category, MovementPattern, and
 * PrimaryMuscle are plain strings. Category is a closed set of movement-based categories
 * and would be a natural enum candidate, but this repo only enumises the fields the
 * phase-01 plan called out (SessionEntry's Mode and Laterality) — see phase-01's README
 * for why.
 *
 * DELIBERATE: This is a plain class with an explicit constructor, not a C# `record`.
 * A positional record would give you the constructor, accessors, ToString(), and value
 * equality below for free, in one line. That's exactly why this repo doesn't use one:
 * the point is to see the mechanics of a class before a language feature automates them
 * away. Records are worth knowing for real projects; they're just not the teaching form
 * here. */
public class Exercise
{
    /* NOTE: every property below is now `{ get; private set; }`, not the readonly
     * field + expression-bodied getter from phase-01. EF Core's change-tracking update
     * model needs ordinary C# code to be able to mutate a tracked entity — SaveChanges()
     * writes whatever the property values are at the time it's called, and there's no
     * way to change a readonly field's value from application code after construction.
     * See the phase-05 README's "Why we made this decision" for the full reasoning, and
     * review-flags.md for why this wasn't obvious from the phase plan alone. */
    [Key]
    public Guid Id { get; private set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; private set; } = null!;

    // Movement-based category — e.g. Hinge Power, Anti-Rotation / SI, Lateral Lower Body.
    [Required]
    [MaxLength(100)]
    public string Category { get; private set; } = null!;

    // The specific movement the body is performing — what it is doing.
    // Examples: Press, Pull, Hinge, Squat, Anti-Rotation, Carry.
    [Required]
    [MaxLength(100)]
    public string MovementPattern { get; private set; } = null!;

    // The primary muscle targeted — where the athlete feels the work.
    // SOLUTION (phase-09 Challenge 3): MaxLength 100 -> 150, see Migrations/*_IncreasePrimaryMuscleLength.cs.
    [Required]
    [MaxLength(150)]
    public string PrimaryMuscle { get; private set; } = null!;

    /* NOTE: added in phase-07 — a catalogue-level attribute, unlike SessionEntry's
     * Laterality (which is a per-use choice, not fixed per exercise). Feeds into
     * SessionService.ComputeSiRisk() alongside a SessionEntry's own Laterality. This is
     * the public constructor's first parameter-list change since phase-01; every
     * existing call site needed an explicit value — there was no sensible default. */
    public MovementPredictability MovementPredictability { get; private set; }

    public Exercise(Guid id, string name, string category, string movementPattern,
        string primaryMuscle, MovementPredictability movementPredictability)
    {
        Id = id;
        Name = name;
        Category = category;
        MovementPattern = movementPattern;
        PrimaryMuscle = primaryMuscle;
        MovementPredictability = movementPredictability;
    }

    // NOTE: EF Core materialization constructor — reflection can set private-set
    // auto-properties directly, bypassing this constructor's body entirely. It exists
    // only so EF Core has something parameterless to call.
    private Exercise()
    {
    }

    // The one sanctioned way to change an exercise's category after creation — mutation
    // stays a named, intentional operation instead of an open setter.
    public void Reclassify(string newCategory)
    {
        Category = newCategory;
    }

    public override string ToString() =>
        $"Exercise{{Id={Id}, Name='{Name}', Category='{Category}', MovementPattern='{MovementPattern}', PrimaryMuscle='{PrimaryMuscle}', MovementPredictability={MovementPredictability}}}";
}

namespace Tractus.Domain;

/* Represents a single exercise in the Tractus catalogue.
 *
 * At this stage the model is intentionally flat — Category, MovementPattern, and
 * PrimaryMuscle are plain strings. As the domain grows these could expand — Category
 * is a closed set of movement-based categories and would be a natural enum candidate,
 * but this phase only enumises the fields the phase plan calls out (SessionEntry's
 * Mode and Laterality) — see the phase README for why.
 *
 * In phase-05 we introduce EF Core entities. At that point you'll also notice this
 * class needs a constructor EF Core can use to materialize objects from query results
 * (a private parameterless one is enough — EF Core doesn't need it public). We leave
 * it out here deliberately: there's no reason for it yet, and adding it silently would
 * hide the reason it exists.
 *
 * DELIBERATE: This is a plain class with an explicit constructor, not a C# `record`.
 * A positional record — `public record Exercise(Guid Id, string Name, string Category,
 * string MovementPattern, string PrimaryMuscle);` — would give you the constructor,
 * accessors, ToString(), and value equality below for free, in one line. That's exactly
 * why this phase doesn't use one: the point here is to see the mechanics of a class —
 * fields, a constructor, properties — before a language feature automates them away.
 * Records are worth knowing for real projects; they're just not the teaching form here. */
public class Exercise
{
    // All fields are readonly — an Exercise is defined once and does not change.
    // readonly here is not a framework requirement; it's a deliberate choice that
    // signals immutability and lets the compiler enforce that every field is set
    // exactly once, in the constructor.
    private readonly Guid id;
    private readonly string name;

    // Movement-based category — e.g. Hinge Power, Anti-Rotation / SI, Lateral Lower Body.
    private readonly string category;

    // The specific movement the body is performing — what it is doing.
    // Examples: Press, Pull, Hinge, Squat, Anti-Rotation, Carry.
    private readonly string movementPattern;

    // The primary muscle targeted — where the athlete feels the work.
    private readonly string primaryMuscle;

    public Exercise(Guid id, string name, string category, string movementPattern, string primaryMuscle)
    {
        this.id = id;
        this.name = name;
        this.category = category;
        this.movementPattern = movementPattern;
        this.primaryMuscle = primaryMuscle;
    }

    public Guid Id => id;
    public string Name => name;
    public string Category => category;
    public string MovementPattern => movementPattern;
    public string PrimaryMuscle => primaryMuscle;

    public override string ToString() =>
        $"Exercise{{Id={id}, Name='{name}', Category='{category}', MovementPattern='{movementPattern}', PrimaryMuscle='{primaryMuscle}'}}";
}

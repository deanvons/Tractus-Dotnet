namespace Tractus.Domain;

// A SessionEntry's laterality — whether the movement is performed with both sides
// together, or one side at a time. Bilateral is the default for most entries.
public enum Laterality
{
    Bilateral,
    Left,
    Right
}

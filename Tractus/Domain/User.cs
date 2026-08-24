using System.ComponentModel.DataAnnotations;

namespace Tractus.Domain;

/* Represents an authenticated user of the Tractus system.
 *
 * User holds identity only — who you are. Training context, preferences, and history
 * live in UserProfile, which has a one-to-one relationship with this class. The split
 * reflects a pattern common in real applications: authentication concerns (username,
 * email, credentials) are kept separate from domain-specific data so each can evolve
 * independently.
 *
 * In phase-12, User will gain a Sub field (the Keycloak subject claim) when JWT
 * authentication is introduced. That field has no place on UserProfile, and training
 * history has no place on User — the separation earns its keep then.
 *
 * NOTE (phase-10): now a real EF Core entity. DbSet<User> Users maps, by EF Core's
 * default pluralization convention, to a table named "Users" — which happens to dodge
 * Postgres's reserved `user` keyword without any explicit [Table(...)] naming anywhere
 * in this file. See the phase-10 README's "Why we made this decision" for why that's
 * worth understanding, not just relying on. */
public class User
{
    // All properties are private-set auto-properties — see the phase-05 README for why
    // phase-01's readonly fields became this shape instead.
    [Key]
    public Guid Id { get; private set; }

    [Required]
    [MaxLength(100)]
    public string Username { get; private set; } = null!;

    [Required]
    [MaxLength(255)]
    [EmailAddress]
    public string Email { get; private set; } = null!;

    public User(Guid id, string username, string email)
    {
        Id = id;
        Username = username;
        Email = email;
    }

    // NOTE: EF Core materialization constructor.
    private User()
    {
    }

    public override string ToString() => $"User{{Username='{Username}', Email='{Email}'}}";
}

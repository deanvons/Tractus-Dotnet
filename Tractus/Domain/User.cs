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
 * In phase-13, User gains a Sub field (the Keycloak subject claim) now that JWT
 * authentication is introduced. That field has no place on UserProfile, and training
 * history has no place on User — the separation earns its keep here.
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

    /* NOTE (phase-13): Sub is Keycloak's stable, opaque identifier for a user — unlike
     * Username or Email, it never changes even if either of those is edited in
     * Keycloak's admin console. Nullable because a User created manually via POST /User
     * (still a legitimate path — see UserController.Create) has no Keycloak identity
     * until they actually log in; UserService.FindOrProvisionAsync sets Sub the first
     * time that happens, and never changes it afterward. */
    [MaxLength(255)]
    public string? Sub { get; private set; }

    public User(Guid id, string username, string email, string? sub)
    {
        Id = id;
        Username = username;
        Email = email;
        Sub = sub;
    }

    // NOTE: EF Core materialization constructor.
    private User()
    {
    }

    /* SOLUTION (phase-13 Challenge 3): the one sanctioned way to link an existing User
     * (created manually via POST /User, Sub still null) to a Keycloak identity —
     * mutation stays a named, intentional operation, same reasoning as
     * Exercise.Reclassify(). Only valid going from null to a value; UserService never
     * calls this on a User that already has a Sub. */
    public void LinkToKeycloakIdentity(string sub)
    {
        Sub = sub;
    }

    public override string ToString() => $"User{{Username='{Username}', Email='{Email}'}}";
}

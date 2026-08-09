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
 * history has no place on User — the separation earns its keep then. */
public class User
{
    // All fields are readonly — a user's identity does not change after creation.
    private readonly Guid id;
    private readonly string username;
    private readonly string email;

    public User(Guid id, string username, string email)
    {
        this.id = id;
        this.username = username;
        this.email = email;
    }

    public Guid Id => id;
    public string Username => username;
    public string Email => email;

    public override string ToString() => $"User{{Username='{username}', Email='{email}'}}";
}

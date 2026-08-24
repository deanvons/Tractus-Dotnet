using System.Security.Claims;
using Tractus.Domain;
using Tractus.Persistence;
using Tractus.Security;

namespace Tractus.Services;

/* Depends on IUserRepository and IUserProfileRepository — the concrete reason is
 * FindOrProvisionAsync(), the same cross-entity shape UserProfileService.CreateForUserAsync
 * already established.
 *
 * SOLUTION (phase-13 Challenge 4, stretch): also depends on TractusDbContext directly,
 * a deliberate, narrow exception to this repo's usual "services only see repository
 * interfaces" rule (every other service in this codebase holds none). It exists for
 * exactly one thing — wrapping FindOrProvisionAsync()'s writes in a single database
 * transaction via Database.BeginTransactionAsync(), something no repository method
 * spanning two repositories could do on its own. UserRepository, UserProfileRepository,
 * and this transaction all share the same scoped TractusDbContext instance within one
 * HTTP request, which is what makes wrapping them together actually work. */
public class UserService : IUserService
{
    private readonly IUserRepository userRepository;
    private readonly IUserProfileRepository userProfileRepository;
    private readonly TractusDbContext context;

    public UserService(IUserRepository userRepository, IUserProfileRepository userProfileRepository,
        TractusDbContext context)
    {
        this.userRepository = userRepository;
        this.userProfileRepository = userProfileRepository;
        this.context = context;
    }

    public Task<User?> GetByIdAsync(Guid id) => userRepository.GetByIdAsync(id);

    /* NOTE (phase-13): three paths now, same return shape either way — the caller (GET
     * /User/me) doesn't know or care which one ran.
     *   Return login  — a User with this sub already exists. Its profile is loaded and
     *                   returned. No writes happen.
     *   Backfill login — SOLUTION (phase-13 Challenge 3): no User has this sub, but one
     *                   already exists with this username or email (created manually via
     *                   POST /User, Sub still null). That row is linked to this Keycloak
     *                   identity via LinkToKeycloakIdentity() instead of inserting a
     *                   colliding duplicate. If it already has a profile too, that's
     *                   reused rather than creating a second one — UserProfile -> User is
     *                   a real one-to-one relationship; a second profile for the same
     *                   User would violate it.
     *   First login   — no match by sub, username, or email. A new User and UserProfile
     *                   are created from the token's claims, in one transaction (Challenge 4).
     * A User already linked to a DIFFERENT Keycloak identity (Sub set, but not equal to
     * this sub, reached only if a username/email collision points at it) is a genuine
     * data-integrity conflict, not something to silently paper over — this throws rather
     * than guessing which identity should win.
     * preferred_username/email are read directly here, not through
     * ClaimsPrincipalExtensions — this is the one call site that needs them, unlike sub,
     * which both this method and SessionController need. */
    public async Task<UserProfile> FindOrProvisionAsync(ClaimsPrincipal principal)
    {
        var sub = principal.GetSub();

        var existingUser = await userRepository.FindBySubAsync(sub);
        if (existingUser is not null)
        {
            return await userProfileRepository.GetByUserIdAsync(existingUser.Id)
                ?? throw new InvalidOperationException(
                    $"User exists but has no profile — data integrity error for sub: {sub}");
        }

        var username = principal.FindFirst("preferred_username")?.Value
            ?? throw new InvalidOperationException("Token has no preferred_username claim.");
        var email = principal.FindFirst("email")?.Value
            ?? throw new InvalidOperationException("Token has no email claim.");

        await using var transaction = await context.Database.BeginTransactionAsync();

        var manualUser = await userRepository.FindByUsernameAsync(username)
            ?? await userRepository.FindByEmailAsync(email);

        User user;
        if (manualUser is not null)
        {
            if (manualUser.Sub is not null)
            {
                throw new InvalidOperationException(
                    $"User '{username}' already exists and is linked to a different Keycloak identity.");
            }

            manualUser.LinkToKeycloakIdentity(sub);
            userRepository.Update(manualUser);
            user = manualUser;
        }
        else
        {
            user = new User(Guid.NewGuid(), username, email, sub);
            await userRepository.AddAsync(user);
        }

        var profile = await userProfileRepository.GetByUserIdAsync(user.Id);
        if (profile is null)
        {
            profile = new UserProfile(Guid.NewGuid(), user, username);
            await userProfileRepository.AddAsync(profile);
        }

        await transaction.CommitAsync();
        return profile;
    }

    /* The uniqueness check this phase's code goal is about. See review-flags.md's
     * phase-11 entry: this is the ONLY enforcement in this branch — there's no DB-level
     * UNIQUE constraint backing it up, so two concurrent requests for the same username
     * could both pass this check before either insert completes (Challenge 1 asks you
     * to reason through exactly that race). Real, useful, and honestly incomplete. */
    public async Task AddAsync(User user)
    {
        if (await userRepository.FindByUsernameAsync(user.Username) is not null)
        {
            throw new ArgumentException($"Username '{user.Username}' is already taken.", nameof(user));
        }

        if (await userRepository.FindByEmailAsync(user.Email) is not null)
        {
            throw new ArgumentException($"Email '{user.Email}' is already registered.", nameof(user));
        }

        await userRepository.AddAsync(user);
    }
}

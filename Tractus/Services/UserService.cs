using System.Security.Claims;
using Tractus.Domain;
using Tractus.Persistence;
using Tractus.Security;

namespace Tractus.Services;

// Depends on both IUserRepository and IUserProfileRepository — the concrete reason is
// FindOrProvisionAsync(), the same cross-entity shape UserProfileService.CreateForUserAsync
// already established.
public class UserService : IUserService
{
    private readonly IUserRepository userRepository;
    private readonly IUserProfileRepository userProfileRepository;

    public UserService(IUserRepository userRepository, IUserProfileRepository userProfileRepository)
    {
        this.userRepository = userRepository;
        this.userProfileRepository = userProfileRepository;
    }

    public Task<User?> GetByIdAsync(Guid id) => userRepository.GetByIdAsync(id);

    /* NOTE (phase-13): two paths, same return shape either way — the caller (GET
     * /User/me) doesn't know or care which one ran.
     *   First login  — no User with this sub exists yet. A User and a UserProfile are
     *                  created from the token's claims and returned.
     *   Return login — a User with this sub already exists. Its profile is loaded and
     *                  returned. No writes happen.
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

        var user = new User(Guid.NewGuid(), username, email, sub);
        await userRepository.AddAsync(user);

        var profile = new UserProfile(Guid.NewGuid(), user, username);
        await userProfileRepository.AddAsync(profile);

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

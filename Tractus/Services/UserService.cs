using Tractus.Domain;
using Tractus.Persistence;

namespace Tractus.Services;

public class UserService : IUserService
{
    private readonly IUserRepository userRepository;

    public UserService(IUserRepository userRepository)
    {
        this.userRepository = userRepository;
    }

    public Task<User?> GetByIdAsync(Guid id) => userRepository.GetByIdAsync(id);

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

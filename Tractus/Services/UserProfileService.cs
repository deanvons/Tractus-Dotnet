using Tractus.Domain;
using Tractus.Persistence;

namespace Tractus.Services;

// Depends on both IUserProfileRepository and IUserRepository — the concrete reason is
// CreateForUserAsync(), the same shape as SessionService needing both ISessionRepository
// and IExerciseRepository for AddEntryToSessionAsync() since phase-07.
public class UserProfileService : IUserProfileService
{
    private readonly IUserProfileRepository userProfileRepository;
    private readonly IUserRepository userRepository;

    public UserProfileService(IUserProfileRepository userProfileRepository, IUserRepository userRepository)
    {
        this.userProfileRepository = userProfileRepository;
        this.userRepository = userRepository;
    }

    public Task<UserProfile?> GetByIdAsync(Guid id) => userProfileRepository.GetByIdWithUserAsync(id);

    public async Task<UserProfile> CreateForUserAsync(Guid userId, string displayName)
    {
        var user = await userRepository.GetByIdAsync(userId);
        if (user is null)
        {
            throw new InvalidOperationException($"No user found with id {userId}.");
        }

        var profile = new UserProfile(Guid.NewGuid(), user, displayName);
        await userProfileRepository.AddAsync(profile);

        return profile;
    }

    public async Task UpdateDisplayNameAsync(Guid profileId, string newDisplayName)
    {
        var profile = await userProfileRepository.GetByIdWithUserAsync(profileId);
        if (profile is null)
        {
            throw new InvalidOperationException($"No profile found with id {profileId}.");
        }

        // DisplayName already has a public setter — legitimately mutable since
        // phase-01, no named-method wrapper needed the way Exercise.Reclassify() is.
        profile.DisplayName = newDisplayName;
        userProfileRepository.Update(profile);
    }

    public async Task DeleteByUserIdAsync(Guid userId)
    {
        var profile = await userProfileRepository.GetByUserIdAsync(userId);
        if (profile is null)
        {
            throw new InvalidOperationException($"No profile found for user id {userId}.");
        }

        userProfileRepository.Delete(profile);
    }
}

using Tractus.Domain;

namespace Tractus.Services;

public interface IUserProfileService
{
    Task<UserProfile?> GetByIdAsync(Guid id);

    // The cross-entity operation for this model — loads the User, builds the
    // UserProfile, persists it. Same shape as SessionService.AddEntryToSessionAsync().
    Task<UserProfile> CreateForUserAsync(Guid userId, string displayName);

    Task UpdateDisplayNameAsync(Guid profileId, string newDisplayName);
}

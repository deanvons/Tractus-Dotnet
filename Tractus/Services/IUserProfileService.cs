using Tractus.Domain;

namespace Tractus.Services;

public interface IUserProfileService
{
    Task<UserProfile?> GetByIdAsync(Guid id);

    // The cross-entity operation for this model — loads the User, builds the
    // UserProfile, persists it. Same shape as SessionService.AddEntryToSessionAsync().
    Task<UserProfile> CreateForUserAsync(Guid userId, string displayName);

    Task UpdateDisplayNameAsync(Guid profileId, string newDisplayName);

    // SOLUTION (phase-11 Challenge 3): deletes the UserProfile row itself, resolved by
    // the owning user's id. UserProfile -> User is required (Cascade, not SetNull), so
    // unlike TrainingWeek/Session there is no "unlink but keep the row" option here.
    Task DeleteByUserIdAsync(Guid userId);
}

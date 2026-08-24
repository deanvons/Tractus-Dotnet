using Mapster;
using Tractus.Domain;
using Tractus.Dtos;

namespace Tractus.Mapping;

/* NOTE (phase-11): a real Mapster limitation, caught by actually calling the endpoint,
 * not assumed to work the way phase-08's ExerciseId/ExerciseName flattening did.
 * Mapster's flattening decomposes a destination property by matching a PREFIX against
 * a source navigation property, then looking for the REMAINDER as a property on that
 * navigation target. "UserId" decomposes as "User" + "Id" — User.Id is a real property,
 * so that flattens correctly, and profile.Adapt<UserProfileResponse>() alone gets
 * UserId right. "Username" decomposes as "User" + "name" — but User has no property
 * called "name"; its actual property is "Username", the whole word, not a "User" prefix
 * plus a "name" suffix. The decomposition silently fails and Username comes back null.
 * (Compare: phase-08's ExerciseName worked because "Exercise" + "Name" — Exercise.Name —
 * genuinely is a real property; the same trick just doesn't generalize here.) Fixed the
 * same way SiRisk is: adapt what Mapster can derive, then set explicitly what it can't. */
public static class UserProfileMappingExtensions
{
    public static UserProfileResponse ToResponse(this UserProfile profile)
    {
        var response = profile.Adapt<UserProfileResponse>();
        return response with { Username = profile.User.Username };
    }
}

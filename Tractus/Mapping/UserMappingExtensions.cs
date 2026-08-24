using Mapster;
using Tractus.Domain;
using Tractus.Dtos;

namespace Tractus.Mapping;

// Same split as ExerciseMappingExtensions since phase-08: ToResponse() is Mapster,
// because every field matches by name. ToEntity() stays hand-written — Mapster can't
// derive Guid.NewGuid() from field names alone.
public static class UserMappingExtensions
{
    public static UserResponse ToResponse(this User user) => user.Adapt<UserResponse>();

    // NOTE (phase-13): Sub is null — a user registered through this endpoint has no
    // Keycloak identity yet. UserService.FindOrProvisionAsync sets it the first time
    // they actually log in.
    public static User ToEntity(this UserRequest request) =>
        new(Guid.NewGuid(), request.Username, request.Email, null);

    // NOTE (phase-13): hand-written, not Mapster — only three fields need copying from
    // profile.User, and Profile has no source counterpart on User at all for Mapster to
    // even attempt flattening against. After the Username lesson in
    // UserProfileMappingExtensions, a four-field DTO this simple isn't worth re-running
    // that same "does the convention actually apply here" risk for.
    public static UserWithProfileResponse ToResponseWithProfile(this UserProfile profile) =>
        new(profile.User.Id, profile.User.Username, profile.User.Email, profile.ToResponse());
}

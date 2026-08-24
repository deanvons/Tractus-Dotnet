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

    public static User ToEntity(this UserRequest request) =>
        new(Guid.NewGuid(), request.Username, request.Email);
}

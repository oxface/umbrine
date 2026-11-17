using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class PersonRoleProfileEndpoints
{
    internal static void Map(RouteGroupBuilder people, RouteGroupBuilder writes)
    {
        people
            .MapGet(
                "/role-profile-options",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    IPersonRoleProfiles service,
                    CancellationToken cancellationToken
                ) =>
                    service.ProfilesAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListPersonnelRoleProfileOptions");
        people
            .MapGet(
                "/{personSlug}/role-profiles",
                (
                    string organizationSlug,
                    string personSlug,
                    IPersonRoleProfiles service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(personSlug, cancellationToken)
            )
            .WithName("GetPersonRoleProfiles");
        writes
            .MapPost(
                "/{personSlug}/role-profiles",
                (
                    string organizationSlug,
                    string personSlug,
                    AssignPersonRoleProfile request,
                    IPersonRoleProfiles service,
                    CancellationToken cancellationToken
                ) => service.AssignAsync(personSlug, request, cancellationToken)
            )
            .WithName("AssignPersonRoleProfile");
        writes
            .MapPost(
                "/{personSlug}/role-profiles/{assignmentId:guid}/end",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid assignmentId,
                    EndPersonRoleProfile request,
                    IPersonRoleProfiles service,
                    CancellationToken cancellationToken
                ) => service.EndAsync(personSlug, assignmentId, request, cancellationToken)
            )
            .WithName("EndPersonRoleProfile");
    }
}

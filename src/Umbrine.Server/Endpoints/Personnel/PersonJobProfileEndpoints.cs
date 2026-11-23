using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class PersonJobProfileEndpoints
{
    internal static void Map(RouteGroupBuilder people, RouteGroupBuilder writes)
    {
        people
            .MapGet(
                "/job-profile-options",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    IPersonJobProfiles service,
                    CancellationToken cancellationToken
                ) =>
                    service.ProfilesAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListPersonnelJobProfileOptions");
        people
            .MapGet(
                "/{personSlug}/job-profiles",
                (
                    string organizationSlug,
                    string personSlug,
                    IPersonJobProfiles service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(personSlug, cancellationToken)
            )
            .WithName("GetPersonJobProfiles");
        writes
            .MapPost(
                "/{personSlug}/job-profiles",
                (
                    string organizationSlug,
                    string personSlug,
                    AssignPersonJobProfile request,
                    IPersonJobProfiles service,
                    CancellationToken cancellationToken
                ) => service.AssignAsync(personSlug, request, cancellationToken)
            )
            .WithName("AssignPersonJobProfile");
        writes
            .MapPost(
                "/{personSlug}/job-profiles/{assignmentId:guid}/end",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid assignmentId,
                    EndPersonJobProfile request,
                    IPersonJobProfiles service,
                    CancellationToken cancellationToken
                ) => service.EndAsync(personSlug, assignmentId, request, cancellationToken)
            )
            .WithName("EndPersonJobProfile");
    }
}

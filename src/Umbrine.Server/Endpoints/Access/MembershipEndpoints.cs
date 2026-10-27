using Umbrine.Access.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Access;

internal static class MembershipEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        organization
            .MapGet(
                "/members",
                (string organizationSlug, IOrganizationAccess access, CancellationToken token) =>
                    access.ListMembersAsync(token)
            )
            .WithName("ListMemberships")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        organization
            .MapPost(
                "/members/{userId:guid}/suspend",
                async (
                    string organizationSlug,
                    Guid userId,
                    SuspendMembership request,
                    IOrganizationAccess access,
                    CancellationToken token
                ) =>
                {
                    await access.SuspendMembershipAsync(userId, request.ExpectedVersion, token);
                    return TypedResults.NoContent();
                }
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .WithName("SuspendMembership")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    private sealed record SuspendMembership(long ExpectedVersion);
}

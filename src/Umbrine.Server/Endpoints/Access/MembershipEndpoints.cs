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
            .MapPut(
                "/members/{userId:guid}/technical-administration",
                async (
                    string organizationSlug,
                    Guid userId,
                    ChangeMembershipAuthority request,
                    IOrganizationAccess access,
                    CancellationToken token
                ) =>
                {
                    await access.ChangeTechnicalAdministrationAsync(userId, request, token);
                    return TypedResults.NoContent();
                }
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("ChangeTechnicalAdministration")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        organization
            .MapPut(
                "/members/{userId:guid}/business-grant-authority",
                async (
                    string organizationSlug,
                    Guid userId,
                    ChangeMembershipAuthority request,
                    IOrganizationAccess access,
                    CancellationToken token
                ) =>
                {
                    await access.ChangeBusinessGrantAuthorityAsync(userId, request, token);
                    return TypedResults.NoContent();
                }
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("ChangeBusinessGrantAuthority")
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
            .ProducesProblem(422)
            .WithName("SuspendMembership")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        organization
            .MapPost(
                "/members/{userId:guid}/suspension",
                async (
                    string organizationSlug,
                    Guid userId,
                    ScheduleMembershipSuspension request,
                    IOrganizationAccess access,
                    CancellationToken token
                ) =>
                {
                    await access.ScheduleMembershipSuspensionAsync(userId, request, token);
                    return TypedResults.NoContent();
                }
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("ScheduleMembershipSuspension")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        organization
            .MapPost(
                "/members/{userId:guid}/suspension/cancel",
                async (
                    string organizationSlug,
                    Guid userId,
                    SuspendMembership request,
                    IOrganizationAccess access,
                    CancellationToken token
                ) =>
                {
                    await access.CancelMembershipSuspensionAsync(
                        userId,
                        request.ExpectedVersion,
                        token
                    );
                    return TypedResults.NoContent();
                }
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .WithName("CancelMembershipSuspension")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        organization
            .MapPost(
                "/members/{userId:guid}/readmission",
                async (
                    string organizationSlug,
                    Guid userId,
                    ReadmitMembership request,
                    IOrganizationAccess access,
                    CancellationToken token
                ) =>
                {
                    await access.ReadmitMembershipAsync(userId, request, token);
                    return TypedResults.NoContent();
                }
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("ReadmitMembership")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    private sealed record SuspendMembership(long ExpectedVersion);
}

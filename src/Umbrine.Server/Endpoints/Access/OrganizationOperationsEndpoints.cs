using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Handbook.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Access;

internal static class OrganizationOperationsEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var policy = organization.MapGroup("/expert-publishing").ProducesProblem(403);
        policy
            .MapGet(
                "",
                (
                    string organizationSlug,
                    IExpertPublishingAccess access,
                    CancellationToken cancellationToken
                ) => access.GetAsync(cancellationToken)
            )
            .WithName("GetOrganizationExpertPublishing")
            .Produces(307);
        policy
            .MapPut(
                "",
                (
                    string organizationSlug,
                    ChangeExpertPublishingSetting request,
                    IExpertPublishingAccess access,
                    CancellationToken cancellationToken
                ) => access.ChangeAsync(request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithName("ChangeOrganizationExpertPublishing")
            .Produces(307)
            .ProducesProblem(409);

        var support = organization.MapGroup("/support").ProducesProblem(403);
        support
            .MapGet(
                "",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    ISupportAuthorization access,
                    CancellationToken cancellationToken
                ) =>
                    access.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListCustomerSupportSessions")
            .Produces(307);
        support
            .MapGet(
                "/members",
                (
                    string organizationSlug,
                    ISupportAuthorization access,
                    CancellationToken cancellationToken
                ) => access.MembersAsync(cancellationToken)
            )
            .WithName("ListSupportEffectiveMembers")
            .Produces(307);
        support
            .MapGet(
                "/history",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    ISupportAuthorization access,
                    CancellationToken cancellationToken
                ) =>
                    access.HistoryAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListCustomerSupportReads")
            .Produces(307);
        var writes = support
            .MapGroup("/{sessionId:guid}")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(422);
        writes
            .MapPost(
                "/approve",
                async (
                    string organizationSlug,
                    Guid sessionId,
                    ApproveSupportSession request,
                    IHandbookReader handbook,
                    ISupportAuthorization access,
                    CancellationToken cancellationToken
                ) =>
                {
                    var page = await handbook.GetAsync(request.PageSlug, cancellationToken);
                    return await access.ApproveAsync(
                        sessionId,
                        request,
                        page.Version,
                        cancellationToken
                    );
                }
            )
            .WithName("ApproveCustomerSupportSession")
            .Produces(307);
        writes
            .MapPost(
                "/revoke",
                (
                    string organizationSlug,
                    Guid sessionId,
                    RevokeSupportSession request,
                    ISupportAuthorization access,
                    CancellationToken cancellationToken
                ) => access.RevokeAsync(sessionId, request, cancellationToken)
            )
            .WithName("RevokeCustomerSupportSession")
            .Produces(307);
    }
}

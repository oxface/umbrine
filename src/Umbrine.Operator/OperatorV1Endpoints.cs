using System.Security.Claims;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Inference.Allowance;

namespace Umbrine.Workforce;

internal static class OperatorV1Endpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        organization
            .MapGet(
                "/expert-publishing",
                (
                    string slug,
                    HttpContext context,
                    IExpertPublishingAdministration administration,
                    CancellationToken cancellationToken
                ) => administration.GetAsync(OrganizationId(context), cancellationToken)
            )
            .WithName("GetOperatorExpertPublishing");
        organization
            .MapPut(
                "/expert-publishing",
                (
                    string slug,
                    ChangeExpertPublishingPolicy request,
                    HttpContext context,
                    IExpertPublishingAdministration administration,
                    CancellationToken cancellationToken
                ) =>
                    administration.ChangeAsync(
                        OrganizationId(context),
                        request,
                        Staff(context),
                        cancellationToken
                    )
            )
            .RequireAuthorization(StaffAuthentication.ManageCapabilities)
            .AddEndpointFilter<ValidateStaffAntiforgery>()
            .WithName("ChangeOperatorExpertPublishing")
            .ProducesProblem(409)
            .ProducesProblem(422);
        organization
            .MapGet(
                "/expert-publishing/history",
                (
                    string slug,
                    int? pageIndex,
                    int? pageSize,
                    HttpContext context,
                    IExpertPublishingAdministration administration,
                    CancellationToken cancellationToken
                ) =>
                    administration.HistoryAsync(
                        OrganizationId(context),
                        Page(pageIndex, pageSize),
                        cancellationToken
                    )
            )
            .WithName("ListOperatorExpertPublishingHistory");
        organization
            .MapGet(
                "/inference-runs",
                (
                    string slug,
                    int? pageIndex,
                    int? pageSize,
                    HttpContext context,
                    IInferenceRunDirectory directory,
                    CancellationToken cancellationToken
                ) =>
                    directory.ListAsync(
                        OrganizationId(context),
                        Page(pageIndex, pageSize),
                        cancellationToken
                    )
            )
            .WithName("ListOperatorInferenceRuns");

        var support = organization
            .MapGroup("/support")
            .RequireAuthorization(StaffAuthentication.ManageSupport)
            .ProducesProblem(403);
        support
            .MapGet(
                "",
                (
                    string slug,
                    int? pageIndex,
                    int? pageSize,
                    HttpContext context,
                    ISupportOperations access,
                    CancellationToken cancellationToken
                ) =>
                    access.ListAsync(
                        OrganizationId(context),
                        Staff(context),
                        Page(pageIndex, pageSize),
                        cancellationToken
                    )
            )
            .WithName("ListOperatorSupportSessions");
        support
            .MapPost(
                "",
                (
                    string slug,
                    RequestSupportSession request,
                    HttpContext context,
                    ISupportOperations access,
                    CancellationToken cancellationToken
                ) =>
                    access.RequestAsync(
                        OrganizationId(context),
                        Staff(context),
                        request,
                        cancellationToken
                    )
            )
            .AddEndpointFilter<ValidateStaffAntiforgery>()
            .WithName("RequestOperatorSupportSession")
            .ProducesProblem(422);
        support
            .MapGet(
                "/{sessionId:guid}/page",
                (
                    string slug,
                    Guid sessionId,
                    HttpContext context,
                    ISupportOperations access,
                    CancellationToken cancellationToken
                ) =>
                {
                    context.Response.Headers.CacheControl = "no-store";
                    return access.ReadAsync(
                        OrganizationId(context),
                        sessionId,
                        Staff(context),
                        cancellationToken
                    );
                }
            )
            .WithName("ReadOperatorSupportPage")
            .ProducesProblem(404);
    }

    private static PageRequest Page(int? pageIndex, int? pageSize) =>
        new(pageIndex ?? 0, pageSize ?? 25);

    private static Guid OrganizationId(HttpContext context) =>
        ((OperationsOrganization)context.Items[typeof(OperationsOrganization)]!).Id;

    private static WorkforceOperator Staff(HttpContext context) =>
        new(
            context.User.FindFirstValue("iss")!,
            context.User.FindFirstValue("sub")!,
            context.User.FindFirstValue("name") ?? context.User.FindFirstValue("sub")!
        );
}

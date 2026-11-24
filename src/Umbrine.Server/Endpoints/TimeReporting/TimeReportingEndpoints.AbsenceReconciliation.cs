using Umbrine.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.Server.Endpoints.TimeReporting;

internal static partial class TimeReportingEndpoints
{
    private static void MapAbsenceReconciliation(RouteGroupBuilder time, RouteGroupBuilder writes)
    {
        time.MapGet(
                "/absence-adjustments",
                (
                    string organizationSlug,
                    AbsenceReconciliationStatus? status,
                    [AsParameters] PageRequest page,
                    IAbsenceReconciliation service,
                    CancellationToken cancellationToken
                ) => service.ListAsync(status, page, cancellationToken)
            )
            .WithName("ListAbsenceReportingAdjustments")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPost(
                "/absence-adjustments/{proposalId:guid}/approve",
                (
                    string organizationSlug,
                    Guid proposalId,
                    ApproveAbsenceReconciliation request,
                    IAbsenceReconciliation service,
                    CancellationToken cancellationToken
                ) => service.ApproveAsync(proposalId, request, cancellationToken)
            )
            .WithName("ApproveAbsenceReportingAdjustment")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}

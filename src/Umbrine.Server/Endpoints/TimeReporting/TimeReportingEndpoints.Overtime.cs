using Umbrine.TimeReporting.Contracts;

namespace Umbrine.Server.Endpoints.TimeReporting;

internal static partial class TimeReportingEndpoints
{
    private static void MapOvertime(RouteGroupBuilder reads, RouteGroupBuilder writes)
    {
        reads
            .MapGet(
                "/weeks/{date}",
                (
                    string organizationSlug,
                    DateOnly date,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.GetMyOvertimeWeekAsync(date, cancellationToken)
            )
            .WithName("GetMyOvertimeWeek")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        reads
            .MapGet(
                "/approvals/{month}",
                (
                    string organizationSlug,
                    DateOnly month,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.ListOvertimeApprovalsAsync(month, cancellationToken)
            )
            .WithName("ListOvertimeApprovals")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPut(
                "/requests/{requestId:guid}",
                (
                    string organizationSlug,
                    Guid requestId,
                    RequestActualOvertime request,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.RequestActualOvertimeAsync(requestId, request, cancellationToken)
            )
            .WithName("RequestActualOvertime")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPut(
                "/advance-requests/{requestId:guid}",
                (
                    string organizationSlug,
                    Guid requestId,
                    RequestAdvanceOvertime request,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.RequestAdvanceOvertimeAsync(requestId, request, cancellationToken)
            )
            .WithName("RequestAdvanceOvertime")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPost(
                "/requests/{requestId:guid}/decision",
                (
                    string organizationSlug,
                    Guid requestId,
                    DecideOvertime request,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.DecideOvertimeAsync(requestId, request, cancellationToken)
            )
            .WithName("DecideOvertimeRequest")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}

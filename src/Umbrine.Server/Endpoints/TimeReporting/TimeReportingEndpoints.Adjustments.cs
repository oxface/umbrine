using Umbrine.TimeReporting.Contracts;

namespace Umbrine.Server.Endpoints.TimeReporting;

internal static partial class TimeReportingEndpoints
{
    private static void MapAdjustments(RouteGroupBuilder months)
    {
        months
            .MapPost(
                "/adjustments",
                async (
                    string organizationSlug,
                    DateOnly month,
                    CreateHoursAdjustment request,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) =>
                    TypedResults.Created(
                        (string?)null,
                        await service.CreateAdjustmentAsync(month, request, cancellationToken)
                    )
            )
            .WithName("CreateTimeReportingAdjustment")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        months
            .MapPut(
                "/adjustments/{entryId:guid}",
                (
                    string organizationSlug,
                    DateOnly month,
                    Guid entryId,
                    ReviseHoursAdjustment request,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.ReviseAdjustmentAsync(month, entryId, request, cancellationToken)
            )
            .WithName("ReviseTimeReportingAdjustment")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        months
            .MapPost(
                "/reallocations",
                async (
                    string organizationSlug,
                    DateOnly month,
                    CreateWorkReallocation request,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) =>
                    TypedResults.Created(
                        (string?)null,
                        await service.CreateReallocationAsync(month, request, cancellationToken)
                    )
            )
            .WithName("CreateTimeReportingReallocation")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        months
            .MapPut(
                "/reallocations/{reallocationId:guid}",
                (
                    string organizationSlug,
                    DateOnly month,
                    Guid reallocationId,
                    ReviseWorkReallocation request,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) =>
                    service.ReviseReallocationAsync(
                        month,
                        reallocationId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("ReviseTimeReportingReallocation")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}

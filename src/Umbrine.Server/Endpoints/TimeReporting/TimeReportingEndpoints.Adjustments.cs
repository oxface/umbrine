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
    }
}

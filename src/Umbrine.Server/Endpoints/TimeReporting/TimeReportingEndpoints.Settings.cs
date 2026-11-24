using Umbrine.TimeReporting.Contracts;

namespace Umbrine.Server.Endpoints.TimeReporting;

internal static partial class TimeReportingEndpoints
{
    private static void MapSettings(RouteGroupBuilder reads, RouteGroupBuilder writes)
    {
        reads
            .MapGet(
                "/settings",
                (
                    string organizationSlug,
                    ITimeReportingSettings settings,
                    CancellationToken cancellationToken
                ) => settings.GetAsync(cancellationToken)
            )
            .WithName("GetTimeReportingSettings")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        writes
            .MapPut(
                "/settings",
                (
                    string organizationSlug,
                    SaveTimeReportingSettings request,
                    ITimeReportingSettings settings,
                    CancellationToken cancellationToken
                ) => settings.SaveAsync(request, cancellationToken)
            )
            .WithName("SaveTimeReportingSettings")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        writes
            .MapPost(
                "/settings/deadline-preview",
                (
                    string organizationSlug,
                    PreviewReportingDeadline request,
                    ITimeReportingSettings settings,
                    CancellationToken cancellationToken
                ) => settings.PreviewDeadlineAsync(request, cancellationToken)
            )
            .WithName("PreviewTimeReportingDeadline")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}

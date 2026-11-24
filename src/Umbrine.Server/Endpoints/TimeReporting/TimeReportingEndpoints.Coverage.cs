using Umbrine.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.Server.Endpoints.TimeReporting;

internal static partial class TimeReportingEndpoints
{
    private static void MapCoverage(RouteGroupBuilder time)
    {
        var coverage = time.MapGroup("/coverage").ProducesProblem(StatusCodes.Status400BadRequest);
        coverage
            .MapGet(
                "/my",
                (
                    string organizationSlug,
                    ReportingCoveragePeriod period,
                    DateOnly? date,
                    ITimeReportingCoverage service,
                    CancellationToken cancellationToken
                ) => service.GetOwnAsync(period, date, cancellationToken)
            )
            .WithName("GetMyReportingCoverage")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        coverage
            .MapGet(
                "/people",
                (
                    string organizationSlug,
                    ReportingCoveragePeriod period,
                    DateOnly? date,
                    [AsParameters] PageRequest page,
                    ITimeReportingCoverage service,
                    CancellationToken cancellationToken
                ) => service.ListPeopleAsync(period, date, page, cancellationToken)
            )
            .WithName("ListPeopleReportingCoverage")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}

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
                "/review-oversight",
                (
                    string organizationSlug,
                    ProjectReviewIssue? issue,
                    [AsParameters] PageRequest page,
                    ITimeReportingCoverage service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListProjectReviewExceptionsAsync(
                        issue ?? ProjectReviewIssue.All,
                        page,
                        cancellationToken
                    )
            )
            .WithName("ListProjectReviewExceptions")
            .Produces(StatusCodes.Status307TemporaryRedirect);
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

        coverage
            .MapGet(
                "/projects",
                (
                    string organizationSlug,
                    Guid? projectId,
                    ReportingCoveragePeriod period,
                    DateOnly? date,
                    [AsParameters] PageRequest page,
                    ITimeReportingCoverage service,
                    CancellationToken cancellationToken
                ) => service.GetProjectAsync(projectId, period, date, page, cancellationToken)
            )
            .WithName("GetProjectReportingCoverage")
            .Produces(StatusCodes.Status307TemporaryRedirect)
            .ProducesProblem(StatusCodes.Status404NotFound);

        coverage
            .MapGet(
                "/project-reviews/mine",
                (
                    string organizationSlug,
                    ReportingCoveragePeriod period,
                    DateOnly? date,
                    ProjectReviewOverviewFilter? status,
                    [AsParameters] PageRequest page,
                    ITimeReportingCoverage service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListMyProjectReviewsAsync(
                        period,
                        date,
                        status ?? ProjectReviewOverviewFilter.All,
                        page,
                        cancellationToken
                    )
            )
            .WithName("ListMyProjectReviewOverview")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        coverage
            .MapGet(
                "/project-reviews/organization",
                (
                    string organizationSlug,
                    ReportingCoveragePeriod period,
                    DateOnly? date,
                    ProjectReviewOverviewFilter? status,
                    Guid? reviewerPersonId,
                    [AsParameters] PageRequest page,
                    ITimeReportingCoverage service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListOrganizationProjectReviewsAsync(
                        period,
                        date,
                        status ?? ProjectReviewOverviewFilter.All,
                        reviewerPersonId,
                        page,
                        cancellationToken
                    )
            )
            .WithName("ListOrganizationProjectReviewOverview")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}

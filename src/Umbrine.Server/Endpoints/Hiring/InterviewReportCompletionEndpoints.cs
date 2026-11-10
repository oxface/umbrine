using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Interviews.Reports;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class InterviewReportCompletionEndpoints
{
    internal static void Map(RouteGroupBuilder sessions, RouteGroupBuilder writes)
    {
        writes
            .MapPost(
                "/{interviewSlug}/report/complete",
                (
                    string interviewSlug,
                    CompleteInterviewReport request,
                    IInterviewReportCompletions service,
                    CancellationToken cancellationToken
                ) => service.CompleteAsync(interviewSlug, request, cancellationToken)
            )
            .WithName("CompleteInterviewReport");
        writes
            .MapPost(
                "/{interviewSlug}/report/revise",
                (
                    string interviewSlug,
                    StartInterviewReportRevision request,
                    IInterviewReportCompletions service,
                    CancellationToken cancellationToken
                ) => service.StartRevisionAsync(interviewSlug, request, cancellationToken)
            )
            .WithName("StartInterviewReportRevision");
        sessions
            .MapGet(
                "/{interviewSlug}/report/published",
                (
                    string interviewSlug,
                    [AsParameters] PageRequest page,
                    IInterviewPublishedReports service,
                    CancellationToken cancellationToken
                ) => service.ListAsync(interviewSlug, page, cancellationToken)
            )
            .WithName("ListInterviewPublishedReports");
        sessions
            .MapGet(
                "/{interviewSlug}/report/published/{completionId:guid}",
                (
                    string interviewSlug,
                    Guid completionId,
                    IInterviewPublishedReports service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(interviewSlug, completionId, cancellationToken)
            )
            .WithName("GetInterviewPublishedReport");
        sessions
            .MapGet(
                "/{interviewSlug}/report/completions",
                (
                    string interviewSlug,
                    [AsParameters] PageRequest page,
                    IInterviewReportCompletions service,
                    CancellationToken cancellationToken
                ) => service.ListAsync(interviewSlug, page, cancellationToken)
            )
            .WithName("ListInterviewReportCompletions");
        sessions
            .MapGet(
                "/{interviewSlug}/report/completions/{completionId:guid}",
                (
                    string interviewSlug,
                    Guid completionId,
                    IInterviewReportCompletions service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(interviewSlug, completionId, cancellationToken)
            )
            .WithName("GetInterviewReportCompletion");
    }
}

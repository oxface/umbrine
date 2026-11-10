using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class InterviewSessionEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var sessions = organization
            .MapGroup("/hiring/interviews")
            .WithTags("Hiring")
            .ProducesProblem(404);
        var writes = sessions
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(409)
            .ProducesProblem(422);
        organization
            .MapPost(
                "/hiring/considerations/{considerationSlug}/interviews",
                (
                    string organizationSlug,
                    string considerationSlug,
                    StartInterviewSession request,
                    IInterviewSessions service,
                    CancellationToken cancellationToken
                ) => service.StartAsync(considerationSlug, request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithTags("Hiring")
            .WithName("StartInterviewSession");
        sessions
            .MapGet(
                "",
                (
                    string organizationSlug,
                    [AsParameters] PageRequest page,
                    IInterviewSessions service,
                    CancellationToken cancellationToken,
                    string? search = null,
                    string? considerationSlug = null
                ) => service.ListAsync(page, search, considerationSlug, cancellationToken)
            )
            .WithName("ListInterviewSessions");
        sessions
            .MapGet(
                "/{interviewSlug}",
                (
                    string organizationSlug,
                    string interviewSlug,
                    IInterviewSessions service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(interviewSlug, cancellationToken)
            )
            .WithName("GetInterviewSession");
        writes
            .MapPut(
                "/{interviewSlug}/sharing",
                (
                    string organizationSlug,
                    string interviewSlug,
                    ShareInterviewSession request,
                    IInterviewSessions service,
                    CancellationToken cancellationToken
                ) => service.ShareAsync(interviewSlug, request, cancellationToken)
            )
            .WithName("ShareInterviewSession");
        InterviewConductEndpoints.Map(writes);
        InterviewReportEndpoints.Map(sessions, writes);
        sessions
            .MapGet(
                "/{interviewSlug}/notes",
                (
                    string organizationSlug,
                    string interviewSlug,
                    IInterviewSessions service,
                    CancellationToken cancellationToken
                ) => service.GetNotesAsync(interviewSlug, cancellationToken)
            )
            .WithName("GetInterviewNotes");
        writes
            .MapPut(
                "/{interviewSlug}/notes",
                (
                    string organizationSlug,
                    string interviewSlug,
                    SaveInterviewNotes request,
                    IInterviewSessions service,
                    CancellationToken cancellationToken
                ) => service.SaveNotesAsync(interviewSlug, request, cancellationToken)
            )
            .WithName("SaveInterviewNotes");
        sessions
            .MapGet(
                "/{interviewSlug}/history",
                (
                    string organizationSlug,
                    string interviewSlug,
                    [AsParameters] PageRequest page,
                    IInterviewSessions service,
                    CancellationToken cancellationToken
                ) => service.GetHistoryAsync(interviewSlug, page, cancellationToken)
            )
            .WithName("GetInterviewSessionHistory");
        sessions
            .MapGet(
                "/{interviewSlug}/notes/history",
                (
                    string organizationSlug,
                    string interviewSlug,
                    [AsParameters] PageRequest page,
                    IInterviewSessions service,
                    CancellationToken cancellationToken
                ) => service.GetNotesHistoryAsync(interviewSlug, page, cancellationToken)
            )
            .WithName("GetInterviewNotesHistory");
    }
}

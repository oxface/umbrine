using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class InterviewReportEndpoints
{
    internal static void Map(RouteGroupBuilder sessions, RouteGroupBuilder writes)
    {
        InterviewReportCompletionEndpoints.Map(sessions, writes);
        sessions
            .MapGet(
                "/{interviewSlug}/report",
                (
                    string organizationSlug,
                    string interviewSlug,
                    IInterviewReports service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(interviewSlug, cancellationToken)
            )
            .WithName("GetInterviewReport");
        writes
            .MapPut(
                "/{interviewSlug}/report",
                (
                    string organizationSlug,
                    string interviewSlug,
                    SaveInterviewReport request,
                    IInterviewReports service,
                    CancellationToken cancellationToken
                ) => service.SaveAsync(interviewSlug, request, cancellationToken)
            )
            .WithName("SaveInterviewReport");
        sessions
            .MapGet(
                "/{interviewSlug}/report/history",
                (
                    string organizationSlug,
                    string interviewSlug,
                    [AsParameters] PageRequest page,
                    IInterviewReports service,
                    CancellationToken cancellationToken
                ) => service.GetHistoryAsync(interviewSlug, page, cancellationToken)
            )
            .WithName("GetInterviewReportHistory");
        sessions
            .MapGet(
                "/report-assistance",
                (
                    string organizationSlug,
                    IInterviewReportConversations service,
                    CancellationToken cancellationToken
                ) => service.GetAssistanceStatusAsync(cancellationToken)
            )
            .WithName("GetInterviewReportAssistanceStatus");
        sessions
            .MapGet(
                "/{interviewSlug}/report/conversation",
                (
                    string organizationSlug,
                    string interviewSlug,
                    IInterviewReportConversations service,
                    CancellationToken cancellationToken
                ) => service.GetLatestConversationAsync(interviewSlug, cancellationToken)
            )
            .WithName("GetInterviewReportConversation");
        writes
            .MapPost(
                "/{interviewSlug}/report/conversations",
                (
                    string organizationSlug,
                    string interviewSlug,
                    GenerateInterviewReportProposal request,
                    IInterviewReportConversations service,
                    CancellationToken cancellationToken
                ) => service.GenerateProposalAsync(interviewSlug, request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("GenerateInterviewReportProposal");
        writes
            .MapPost(
                "/{interviewSlug}/report/conversations/{conversationId:guid}/refine",
                (
                    string organizationSlug,
                    string interviewSlug,
                    Guid conversationId,
                    RefineInterviewReportProposal request,
                    IInterviewReportConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.RefineProposalAsync(
                        interviewSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("RefineInterviewReportProposal");
        writes
            .MapPost(
                "/{interviewSlug}/report/conversations/{conversationId:guid}/apply",
                (
                    string organizationSlug,
                    string interviewSlug,
                    Guid conversationId,
                    ApplyInterviewReportProposal request,
                    IInterviewReportConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.ApplyProposalAsync(
                        interviewSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("ApplyInterviewReportProposal");
        writes
            .MapPost(
                "/{interviewSlug}/report/conversations/{conversationId:guid}/discard",
                (
                    string organizationSlug,
                    string interviewSlug,
                    Guid conversationId,
                    CloseInterviewReportConversation request,
                    IInterviewReportConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.DiscardProposalAsync(
                        interviewSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("DiscardInterviewReportProposal");
    }
}

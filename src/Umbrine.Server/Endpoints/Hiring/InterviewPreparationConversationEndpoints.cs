using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class InterviewPreparationConversationEndpoints
{
    internal static void Map(RouteGroupBuilder considerations, RouteGroupBuilder writes)
    {
        considerations
            .MapGet(
                "/interview-preparation-assistance",
                (
                    string organizationSlug,
                    IInterviewPreparationConversations service,
                    CancellationToken cancellationToken
                ) => service.GetAssistanceStatusAsync(cancellationToken)
            )
            .WithName("GetInterviewPreparationAssistanceStatus");
        considerations
            .MapGet(
                "/{considerationSlug}/interview-preparation/conversation",
                (
                    string organizationSlug,
                    string considerationSlug,
                    IInterviewPreparationConversations service,
                    CancellationToken cancellationToken,
                    int activityKey = 0
                ) =>
                    service.GetLatestConversationAsync(
                        considerationSlug,
                        cancellationToken,
                        activityKey
                    )
            )
            .WithName("GetInterviewPreparationConversation");
        writes
            .MapPost(
                "/{considerationSlug}/interview-preparation/conversations",
                (
                    string organizationSlug,
                    string considerationSlug,
                    GenerateInterviewPreparationProposal request,
                    IInterviewPreparationConversations service,
                    CancellationToken cancellationToken,
                    int activityKey = 0
                ) =>
                    service.GenerateProposalAsync(
                        considerationSlug,
                        request,
                        cancellationToken,
                        activityKey
                    )
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("GenerateInterviewPreparationProposal");
        writes
            .MapPost(
                "/{considerationSlug}/interview-preparation/conversations/{conversationId:guid}/refine",
                (
                    string organizationSlug,
                    string considerationSlug,
                    Guid conversationId,
                    RefineInterviewPreparationProposal request,
                    IInterviewPreparationConversations service,
                    CancellationToken cancellationToken,
                    int activityKey = 0
                ) =>
                    service.RefineProposalAsync(
                        considerationSlug,
                        conversationId,
                        request,
                        cancellationToken,
                        activityKey
                    )
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("RefineInterviewPreparationProposal");
        writes
            .MapPost(
                "/{considerationSlug}/interview-preparation/conversations/{conversationId:guid}/apply",
                (
                    string organizationSlug,
                    string considerationSlug,
                    Guid conversationId,
                    ApplyInterviewPreparationProposal request,
                    IInterviewPreparationConversations service,
                    CancellationToken cancellationToken,
                    int activityKey = 0
                ) =>
                    service.ApplyProposalAsync(
                        considerationSlug,
                        conversationId,
                        request,
                        cancellationToken,
                        activityKey
                    )
            )
            .WithName("ApplyInterviewPreparationProposal");
        writes
            .MapPost(
                "/{considerationSlug}/interview-preparation/conversations/{conversationId:guid}/discard",
                (
                    string organizationSlug,
                    string considerationSlug,
                    Guid conversationId,
                    CloseInterviewPreparationConversation request,
                    IInterviewPreparationConversations service,
                    CancellationToken cancellationToken,
                    int activityKey = 0
                ) =>
                    service.DiscardProposalAsync(
                        considerationSlug,
                        conversationId,
                        request,
                        cancellationToken,
                        activityKey
                    )
            )
            .WithName("DiscardInterviewPreparationProposal");
    }
}

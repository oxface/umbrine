using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class InterviewContentConversationEndpoints
{
    internal static void Map(RouteGroupBuilder criteria, RouteGroupBuilder writes)
    {
        criteria
            .MapGet(
                "/assistance",
                (
                    string organizationSlug,
                    IInterviewContentConversations service,
                    CancellationToken cancellationToken
                ) => service.GetAssistanceStatusAsync(cancellationToken)
            )
            .WithName("GetInterviewContentAssistanceStatus");
        criteria
            .MapGet(
                "/{itemSlug}/conversation",
                (
                    string organizationSlug,
                    string itemSlug,
                    IInterviewContentConversations service,
                    CancellationToken cancellationToken
                ) => service.GetLatestConversationAsync(itemSlug, cancellationToken)
            )
            .WithName("GetInterviewContentConversation");
        writes
            .MapPost(
                "/{itemSlug}/conversations",
                (
                    string organizationSlug,
                    string itemSlug,
                    GenerateInterviewContentProposal request,
                    IInterviewContentConversations service,
                    CancellationToken cancellationToken
                ) => service.GenerateProposalAsync(itemSlug, request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("GenerateInterviewContentProposal");
        writes
            .MapPost(
                "/{itemSlug}/conversations/{conversationId:guid}/refine",
                (
                    string organizationSlug,
                    string itemSlug,
                    Guid conversationId,
                    RefineInterviewContentProposal request,
                    IInterviewContentConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.RefineProposalAsync(
                        itemSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("RefineInterviewContentProposal");
        writes
            .MapPost(
                "/{itemSlug}/conversations/{conversationId:guid}/apply",
                (
                    string organizationSlug,
                    string itemSlug,
                    Guid conversationId,
                    ApplyInterviewContentProposal request,
                    IInterviewContentConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.ApplyProposalAsync(itemSlug, conversationId, request, cancellationToken)
            )
            .WithName("ApplyInterviewContentProposal");
        writes
            .MapPost(
                "/{itemSlug}/conversations/{conversationId:guid}/discard",
                (
                    string organizationSlug,
                    string itemSlug,
                    Guid conversationId,
                    CloseInterviewContentConversation request,
                    IInterviewContentConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.DiscardProposalAsync(
                        itemSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("DiscardInterviewContentProposal");
    }
}

using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class CandidateBriefConversationEndpoints
{
    internal static void Map(RouteGroupBuilder considerations, RouteGroupBuilder writes)
    {
        considerations
            .MapGet(
                "/brief-assistance",
                (
                    string organizationSlug,
                    ICandidateBriefConversations service,
                    CancellationToken cancellationToken
                ) => service.GetAssistanceStatusAsync(cancellationToken)
            )
            .WithName("GetCandidateBriefAssistanceStatus");
        considerations
            .MapGet(
                "/{considerationSlug}/brief/conversation",
                (
                    string organizationSlug,
                    string considerationSlug,
                    ICandidateBriefConversations service,
                    CancellationToken cancellationToken
                ) => service.GetLatestConversationAsync(considerationSlug, cancellationToken)
            )
            .WithName("GetCandidateBriefConversation");
        writes
            .MapPost(
                "/{considerationSlug}/brief/conversations",
                (
                    string organizationSlug,
                    string considerationSlug,
                    GenerateCandidateBriefProposal request,
                    ICandidateBriefConversations service,
                    CancellationToken cancellationToken
                ) => service.GenerateProposalAsync(considerationSlug, request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("GenerateCandidateBriefProposal");
        writes
            .MapPost(
                "/{considerationSlug}/brief/conversations/{conversationId:guid}/refine",
                (
                    string organizationSlug,
                    string considerationSlug,
                    Guid conversationId,
                    RefineCandidateBriefProposal request,
                    ICandidateBriefConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.RefineProposalAsync(
                        considerationSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("RefineCandidateBriefProposal");
        writes
            .MapPost(
                "/{considerationSlug}/brief/conversations/{conversationId:guid}/apply",
                (
                    string organizationSlug,
                    string considerationSlug,
                    Guid conversationId,
                    ApplyCandidateBriefProposal request,
                    ICandidateBriefConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.ApplyProposalAsync(
                        considerationSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("ApplyCandidateBriefProposal");
        writes
            .MapPost(
                "/{considerationSlug}/brief/conversations/{conversationId:guid}/discard",
                (
                    string organizationSlug,
                    string considerationSlug,
                    Guid conversationId,
                    CloseCandidateBriefConversation request,
                    ICandidateBriefConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.DiscardProposalAsync(
                        considerationSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("DiscardCandidateBriefProposal");
    }
}

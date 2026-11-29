using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class CriterionConversationEndpoints
{
    internal static void Map(RouteGroupBuilder criteria, RouteGroupBuilder writes)
    {
        criteria
            .MapGet(
                "/assistance",
                (
                    string organizationSlug,
                    ICriterionConversations service,
                    CancellationToken cancellationToken
                ) => service.GetAssistanceStatusAsync(cancellationToken)
            )
            .WithName("GetCriterionAssistanceStatus");
        criteria
            .MapGet(
                "/{criterionSlug}/conversation",
                (
                    string organizationSlug,
                    string criterionSlug,
                    ICriterionConversations service,
                    CancellationToken cancellationToken
                ) => service.GetLatestConversationAsync(criterionSlug, cancellationToken)
            )
            .WithName("GetCriterionConversation");
        writes
            .MapPost(
                "/{criterionSlug}/conversations",
                (
                    string organizationSlug,
                    string criterionSlug,
                    GenerateCriterionProposal request,
                    ICriterionConversations service,
                    CancellationToken cancellationToken
                ) => service.GenerateProposalAsync(criterionSlug, request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("GenerateCriterionProposal");
        writes
            .MapPost(
                "/{criterionSlug}/conversations/{conversationId:guid}/refine",
                (
                    string organizationSlug,
                    string criterionSlug,
                    Guid conversationId,
                    RefineCriterionProposal request,
                    ICriterionConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.RefineProposalAsync(
                        criterionSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("RefineCriterionProposal");
        writes
            .MapPost(
                "/{criterionSlug}/conversations/{conversationId:guid}/apply",
                (
                    string organizationSlug,
                    string criterionSlug,
                    Guid conversationId,
                    ApplyCriterionProposal request,
                    ICriterionConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.ApplyProposalAsync(
                        criterionSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("ApplyCriterionProposal");
        writes
            .MapPost(
                "/{criterionSlug}/conversations/{conversationId:guid}/discard",
                (
                    string organizationSlug,
                    string criterionSlug,
                    Guid conversationId,
                    CloseCriterionConversation request,
                    ICriterionConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.DiscardProposalAsync(
                        criterionSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("DiscardCriterionProposal");
    }
}

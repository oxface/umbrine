using Umbrine.Hiring.Contracts.Criteria;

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
                    CancellationToken token
                ) => service.StatusAsync(token)
            )
            .WithName("GetCriterionAssistanceStatus");
        criteria
            .MapGet(
                "/{criterionSlug}/conversation",
                (
                    string organizationSlug,
                    string criterionSlug,
                    ICriterionConversations service,
                    CancellationToken token
                ) => service.GetAsync(criterionSlug, token)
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
                    CancellationToken token
                ) => service.GenerateAsync(criterionSlug, request, token)
            )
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
                    CancellationToken token
                ) => service.RefineAsync(criterionSlug, conversationId, request, token)
            )
            .WithName("RefineCriterionProposal");
        writes
            .MapPost(
                "/{criterionSlug}/conversations/{conversationId:guid}/apply",
                (
                    string organizationSlug,
                    string criterionSlug,
                    Guid conversationId,
                    AdoptCriterionProposal request,
                    ICriterionConversations service,
                    CancellationToken token
                ) => service.AdoptAsync(criterionSlug, conversationId, request, token)
            )
            .WithName("AdoptCriterionProposal");
        writes
            .MapPost(
                "/{criterionSlug}/conversations/{conversationId:guid}/discard",
                (
                    string organizationSlug,
                    string criterionSlug,
                    Guid conversationId,
                    CloseCriterionConversation request,
                    ICriterionConversations service,
                    CancellationToken token
                ) => service.DiscardAsync(criterionSlug, conversationId, request, token)
            )
            .WithName("DiscardCriterionProposal");
    }
}

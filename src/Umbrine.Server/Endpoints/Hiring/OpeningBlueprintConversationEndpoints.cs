using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class OpeningBlueprintConversationEndpoints
{
    internal static void Map(RouteGroupBuilder openings, RouteGroupBuilder writes)
    {
        openings
            .MapGet(
                "/blueprint-assistance",
                (
                    string organizationSlug,
                    IOpeningBlueprintConversations service,
                    CancellationToken cancellationToken
                ) => service.GetAssistanceStatusAsync(cancellationToken)
            )
            .WithName("GetOpeningBlueprintAssistanceStatus");
        openings
            .MapGet(
                "/{openingSlug}/blueprint/conversation",
                (
                    string organizationSlug,
                    string openingSlug,
                    IOpeningBlueprintConversations service,
                    CancellationToken cancellationToken
                ) => service.GetLatestConversationAsync(openingSlug, cancellationToken)
            )
            .WithName("GetOpeningBlueprintConversation");
        writes
            .MapPost(
                "/{openingSlug}/blueprint/conversations",
                (
                    string organizationSlug,
                    string openingSlug,
                    GenerateOpeningBlueprintProposal request,
                    IOpeningBlueprintConversations service,
                    CancellationToken cancellationToken
                ) => service.GenerateProposalAsync(openingSlug, request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("GenerateOpeningBlueprintProposal");
        writes
            .MapPost(
                "/{openingSlug}/blueprint/conversations/{conversationId:guid}/refine",
                (
                    string organizationSlug,
                    string openingSlug,
                    Guid conversationId,
                    RefineOpeningBlueprintProposal request,
                    IOpeningBlueprintConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.RefineProposalAsync(
                        openingSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("RefineOpeningBlueprintProposal");
        writes
            .MapPost(
                "/{openingSlug}/blueprint/conversations/{conversationId:guid}/apply",
                (
                    string organizationSlug,
                    string openingSlug,
                    Guid conversationId,
                    ApplyOpeningBlueprintProposal request,
                    IOpeningBlueprintConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.ApplyProposalAsync(
                        openingSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("ApplyOpeningBlueprintProposal");
        writes
            .MapPost(
                "/{openingSlug}/blueprint/conversations/{conversationId:guid}/discard",
                (
                    string organizationSlug,
                    string openingSlug,
                    Guid conversationId,
                    CloseOpeningBlueprintConversation request,
                    IOpeningBlueprintConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.DiscardProposalAsync(
                        openingSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("DiscardOpeningBlueprintProposal");
    }
}

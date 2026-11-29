using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class OpeningConversationEndpoints
{
    internal static void Map(RouteGroupBuilder openings, RouteGroupBuilder writes)
    {
        openings
            .MapGet(
                "/assistance",
                (
                    string organizationSlug,
                    IOpeningConversations service,
                    CancellationToken cancellationToken
                ) => service.GetAssistanceStatusAsync(cancellationToken)
            )
            .WithName("GetOpeningAssistanceStatus");
        openings
            .MapGet(
                "/{openingSlug}/conversation",
                (
                    string organizationSlug,
                    string openingSlug,
                    IOpeningConversations service,
                    CancellationToken cancellationToken
                ) => service.GetLatestConversationAsync(openingSlug, cancellationToken)
            )
            .WithName("GetOpeningConversation");
        writes
            .MapPost(
                "/{openingSlug}/conversations",
                (
                    string organizationSlug,
                    string openingSlug,
                    GenerateOpeningProposal request,
                    IOpeningConversations service,
                    CancellationToken cancellationToken
                ) => service.GenerateProposalAsync(openingSlug, request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("GenerateOpeningProposal");
        writes
            .MapPost(
                "/{openingSlug}/conversations/{conversationId:guid}/refine",
                (
                    string organizationSlug,
                    string openingSlug,
                    Guid conversationId,
                    RefineOpeningProposal request,
                    IOpeningConversations service,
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
            .WithName("RefineOpeningProposal");
        writes
            .MapPost(
                "/{openingSlug}/conversations/{conversationId:guid}/apply",
                (
                    string organizationSlug,
                    string openingSlug,
                    Guid conversationId,
                    ApplyOpeningProposal request,
                    IOpeningConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.ApplyProposalAsync(
                        openingSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("ApplyOpeningProposal");
        writes
            .MapPost(
                "/{openingSlug}/conversations/{conversationId:guid}/discard",
                (
                    string organizationSlug,
                    string openingSlug,
                    Guid conversationId,
                    CloseOpeningConversation request,
                    IOpeningConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.DiscardProposalAsync(
                        openingSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("DiscardOpeningProposal");
    }
}

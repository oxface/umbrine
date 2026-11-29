using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class OpeningTypeConversationEndpoints
{
    internal static void Map(RouteGroupBuilder types, RouteGroupBuilder writes)
    {
        types
            .MapGet(
                "/assistance",
                (
                    string organizationSlug,
                    IOpeningTypeConversations service,
                    CancellationToken cancellationToken
                ) => service.GetAssistanceStatusAsync(cancellationToken)
            )
            .WithName("GetOpeningTypeAssistanceStatus");
        types
            .MapGet(
                "/{openingTypeSlug}/conversation",
                (
                    string organizationSlug,
                    string openingTypeSlug,
                    IOpeningTypeConversations service,
                    CancellationToken cancellationToken
                ) => service.GetLatestConversationAsync(openingTypeSlug, cancellationToken)
            )
            .WithName("GetOpeningTypeConversation");
        writes
            .MapPost(
                "/{openingTypeSlug}/conversations",
                (
                    string organizationSlug,
                    string openingTypeSlug,
                    GenerateOpeningTypeProposal request,
                    IOpeningTypeConversations service,
                    CancellationToken cancellationToken
                ) => service.GenerateProposalAsync(openingTypeSlug, request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("GenerateOpeningTypeProposal");
        writes
            .MapPost(
                "/{openingTypeSlug}/conversations/{conversationId:guid}/refine",
                (
                    string organizationSlug,
                    string openingTypeSlug,
                    Guid conversationId,
                    RefineOpeningTypeProposal request,
                    IOpeningTypeConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.RefineProposalAsync(
                        openingTypeSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("RefineOpeningTypeProposal");
        writes
            .MapPost(
                "/{openingTypeSlug}/conversations/{conversationId:guid}/apply",
                (
                    string organizationSlug,
                    string openingTypeSlug,
                    Guid conversationId,
                    ApplyOpeningTypeProposal request,
                    IOpeningTypeConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.ApplyProposalAsync(
                        openingTypeSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("ApplyOpeningTypeProposal");
        writes
            .MapPost(
                "/{openingTypeSlug}/conversations/{conversationId:guid}/discard",
                (
                    string organizationSlug,
                    string openingTypeSlug,
                    Guid conversationId,
                    CloseOpeningTypeConversation request,
                    IOpeningTypeConversations service,
                    CancellationToken cancellationToken
                ) =>
                    service.DiscardProposalAsync(
                        openingTypeSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("DiscardOpeningTypeProposal");
    }
}

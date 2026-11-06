using Umbrine.Hiring.Contracts.Considerations.Preparation;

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
                    CancellationToken cancellationToken
                ) => service.GetLatestConversationAsync(considerationSlug, cancellationToken)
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
                    CancellationToken cancellationToken
                ) => service.GenerateProposalAsync(considerationSlug, request, cancellationToken)
            )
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
                    CancellationToken cancellationToken
                ) =>
                    service.RefineProposalAsync(
                        considerationSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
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
                    CancellationToken cancellationToken
                ) =>
                    service.ApplyProposalAsync(
                        considerationSlug,
                        conversationId,
                        request,
                        cancellationToken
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
                    CancellationToken cancellationToken
                ) =>
                    service.DiscardProposalAsync(
                        considerationSlug,
                        conversationId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("DiscardInterviewPreparationProposal");
    }
}

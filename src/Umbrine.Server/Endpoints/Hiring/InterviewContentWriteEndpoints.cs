using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class InterviewContentWriteEndpoints
{
    internal static void Map(RouteGroupBuilder writes)
    {
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    InterviewContentKind kind,
                    IInterviewContentService service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(kind, cancellationToken)
            )
            .WithName("CreateInterviewContent");
        writes
            .MapPut(
                "/{itemSlug}/draft",
                (
                    string organizationSlug,
                    string itemSlug,
                    SaveInterviewContentDraft request,
                    IInterviewContentService service,
                    CancellationToken cancellationToken
                ) => service.SaveDraftAsync(itemSlug, request, cancellationToken)
            )
            .WithName("SaveInterviewContentDraft");
        writes
            .MapPost(
                "/{itemSlug}/publish",
                (
                    string organizationSlug,
                    string itemSlug,
                    PublishInterviewContent request,
                    IInterviewContentService service,
                    CancellationToken cancellationToken
                ) => service.PublishAsync(itemSlug, request, cancellationToken)
            )
            .WithName("PublishInterviewContent");
        writes
            .MapPost(
                "/{itemSlug}/revise",
                (
                    string organizationSlug,
                    string itemSlug,
                    InterviewContentVersion request,
                    IInterviewContentService service,
                    CancellationToken cancellationToken
                ) => service.ReviseAsync(itemSlug, request.ExpectedVersion, cancellationToken)
            )
            .WithName("ReviseInterviewContent");
    }
}

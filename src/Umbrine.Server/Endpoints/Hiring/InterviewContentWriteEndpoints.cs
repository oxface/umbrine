using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class InterviewContentWriteEndpoints
{
    internal static void Map(RouteGroupBuilder writes)
    {
        writes
            .MapPost(
                "/{itemSlug}/remove",
                (
                    string organizationSlug,
                    string itemSlug,
                    InterviewContentVersion request,
                    IInterviewContentService service,
                    CancellationToken cancellationToken
                ) => service.RemoveAsync(itemSlug, request.ExpectedVersion, cancellationToken)
            )
            .WithName("RemoveInterviewContent");
        writes
            .MapPost(
                "/{itemSlug}/restore",
                (
                    string organizationSlug,
                    string itemSlug,
                    InterviewContentVersion request,
                    IInterviewContentService service,
                    CancellationToken cancellationToken
                ) => service.RestoreAsync(itemSlug, request.ExpectedVersion, cancellationToken)
            )
            .WithName("RestoreInterviewContent");
        writes
            .MapPost(
                "/{itemSlug}/exclusion",
                (
                    string organizationSlug,
                    string itemSlug,
                    ExcludeInterviewContent request,
                    IInterviewContentExclusions exclusions,
                    CancellationToken cancellationToken
                ) => exclusions.ExcludeAsync(itemSlug, request, cancellationToken)
            )
            .WithName("ExcludeInterviewContent");
        writes
            .MapDelete(
                "/exclusions/{exclusionId:guid}",
                (
                    string organizationSlug,
                    Guid exclusionId,
                    IInterviewContentExclusions exclusions,
                    CancellationToken cancellationToken
                ) => exclusions.RestoreAsync(exclusionId, cancellationToken)
            )
            .WithName("RestoreInterviewContentExclusion");
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    InterviewContentKind kind,
                    string? criterionSlug,
                    int? revision,
                    IInterviewContentService service,
                    CancellationToken cancellationToken
                ) =>
                    service.CreateAsync(
                        kind,
                        cancellationToken,
                        criterionSlug is null ? null : new(criterionSlug, revision ?? 0, [])
                    )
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

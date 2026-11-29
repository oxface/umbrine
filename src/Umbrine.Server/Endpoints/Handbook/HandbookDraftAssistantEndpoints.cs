using Microsoft.AspNetCore.Mvc;
using Umbrine.Handbook.Contracts;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Handbook;

internal static class HandbookDraftAssistantEndpoints
{
    internal static void Map(RouteGroupBuilder reads, RouteGroupBuilder writes)
    {
        const string route = "/{pageSlug}/draft-assistant";
        reads
            .MapGet(
                route,
                (
                    string pageSlug,
                    IHandbookDraftAssistant assistant,
                    CancellationToken cancellationToken
                ) => assistant.GetAsync(pageSlug, cancellationToken)
            )
            .WithName("GetHandbookDraftAssistant")
            .ProducesProblem(403)
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPost(
                route,
                (
                    string pageSlug,
                    DraftHandbookMarkdown request,
                    IHandbookDraftAssistant assistant,
                    CancellationToken cancellationToken
                ) => assistant.SendAsync(pageSlug, request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .WithName("SendHandbookDraftInstruction")
            .WithMetadata(new RequestSizeLimitAttribute(2 * 1024 * 1024))
            .ProducesProblem(403)
            .ProducesProblem(429)
            .ProducesProblem(503)
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}

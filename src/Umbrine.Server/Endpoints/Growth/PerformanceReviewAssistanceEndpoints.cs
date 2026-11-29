using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Growth;

internal static class PerformanceReviewAssistanceEndpoints
{
    internal static void Map(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "/status",
                (
                    string organizationSlug,
                    Guid id,
                    IPerformanceReviewAssistance service,
                    CancellationToken cancellationToken
                ) => service.StatusAsync(id, cancellationToken)
            )
            .WithName("GetPerformanceReviewAssistanceStatus");
        group
            .MapGet(
                "/latest",
                (
                    string organizationSlug,
                    Guid id,
                    ReviewAssistanceKind kind,
                    Guid? participantId,
                    IPerformanceReviewAssistance service,
                    CancellationToken cancellationToken
                ) => service.LatestAsync(id, kind, participantId, cancellationToken)
            )
            .WithName("GetLatestPerformanceReviewAssistance");
        var writes = group.MapGroup("").AddEndpointFilter<ValidateAntiforgery>();
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    Guid id,
                    GenerateReviewDraft request,
                    IPerformanceReviewAssistance service,
                    CancellationToken cancellationToken
                ) => service.GenerateAsync(id, request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("GeneratePerformanceReviewDraft");
        writes
            .MapPost(
                "/{conversationId:guid}/refine",
                (
                    string organizationSlug,
                    Guid id,
                    Guid conversationId,
                    RefineReviewDraft request,
                    IPerformanceReviewAssistance service,
                    CancellationToken cancellationToken
                ) => service.RefineAsync(id, conversationId, request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("RefinePerformanceReviewDraft");
        writes
            .MapPost(
                "/{conversationId:guid}/adopt",
                (
                    string organizationSlug,
                    Guid id,
                    Guid conversationId,
                    AdoptReviewDraft request,
                    IPerformanceReviewAssistance service,
                    CancellationToken cancellationToken
                ) => service.AdoptAsync(id, conversationId, request, cancellationToken)
            )
            .WithName("AdoptPerformanceReviewDraft");
        writes
            .MapPost(
                "/{conversationId:guid}/discard",
                async (
                    string organizationSlug,
                    Guid id,
                    Guid conversationId,
                    GrowthVersion request,
                    IPerformanceReviewAssistance service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.DiscardAsync(
                        id,
                        conversationId,
                        request.ExpectedVersion,
                        cancellationToken
                    );
                    return Results.NoContent();
                }
            )
            .WithName("DiscardPerformanceReviewDraft");
    }
}

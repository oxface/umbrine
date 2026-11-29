using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Growth;

internal static class PlanningAssistanceEndpoints
{
    internal static void Map(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "/status",
                (
                    string organizationSlug,
                    GrowthDraftKind kind,
                    Guid? roadmapId,
                    string? skillSlug,
                    string? profileSlug,
                    IGrowthPlanningAssistance service,
                    CancellationToken cancellationToken
                ) =>
                    service.StatusAsync(
                        new(kind, roadmapId, skillSlug, profileSlug),
                        cancellationToken
                    )
            )
            .WithName("GetGrowthPlanningAssistanceStatus");
        group
            .MapGet(
                "/latest",
                (
                    string organizationSlug,
                    GrowthDraftKind kind,
                    Guid? roadmapId,
                    string? skillSlug,
                    string? profileSlug,
                    IGrowthPlanningAssistance service,
                    CancellationToken cancellationToken
                ) =>
                    service.LatestAsync(
                        new(kind, roadmapId, skillSlug, profileSlug),
                        cancellationToken
                    )
            )
            .WithName("GetLatestGrowthPlanningAssistance");
        var writes = group.MapGroup("").AddEndpointFilter<ValidateAntiforgery>();
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    GenerateGrowthDraft request,
                    IGrowthPlanningAssistance service,
                    CancellationToken cancellationToken
                ) => service.GenerateAsync(request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("GenerateGrowthPlanningDraft");
        writes
            .MapPost(
                "/{conversationId:guid}/refine",
                (
                    string organizationSlug,
                    Guid conversationId,
                    RefineGrowthDraft request,
                    IGrowthPlanningAssistance service,
                    CancellationToken cancellationToken
                ) => service.RefineAsync(conversationId, request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("RefineGrowthPlanningDraft");
        writes
            .MapPost(
                "/{conversationId:guid}/apply",
                (
                    string organizationSlug,
                    Guid conversationId,
                    ApplyGrowthDraft request,
                    IGrowthPlanningAssistance service,
                    CancellationToken cancellationToken
                ) => service.ApplyAsync(conversationId, request, cancellationToken)
            )
            .WithName("ApplyGrowthPlanningDraft");
        writes
            .MapPost(
                "/{conversationId:guid}/discard",
                async (
                    string organizationSlug,
                    Guid conversationId,
                    GrowthVersion request,
                    IGrowthPlanningAssistance service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.DiscardAsync(
                        conversationId,
                        request.ExpectedVersion,
                        cancellationToken
                    );
                    return Results.NoContent();
                }
            )
            .WithName("DiscardGrowthPlanningDraft");
    }
}

using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Growth;

internal static class ObjectiveAssistanceEndpoints
{
    internal static void Map(RouteGroupBuilder growth)
    {
        MapOwn(growth.MapGroup("/me/roadmap/objectives/{objectiveSlug}/assistance"));
        MapAssigned(growth.MapGroup("/objective-reviews/{objectiveSlug}/assistance"));
        growth
            .MapGet(
                "/shared-roadmaps/{personSlug}/objectives/{objectiveSlug}/assistance/results",
                (
                    string organizationSlug,
                    string personSlug,
                    string objectiveSlug,
                    ISharedObjectiveAssistance service,
                    CancellationToken cancellationToken
                ) => service.ResultsAsync(personSlug, objectiveSlug, cancellationToken)
            )
            .WithName("GetSharedGrowthObjectiveAssistanceResults");
    }

    private static void MapOwn(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "/status",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    ObjectiveAssistanceKind kind,
                    IMyObjectiveAssistance service,
                    CancellationToken cancellationToken
                ) => service.StatusAsync(objectiveSlug, kind, cancellationToken)
            )
            .WithName("StatusMyGrowthObjectiveAssistance");
        group
            .MapGet(
                "",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    ObjectiveAssistanceKind kind,
                    IMyObjectiveAssistance service,
                    CancellationToken cancellationToken
                ) => service.LatestAsync(objectiveSlug, kind, cancellationToken)
            )
            .WithName("LatestMyGrowthObjectiveAssistance");
        group
            .MapGet(
                "/results",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    IMyObjectiveAssistance service,
                    CancellationToken cancellationToken
                ) => service.ResultsAsync(objectiveSlug, cancellationToken)
            )
            .WithName("ResultsMyGrowthObjectiveAssistance");
        group
            .MapPost(
                "",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    ObjectiveAssistanceKind kind,
                    GenerateObjectiveAssistance request,
                    IMyObjectiveAssistance service,
                    CancellationToken cancellationToken
                ) => service.GenerateAsync(objectiveSlug, kind, request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("GenerateMyGrowthObjectiveAssistance");
        group
            .MapPost(
                "/{conversationId:guid}/refine",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    Guid conversationId,
                    RefineObjectiveAssistance request,
                    IMyObjectiveAssistance service,
                    CancellationToken cancellationToken
                ) => service.RefineAsync(objectiveSlug, conversationId, request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("RefineMyGrowthObjectiveAssistance");
        group
            .MapPost(
                "/{conversationId:guid}/apply",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    Guid conversationId,
                    ApplyObjectiveAssistance request,
                    IMyObjectiveAssistance service,
                    CancellationToken cancellationToken
                ) => service.ApplyAsync(objectiveSlug, conversationId, request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithName("ApplyMyGrowthObjectiveAssistance");
        group
            .MapPost(
                "/{conversationId:guid}/discard",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    Guid conversationId,
                    GrowthVersion request,
                    IMyObjectiveAssistance service,
                    CancellationToken cancellationToken
                ) =>
                    service.DiscardAsync(
                        objectiveSlug,
                        conversationId,
                        request.ExpectedVersion,
                        cancellationToken
                    )
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithName("DiscardMyGrowthObjectiveAssistance");
    }

    private static void MapAssigned(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "/status",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    IAssignedObjectiveAssistance service,
                    CancellationToken cancellationToken
                ) => service.StatusAsync(objectiveSlug, cancellationToken)
            )
            .WithName("StatusAssignedGrowthObjectiveAssistance");
        group
            .MapGet(
                "",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    IAssignedObjectiveAssistance service,
                    CancellationToken cancellationToken
                ) => service.LatestAsync(objectiveSlug, cancellationToken)
            )
            .WithName("LatestAssignedGrowthObjectiveAssistance");
        group
            .MapGet(
                "/results",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    IAssignedObjectiveAssistance service,
                    CancellationToken cancellationToken
                ) => service.ResultsAsync(objectiveSlug, cancellationToken)
            )
            .WithName("ResultsAssignedGrowthObjectiveAssistance");
        group
            .MapPost(
                "",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    GenerateObjectiveAssistance request,
                    IAssignedObjectiveAssistance service,
                    CancellationToken cancellationToken
                ) => service.GenerateAsync(objectiveSlug, request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("GenerateAssignedGrowthObjectiveAssistance");
        group
            .MapPost(
                "/{conversationId:guid}/refine",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    Guid conversationId,
                    RefineObjectiveAssistance request,
                    IAssignedObjectiveAssistance service,
                    CancellationToken cancellationToken
                ) => service.RefineAsync(objectiveSlug, conversationId, request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("RefineAssignedGrowthObjectiveAssistance");
        group
            .MapPost(
                "/{conversationId:guid}/apply",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    Guid conversationId,
                    ApplyObjectiveAssistance request,
                    IAssignedObjectiveAssistance service,
                    CancellationToken cancellationToken
                ) => service.ApplyAsync(objectiveSlug, conversationId, request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithName("ApplyAssignedGrowthObjectiveAssistance");
        group
            .MapPost(
                "/{conversationId:guid}/discard",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    Guid conversationId,
                    GrowthVersion request,
                    IAssignedObjectiveAssistance service,
                    CancellationToken cancellationToken
                ) =>
                    service.DiscardAsync(
                        objectiveSlug,
                        conversationId,
                        request.ExpectedVersion,
                        cancellationToken
                    )
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithName("DiscardAssignedGrowthObjectiveAssistance");
    }
}

using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class InterviewContentBatchEndpoints
{
    internal static void Map(RouteGroupBuilder reads, RouteGroupBuilder writes)
    {
        reads
            .MapGet(
                "/batches/latest",
                (
                    string organizationSlug,
                    string criterionSlug,
                    IInterviewContentBatches batches,
                    CancellationToken cancellationToken
                ) => batches.GetLatestAsync(criterionSlug, cancellationToken)
            )
            .WithName("GetLatestInterviewContentBatch");
        reads
            .MapGet(
                "/batches/{batchId:guid}",
                (
                    string organizationSlug,
                    Guid batchId,
                    IInterviewContentBatches batches,
                    CancellationToken cancellationToken
                ) => batches.GetAsync(batchId, cancellationToken)
            )
            .WithName("GetInterviewContentBatch");
        writes
            .MapPost(
                "/batches",
                (
                    string organizationSlug,
                    GenerateInterviewContentBatch request,
                    IInterviewContentBatches batches,
                    CancellationToken cancellationToken
                ) => batches.GenerateAsync(request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("GenerateInterviewContentBatch");
        writes
            .MapPost(
                "/batches/{batchId:guid}/refine",
                (
                    string organizationSlug,
                    Guid batchId,
                    RefineInterviewContentBatch request,
                    IInterviewContentBatches batches,
                    CancellationToken cancellationToken
                ) => batches.RefineAsync(batchId, request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("RefineInterviewContentBatch");
        writes
            .MapPost(
                "/batches/{batchId:guid}/apply",
                (
                    string organizationSlug,
                    Guid batchId,
                    ApplyInterviewContentBatch request,
                    IInterviewContentBatches batches,
                    CancellationToken cancellationToken
                ) => batches.ApplyAsync(batchId, request, cancellationToken)
            )
            .WithName("ApplyInterviewContentBatch");
        writes
            .MapPost(
                "/batches/{batchId:guid}/discard",
                (
                    string organizationSlug,
                    Guid batchId,
                    CloseInterviewContentBatch request,
                    IInterviewContentBatches batches,
                    CancellationToken cancellationToken
                ) => batches.DiscardAsync(batchId, request, cancellationToken)
            )
            .WithName("DiscardInterviewContentBatch");
    }
}

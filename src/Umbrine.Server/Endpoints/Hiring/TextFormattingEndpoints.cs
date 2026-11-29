using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class TextFormattingEndpoints
{
    internal static void MapCandidates(RouteGroupBuilder writes) =>
        writes
            .MapPost(
                "/{candidateSlug}/text-formatting",
                (
                    string organizationSlug,
                    string candidateSlug,
                    TextFormattingRequest request,
                    IHiringTextFormatting service,
                    CancellationToken cancellationToken
                ) => service.FormatCandidateTextAsync(candidateSlug, request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("FormatCandidateText");

    internal static void MapConsiderations(RouteGroupBuilder writes) =>
        writes
            .MapPost(
                "/{considerationSlug}/text-formatting",
                (
                    string organizationSlug,
                    string considerationSlug,
                    TextFormattingRequest request,
                    IHiringTextFormatting service,
                    CancellationToken cancellationToken
                ) =>
                    service.FormatConsiderationTextAsync(
                        considerationSlug,
                        request,
                        cancellationToken
                    )
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("FormatConsiderationText");

    internal static void MapOpenings(RouteGroupBuilder writes) =>
        writes
            .MapPost(
                "/{openingSlug}/text-formatting",
                (
                    string organizationSlug,
                    string openingSlug,
                    TextFormattingRequest request,
                    IHiringTextFormatting service,
                    CancellationToken cancellationToken
                ) => service.FormatOpeningTextAsync(openingSlug, request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("FormatOpeningText");
}

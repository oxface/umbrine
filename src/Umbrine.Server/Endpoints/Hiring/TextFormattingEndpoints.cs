using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Authoring;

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
            .WithName("FormatOpeningText");
}

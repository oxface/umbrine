using Umbrine.Server.Inference;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.Server.Endpoints.TimeReporting;

internal static partial class TimeReportingEndpoints
{
    private static void MapDrafting(RouteGroupBuilder reads, RouteGroupBuilder writes)
    {
        reads
            .MapGet(
                "",
                (
                    string organizationSlug,
                    DateOnly month,
                    ITimeEntryDrafting assistant,
                    CancellationToken cancellationToken
                ) => assistant.GetAsync(month, cancellationToken)
            )
            .WithName("GetTimeEntryDraftAssistant")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        writes
            .MapPost(
                "/turns",
                (
                    string organizationSlug,
                    DateOnly month,
                    DraftTimeEntries request,
                    ITimeEntryDrafting assistant,
                    CancellationToken cancellationToken
                ) => assistant.SendAsync(month, request, cancellationToken)
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .WithName("SendTimeEntryDraftInstruction")
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPost(
                "/apply",
                (
                    string organizationSlug,
                    DateOnly month,
                    ApplyTimeEntryDraft request,
                    ITimeEntryDrafting assistant,
                    CancellationToken cancellationToken
                ) => assistant.ApplyAsync(month, request, cancellationToken)
            )
            .WithName("ApplyTimeEntryDraftProposal")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPost(
                "/discard",
                (
                    string organizationSlug,
                    DateOnly month,
                    DiscardTimeEntryDraft request,
                    ITimeEntryDrafting assistant,
                    CancellationToken cancellationToken
                ) => assistant.DiscardAsync(month, request, cancellationToken)
            )
            .WithName("DiscardTimeEntryDraftProposal")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}

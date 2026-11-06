using Umbrine.Hiring.Contracts.Considerations.Screening;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class ScreeningDecisionEndpoints
{
    internal static void Map(RouteGroupBuilder considerations, RouteGroupBuilder writes)
    {
        considerations
            .MapGet(
                "/{considerationSlug}/screening-decision",
                (
                    string organizationSlug,
                    string considerationSlug,
                    IScreeningDecisions service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(considerationSlug, cancellationToken)
            )
            .WithName("GetScreeningDecision");
        writes
            .MapPost(
                "/{considerationSlug}/screening-decision",
                (
                    string organizationSlug,
                    string considerationSlug,
                    RecordScreeningDecision request,
                    IScreeningDecisions service,
                    CancellationToken cancellationToken
                ) => service.RecordAsync(considerationSlug, request, cancellationToken)
            )
            .WithName("RecordScreeningDecision");
    }
}

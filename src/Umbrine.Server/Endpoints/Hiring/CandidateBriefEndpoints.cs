using Umbrine.Hiring.Contracts.Considerations.Briefs;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class CandidateBriefEndpoints
{
    internal static void Map(RouteGroupBuilder considerations, RouteGroupBuilder writes)
    {
        considerations
            .MapGet(
                "/{considerationSlug}/brief",
                (
                    string organizationSlug,
                    string considerationSlug,
                    ICandidateBriefService service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(considerationSlug, cancellationToken)
            )
            .WithName("GetCandidateBrief");
        writes
            .MapPut(
                "/{considerationSlug}/brief",
                (
                    string organizationSlug,
                    string considerationSlug,
                    SaveCandidateBrief request,
                    ICandidateBriefService service,
                    CancellationToken cancellationToken
                ) => service.SaveAsync(considerationSlug, request, cancellationToken)
            )
            .WithName("SaveCandidateBrief");
        CandidateBriefConversationEndpoints.Map(considerations, writes);
    }
}

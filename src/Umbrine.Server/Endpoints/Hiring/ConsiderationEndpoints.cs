using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class ConsiderationEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var considerations = organization
            .MapGroup("/hiring/considerations")
            .WithTags("Hiring")
            .ProducesProblem(404);
        var writes = considerations
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(409)
            .ProducesProblem(422);
        TextFormattingEndpoints.MapConsiderations(writes);
        considerations
            .MapGet(
                "",
                (
                    string organizationSlug,
                    [AsParameters] PageRequest page,
                    IConsiderationsService service,
                    CancellationToken cancellationToken,
                    string? search = null,
                    string? candidateSlug = null,
                    string? openingSlug = null,
                    string? state = null,
                    string? sort = null,
                    bool descending = false
                ) =>
                    service.ListAsync(
                        page,
                        search,
                        candidateSlug,
                        openingSlug,
                        state,
                        sort,
                        descending,
                        cancellationToken
                    )
            )
            .WithName("ListHiringConsiderations");
        considerations
            .MapGet(
                "/{considerationSlug}",
                (
                    string organizationSlug,
                    string considerationSlug,
                    IConsiderationsService service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(considerationSlug, cancellationToken)
            )
            .WithName("GetHiringConsideration");
        considerations
            .MapGet(
                "/{considerationSlug}/history",
                (
                    string organizationSlug,
                    string considerationSlug,
                    [AsParameters] PageRequest page,
                    IConsiderationsService service,
                    CancellationToken cancellationToken
                ) => service.GetHistoryAsync(considerationSlug, page, cancellationToken)
            )
            .WithName("GetHiringConsiderationHistory");
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    CreateConsideration request,
                    IConsiderationsService service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(request, cancellationToken)
            )
            .WithName("CreateHiringConsideration");
        writes
            .MapPut(
                "/{considerationSlug}/context",
                (
                    string organizationSlug,
                    string considerationSlug,
                    SaveCandidateContext request,
                    IConsiderationsService service,
                    CancellationToken cancellationToken
                ) => service.SaveContextAsync(considerationSlug, request, cancellationToken)
            )
            .WithName("SaveHiringCandidateContext");
        writes
            .MapPut(
                "/{considerationSlug}/archive",
                (
                    string organizationSlug,
                    string considerationSlug,
                    ArchiveHiringRecord request,
                    IConsiderationsService service,
                    CancellationToken cancellationToken
                ) => service.SetArchivedAsync(considerationSlug, request, cancellationToken)
            )
            .WithName("ArchiveHiringConsideration");
        CandidateBriefEndpoints.Map(considerations, writes);
    }
}

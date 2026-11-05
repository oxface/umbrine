using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class CandidateEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var candidates = organization
            .MapGroup("/hiring/candidates")
            .WithTags("Hiring")
            .ProducesProblem(404);
        var writes = candidates
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(409)
            .ProducesProblem(422);
        candidates
            .MapGet(
                "",
                (
                    string organizationSlug,
                    [AsParameters] PageRequest page,
                    ICandidatesService service,
                    CancellationToken cancellationToken,
                    string? search = null,
                    string? state = null,
                    string? sort = null,
                    bool descending = false
                ) => service.ListAsync(page, search, state, sort, descending, cancellationToken)
            )
            .WithName("ListHiringCandidates");
        candidates
            .MapGet(
                "/matches",
                (
                    string organizationSlug,
                    ICandidatesService service,
                    CancellationToken cancellationToken,
                    string? email = null,
                    string? externalSystem = null,
                    string? externalReference = null
                ) =>
                    service.FindMatchesAsync(
                        email,
                        externalSystem,
                        externalReference,
                        cancellationToken
                    )
            )
            .WithName("FindHiringCandidateMatches");
        writes
            .MapPut(
                "/{candidateSlug}/sources",
                (
                    string organizationSlug,
                    string candidateSlug,
                    SaveCandidateSources request,
                    ICandidatesService service,
                    CancellationToken cancellationToken
                ) => service.SaveSourcesAsync(candidateSlug, request, cancellationToken)
            )
            .WithName("SaveHiringCandidateSources");
        TextFormattingEndpoints.MapCandidates(writes);
        candidates
            .MapGet(
                "/{candidateSlug}",
                (
                    string organizationSlug,
                    string candidateSlug,
                    ICandidatesService service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(candidateSlug, cancellationToken)
            )
            .WithName("GetHiringCandidate");
        candidates
            .MapGet(
                "/{candidateSlug}/history",
                (
                    string organizationSlug,
                    string candidateSlug,
                    [AsParameters] PageRequest page,
                    ICandidatesService service,
                    CancellationToken cancellationToken
                ) => service.GetHistoryAsync(candidateSlug, page, cancellationToken)
            )
            .WithName("GetHiringCandidateHistory");
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    ICandidatesService service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(cancellationToken)
            )
            .WithName("CreateHiringCandidate");
        writes
            .MapPut(
                "/{candidateSlug}",
                (
                    string organizationSlug,
                    string candidateSlug,
                    SaveCandidate request,
                    ICandidatesService service,
                    CancellationToken cancellationToken
                ) => service.SaveAsync(candidateSlug, request, cancellationToken)
            )
            .WithName("SaveHiringCandidate");
        writes
            .MapPut(
                "/{candidateSlug}/archive",
                (
                    string organizationSlug,
                    string candidateSlug,
                    ArchiveHiringRecord request,
                    ICandidatesService service,
                    CancellationToken cancellationToken
                ) => service.SetArchivedAsync(candidateSlug, request, cancellationToken)
            )
            .WithName("ArchiveHiringCandidate");
    }
}

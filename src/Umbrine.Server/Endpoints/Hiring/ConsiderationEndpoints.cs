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
        HiringPipelineEndpoints.Map(considerations, writes);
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
                    SaveScreeningNotes request,
                    IConsiderationsService service,
                    CancellationToken cancellationToken
                ) => service.SaveScreeningNotesAsync(considerationSlug, request, cancellationToken)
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
        writes
            .MapPost(
                "/register-candidate",
                (
                    string organizationSlug,
                    RegisterCandidateForOpening request,
                    IConsiderationsService service,
                    CancellationToken cancellationToken
                ) => service.RegisterCandidateAsync(request, cancellationToken)
            )
            .WithName("RegisterHiringCandidateForOpening");
        writes
            .MapPut(
                "/{considerationSlug}/cv",
                (
                    string organizationSlug,
                    string considerationSlug,
                    RefreshCandidateCv request,
                    IConsiderationsService service,
                    CancellationToken cancellationToken
                ) => service.RefreshCvAsync(considerationSlug, request, cancellationToken)
            )
            .WithName("RefreshHiringCandidateCv");
        writes
            .MapPut(
                "/{considerationSlug}/background-source",
                (
                    string organizationSlug,
                    string considerationSlug,
                    SelectCandidateBackground request,
                    IConsiderationsService service,
                    CancellationToken cancellationToken
                ) => service.SelectBackgroundAsync(considerationSlug, request, cancellationToken)
            )
            .WithName("SelectHiringCandidateBackground");
        ScreeningDecisionEndpoints.Map(considerations, writes);
        CandidateBriefEndpoints.Map(considerations, writes);
        InterviewPreparationEndpoints.Map(considerations, writes);
    }
}

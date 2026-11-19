using Umbrine.Personnel.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class ProbationEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var probation = organization
            .MapGroup("/personnel/probation")
            .WithTags("Personnel probation")
            .ProducesProblem(404);
        var writes = probation
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(409)
            .ProducesProblem(422);
        MapReads(probation);
        MapWrites(writes);
    }

    private static void MapReads(RouteGroupBuilder probation)
    {
        probation
            .MapGet(
                "/cases",
                (
                    string organizationSlug,
                    IProbations service,
                    CancellationToken cancellationToken
                ) => service.ListAsync(cancellationToken)
            )
            .WithName("ListProbationCases");
        probation
            .MapGet(
                "/cases/{id:guid}",
                (
                    string organizationSlug,
                    Guid id,
                    IProbations service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(id, cancellationToken)
            )
            .WithName("GetProbationCase");
        probation
            .MapGet(
                "/presets",
                (
                    string organizationSlug,
                    IProbations service,
                    CancellationToken cancellationToken
                ) => service.ListPresetsAsync(cancellationToken)
            )
            .WithName("ListProbationPresets");
        probation
            .MapGet(
                "/subjects",
                (
                    string organizationSlug,
                    IProbations service,
                    CancellationToken cancellationToken
                ) => service.ListSubjectsAsync(cancellationToken)
            )
            .WithName("ListProbationSubjects");
        probation
            .MapGet(
                "/members",
                (
                    string organizationSlug,
                    IProbations service,
                    CancellationToken cancellationToken
                ) => service.ListMembersAsync(cancellationToken)
            )
            .WithName("ListProbationMembers");
        probation
            .MapGet(
                "/profiles",
                (
                    string organizationSlug,
                    string? search,
                    IProbations service,
                    CancellationToken cancellationToken
                ) => service.ListProfilesAsync(search, cancellationToken)
            )
            .WithName("ListProbationProfiles");
    }

    private static void MapWrites(RouteGroupBuilder writes)
    {
        writes
            .MapPost(
                "/presets",
                (
                    string organizationSlug,
                    ProbationPresetSettings request,
                    IProbations service,
                    CancellationToken cancellationToken
                ) => service.CreatePresetAsync(request, cancellationToken)
            )
            .WithName("CreateProbationPreset");
        writes
            .MapPut(
                "/presets/{id:guid}",
                (
                    string organizationSlug,
                    Guid id,
                    SaveProbationPreset request,
                    IProbations service,
                    CancellationToken cancellationToken
                ) => service.SavePresetAsync(id, request, cancellationToken)
            )
            .WithName("SaveProbationPreset");
        writes
            .MapPost(
                "/cases",
                (
                    string organizationSlug,
                    ApplyProbationPreset request,
                    IProbations service,
                    CancellationToken cancellationToken
                ) => service.ApplyPresetAsync(request, cancellationToken)
            )
            .WithName("ApplyProbationPreset");
        writes
            .MapPut(
                "/cases/{id:guid}/setup",
                (
                    string organizationSlug,
                    Guid id,
                    SaveProbationSetup request,
                    IProbations service,
                    CancellationToken cancellationToken
                ) => service.SaveSetupAsync(id, request, cancellationToken)
            )
            .WithName("SaveProbationSetup");
        writes
            .MapPost(
                "/cases/{id:guid}/review",
                (
                    string organizationSlug,
                    Guid id,
                    ProbationVersion request,
                    IProbations service,
                    CancellationToken cancellationToken
                ) => service.PrepareReviewAsync(id, request, cancellationToken)
            )
            .WithName("PrepareProbationReview");
        writes
            .MapPost(
                "/cases/{id:guid}/contributions",
                (
                    string organizationSlug,
                    Guid id,
                    ContributeToProbation request,
                    IProbations service,
                    CancellationToken cancellationToken
                ) => service.ContributeAsync(id, request, cancellationToken)
            )
            .WithName("ContributeToProbation");
        writes
            .MapPost(
                "/cases/{id:guid}/extension",
                (
                    string organizationSlug,
                    Guid id,
                    ExtendProbation request,
                    IProbations service,
                    CancellationToken cancellationToken
                ) => service.ExtendAsync(id, request, cancellationToken)
            )
            .WithName("ExtendProbation");
        writes
            .MapPost(
                "/cases/{id:guid}/cancellation",
                (
                    string organizationSlug,
                    Guid id,
                    CancelProbation request,
                    IProbations service,
                    CancellationToken cancellationToken
                ) => service.CancelAsync(id, request, cancellationToken)
            )
            .WithName("CancelProbation");
        writes
            .MapPost(
                "/cases/{id:guid}/outcome",
                (
                    string organizationSlug,
                    Guid id,
                    DecideProbation request,
                    IProbations service,
                    CancellationToken cancellationToken
                ) => service.DecideAsync(id, request, cancellationToken)
            )
            .WithName("DecideProbation");
    }
}

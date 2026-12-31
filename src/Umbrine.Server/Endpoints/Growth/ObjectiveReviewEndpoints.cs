using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Growth;

internal static class ObjectiveReviewEndpoints
{
    internal static void Map(RouteGroupBuilder growth)
    {
        growth
            .MapGet(
                "/me/objective-review-work",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    IMyObjectiveReviewWork service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListMyGrowthObjectiveReviewWork");
        growth
            .MapGet(
                "/me/roadmaps/{roadmapId:guid}/assessors",
                (
                    string organizationSlug,
                    Guid roadmapId,
                    IRoadmapAssessorReadership service,
                    CancellationToken cancellationToken
                ) => service.OwnAsync(roadmapId, cancellationToken)
            )
            .WithName("GetMyGrowthRoadmapAssessors");
        growth
            .MapGet(
                "/shared-roadmaps/{personSlug}/roadmaps/{roadmapId:guid}/assessors",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid roadmapId,
                    IRoadmapAssessorReadership service,
                    CancellationToken cancellationToken
                ) => service.SharedAsync(personSlug, roadmapId, cancellationToken)
            )
            .WithName("GetSharedGrowthRoadmapAssessors");
        MapOwn(growth.MapGroup("/me/roadmap/objectives/{objectiveSlug}/review"));
        MapAssigned(growth.MapGroup("/objective-reviews"));
        MapCoordination(growth.MapGroup("/mentoring/{personSlug}/roadmaps"));
        growth
            .MapGet(
                "/shared-roadmaps/{personSlug}/objectives/{objectiveSlug}/review",
                (
                    string organizationSlug,
                    string personSlug,
                    string objectiveSlug,
                    ISharedObjectiveReviews service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(personSlug, objectiveSlug, cancellationToken)
            )
            .WithName("GetSharedGrowthObjectiveReview");
    }

    private static void MapOwn(RouteGroupBuilder own)
    {
        own.MapGet(
                "",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    IMyObjectiveReviews service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(objectiveSlug, cancellationToken)
            )
            .WithName("GetMyGrowthObjectiveReview");
        var writes = own.MapGroup("").AddEndpointFilter<ValidateAntiforgery>();
        writes
            .MapPost(
                "/agreement",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    RequestObjectiveAgreement request,
                    IMyObjectiveReviews service,
                    CancellationToken cancellationToken
                ) => service.RequestAgreementAsync(objectiveSlug, request, cancellationToken)
            )
            .WithName("RequestGrowthObjectiveAgreement");
        writes
            .MapPost(
                "/cancellation",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    RequestObjectiveCancellation request,
                    IMyObjectiveReviews service,
                    CancellationToken cancellationToken
                ) => service.RequestCancellationAsync(objectiveSlug, request, cancellationToken)
            )
            .WithName("RequestGrowthObjectiveCancellation");
        writes
            .MapPost(
                "/cancellation/withdraw",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    WithdrawObjectiveCancellation request,
                    IMyObjectiveReviews service,
                    CancellationToken cancellationToken
                ) => service.WithdrawCancellationAsync(objectiveSlug, request, cancellationToken)
            )
            .WithName("WithdrawGrowthObjectiveCancellation");
        writes
            .MapPut(
                "/claim-draft",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    SaveObjectiveClaimDraft request,
                    IMyObjectiveReviews service,
                    CancellationToken cancellationToken
                ) => service.SaveClaimDraftAsync(objectiveSlug, request, cancellationToken)
            )
            .WithName("SaveMyGrowthObjectiveClaimDraft");
        writes
            .MapPost(
                "/claims",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    SubmitObjectiveClaim request,
                    IMyObjectiveReviews service,
                    CancellationToken cancellationToken
                ) => service.SubmitClaimAsync(objectiveSlug, request, cancellationToken)
            )
            .WithName("SubmitGrowthObjectiveClaim");
    }

    private static void MapAssigned(RouteGroupBuilder assigned)
    {
        assigned
            .MapGet(
                "",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    IAssignedObjectiveReviews service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListAssignedGrowthObjectiveReviews");
        assigned
            .MapGet(
                "/{objectiveSlug}",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    IAssignedObjectiveReviews service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(objectiveSlug, cancellationToken)
            )
            .WithName("GetAssignedGrowthObjectiveReview");
        assigned
            .MapGet(
                "/{objectiveSlug}/history",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    int? pageIndex,
                    int? pageSize,
                    IAssignedObjectiveReviews service,
                    CancellationToken cancellationToken
                ) =>
                    service.HistoryAsync(
                        objectiveSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetAssignedGrowthObjectiveHistory");
        assigned
            .MapGet(
                "/{objectiveSlug}/history/{entryId:guid}",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    Guid entryId,
                    IAssignedObjectiveReviews service,
                    CancellationToken cancellationToken
                ) => service.HistoryEntryAsync(objectiveSlug, entryId, cancellationToken)
            )
            .WithName("GetAssignedGrowthObjectiveHistoryEntry");
        assigned
            .MapGet(
                "/{objectiveSlug}/skills/{skillSlug}/revisions/{revision:int}",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    string skillSlug,
                    int revision,
                    IAssignedObjectiveReviews service,
                    CancellationToken cancellationToken
                ) => service.SkillAsync(objectiveSlug, skillSlug, revision, cancellationToken)
            )
            .WithName("GetAssignedGrowthObjectiveSkill");
        var writes = assigned.MapGroup("").AddEndpointFilter<ValidateAntiforgery>();
        writes
            .MapPost(
                "/{objectiveSlug}/agreement-decision",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    DecideObjectiveAgreement request,
                    IAssignedObjectiveReviews service,
                    CancellationToken cancellationToken
                ) => service.DecideAgreementAsync(objectiveSlug, request, cancellationToken)
            )
            .WithName("DecideGrowthObjectiveAgreement");
        writes
            .MapPost(
                "/{objectiveSlug}/cancellation-decision",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    DecideObjectiveCancellation request,
                    IAssignedObjectiveReviews service,
                    CancellationToken cancellationToken
                ) => service.DecideCancellationAsync(objectiveSlug, request, cancellationToken)
            )
            .WithName("DecideGrowthObjectiveCancellation");
        writes
            .MapPost(
                "/{objectiveSlug}/claim-decision",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    DecideObjectiveClaim request,
                    IAssignedObjectiveReviews service,
                    CancellationToken cancellationToken
                ) => service.DecideClaimAsync(objectiveSlug, request, cancellationToken)
            )
            .WithName("DecideGrowthObjectiveClaim");
    }

    private static void MapCoordination(RouteGroupBuilder assignments)
    {
        assignments
            .MapGet(
                "",
                (
                    string organizationSlug,
                    string personSlug,
                    int? pageIndex,
                    int? pageSize,
                    IRoadmapAssessors service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        personSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListGrowthRoadmapAssessorAssignments");
        assignments
            .MapGet(
                "/{roadmapId:guid}/assessors",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid roadmapId,
                    IRoadmapAssessors service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(personSlug, roadmapId, cancellationToken)
            )
            .WithName("GetGrowthRoadmapAssessors");
        assignments
            .MapPut(
                "/{roadmapId:guid}/assessors",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid roadmapId,
                    ChangeRoadmapAssessor request,
                    IRoadmapAssessors service,
                    CancellationToken cancellationToken
                ) => service.ChangeAsync(personSlug, roadmapId, request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithName("ChangeGrowthRoadmapAssessor");
        assignments
            .MapGet(
                "/{roadmapId:guid}/assessor-history",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid roadmapId,
                    int? pageIndex,
                    int? pageSize,
                    IRoadmapAssessors service,
                    CancellationToken cancellationToken
                ) =>
                    service.HistoryAsync(
                        personSlug,
                        roadmapId,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetGrowthRoadmapAssessorHistory");
        assignments
            .MapGet(
                "/{roadmapId:guid}/assessor-history/{entryId:guid}",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid roadmapId,
                    Guid entryId,
                    IRoadmapAssessors service,
                    CancellationToken cancellationToken
                ) => service.HistoryEntryAsync(personSlug, roadmapId, entryId, cancellationToken)
            )
            .WithName("GetGrowthRoadmapAssessorHistoryEntry");
    }
}

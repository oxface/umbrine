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
        MapOwn(growth.MapGroup("/me/roadmap/objectives/{objectiveSlug}/review"));
        MapAssigned(growth.MapGroup("/objective-reviews"));
        MapCoordination(growth.MapGroup("/mentoring/{personSlug}/objectives"));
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
                "/{objectiveSlug}/approver-history",
                (
                    string organizationSlug,
                    string personSlug,
                    string objectiveSlug,
                    int? pageIndex,
                    int? pageSize,
                    IObjectiveApprovers service,
                    CancellationToken cancellationToken
                ) =>
                    service.HistoryAsync(
                        personSlug,
                        objectiveSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetGrowthObjectiveApproverHistory");
        assignments
            .MapGet(
                "",
                (
                    string organizationSlug,
                    string personSlug,
                    int? pageIndex,
                    int? pageSize,
                    IObjectiveApprovers service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        personSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListGrowthObjectiveApprovers");
        assignments
            .MapPut(
                "/{objectiveSlug}/approver",
                (
                    string organizationSlug,
                    string personSlug,
                    string objectiveSlug,
                    ChangeObjectiveApprover request,
                    IObjectiveApprovers service,
                    CancellationToken cancellationToken
                ) => service.ChangeAsync(personSlug, objectiveSlug, request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithName("ChangeGrowthObjectiveApprover");
    }
}

using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Growth;

internal static class PerformanceReviewEndpoints
{
    internal static void Map(RouteGroupBuilder group)
    {
        PerformanceReviewRecurrenceEndpoints.Map(group.MapGroup("/recurrence"));
        PerformanceReviewRequestEndpoints.Map(group.MapGroup("/requests"));
        PerformanceReviewAssistanceEndpoints.Map(group.MapGroup("/{id:guid}/assistance"));
        group
            .MapGet(
                "",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListPerformanceReviews");
        group
            .MapGet(
                "/subjects",
                (
                    string organizationSlug,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.SubjectsAsync(cancellationToken)
            )
            .WithName("ListPerformanceReviewSubjects");
        group
            .MapGet(
                "/candidates",
                (
                    string organizationSlug,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.CandidatesAsync(cancellationToken)
            )
            .WithName("ListPerformanceReviewCandidates");
        group
            .MapGet(
                "/{id:guid}",
                (
                    string organizationSlug,
                    Guid id,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(id, cancellationToken)
            )
            .WithName("GetPerformanceReview");
        group
            .MapGet(
                "/framework/skills",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) =>
                    service.SkillsAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListPerformanceReviewSkills");
        group
            .MapGet(
                "/framework/skills/{skillSlug}/revisions/{revision:int}",
                (
                    string organizationSlug,
                    string skillSlug,
                    int revision,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.SkillAsync(skillSlug, revision, cancellationToken)
            )
            .WithName("GetPerformanceReviewSkill");
        group
            .MapGet(
                "/framework/profiles",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) =>
                    service.ProfilesAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListPerformanceReviewProfiles");
        group
            .MapGet(
                "/framework/profiles/{profileSlug}/revisions/{revision:int}",
                (
                    string organizationSlug,
                    string profileSlug,
                    int revision,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.ProfileAsync(profileSlug, revision, cancellationToken)
            )
            .WithName("GetPerformanceReviewProfile");
        group
            .MapGet(
                "/{id:guid}/suggestions",
                (
                    string organizationSlug,
                    Guid id,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.SuggestionsAsync(id, cancellationToken)
            )
            .WithName("GetPerformanceReviewSuggestions");
        group
            .MapGet(
                "/{id:guid}/assessor-coverage",
                (
                    string organizationSlug,
                    Guid id,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.AssessorCoverageAsync(id, cancellationToken)
            )
            .WithName("GetPerformanceReviewAssessorCoverage");
        group
            .MapGet(
                "/{id:guid}/recorded-work",
                (
                    string organizationSlug,
                    Guid id,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.RecordedWorkAsync(id, cancellationToken)
            )
            .WithName("GetPerformanceReviewRecordedWork");
        var writes = group.MapGroup("").AddEndpointFilter<ValidateAntiforgery>();
        group
            .MapGet(
                "/{id:guid}/meeting-attendees",
                (
                    string organizationSlug,
                    Guid id,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.MeetingAttendeesAsync(id, cancellationToken)
            )
            .WithName("GetPerformanceReviewMeetingAttendees")
            .ProducesProblem(403)
            .ProducesProblem(404);
        writes
            .MapPut(
                "/{id:guid}/meeting-attendees",
                (
                    string organizationSlug,
                    Guid id,
                    ChangeReviewMeetingAttendees request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.ChangeMeetingAttendeesAsync(id, request, cancellationToken)
            )
            .WithName("ChangePerformanceReviewMeetingAttendees")
            .ProducesProblem(400)
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(422);
        writes
            .MapPost(
                "/{id:guid}/experience-proposals",
                (
                    string organizationSlug,
                    Guid id,
                    ApplyReviewExperienceProposals request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.ApplyExperienceProposalsAsync(id, request, cancellationToken)
            )
            .WithName("ApplyPerformanceReviewExperienceProposals");
        writes
            .MapPost(
                "/{id:guid}/participants/{participantId:guid}/prepare",
                (
                    string organizationSlug,
                    Guid id,
                    Guid participantId,
                    SubmitReviewContribution request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) =>
                    service.PrepareSelfAssessmentAsync(
                        id,
                        participantId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("PreparePerformanceReviewSelfAssessment");
        writes
            .MapPost(
                "/{id:guid}/responsibilities",
                (
                    string organizationSlug,
                    Guid id,
                    ChangeReviewResponsibilities request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.ChangeResponsibilitiesAsync(id, request, cancellationToken)
            )
            .WithName("ChangePerformanceReviewResponsibilities");
        writes
            .MapPost(
                "/{id:guid}/assessors",
                (
                    string organizationSlug,
                    Guid id,
                    AddReviewAssessor request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.AddAssessorAsync(id, request, cancellationToken)
            )
            .WithName("AddPerformanceReviewAssessor");
        writes
            .MapPost(
                "/{id:guid}/participants/remove",
                (
                    string organizationSlug,
                    Guid id,
                    RemoveReviewParticipant request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.RemoveParticipantAsync(id, request, cancellationToken)
            )
            .WithName("RemovePerformanceReviewParticipant");
        writes
            .MapPost(
                "/{id:guid}/scope",
                (
                    string organizationSlug,
                    Guid id,
                    ChangeReviewScope request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.ChangeScopeAsync(id, request, cancellationToken)
            )
            .WithName("ChangePerformanceReviewScope");
        writes
            .MapPost(
                "/{id:guid}/sources",
                (
                    string organizationSlug,
                    Guid id,
                    GrowthVersion request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.IncludeSourcesAsync(id, request.ExpectedVersion, cancellationToken)
            )
            .WithName("IncludePerformanceReviewSources");
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    CreatePerformanceReview request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(request, cancellationToken)
            )
            .WithName("CreatePerformanceReview");
        writes
            .MapPut(
                "/{id:guid}/preparation",
                (
                    string organizationSlug,
                    Guid id,
                    SaveReviewPreparation request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.SavePreparationAsync(id, request, cancellationToken)
            )
            .WithName("SavePerformanceReviewPreparation");
        writes
            .MapPost(
                "/{id:guid}/initiate",
                (
                    string organizationSlug,
                    Guid id,
                    GrowthVersion request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.InitiateAsync(id, request.ExpectedVersion, cancellationToken)
            )
            .WithName("InitiatePerformanceReview");
        writes
            .MapPut(
                "/{id:guid}/participants/{participantId:guid}/draft",
                (
                    string organizationSlug,
                    Guid id,
                    Guid participantId,
                    SaveReviewContribution request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.SaveContributionAsync(id, participantId, request, cancellationToken)
            )
            .WithName("SavePerformanceReviewContribution");
        writes
            .MapPost(
                "/{id:guid}/participants/{participantId:guid}/submit",
                (
                    string organizationSlug,
                    Guid id,
                    Guid participantId,
                    SubmitReviewContribution request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.SubmitContributionAsync(id, participantId, request, cancellationToken)
            )
            .WithName("SubmitPerformanceReviewContribution");
        writes
            .MapPut(
                "/{id:guid}/consolidation",
                (
                    string organizationSlug,
                    Guid id,
                    SaveReviewConsolidation request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.SaveConsolidationAsync(id, request, cancellationToken)
            )
            .WithName("SavePerformanceReviewConsolidation");
        writes
            .MapPost(
                "/{id:guid}/consolidation/submit",
                (
                    string organizationSlug,
                    Guid id,
                    SubmitReviewConsolidation request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.SubmitConsolidationAsync(id, request, cancellationToken)
            )
            .WithName("SubmitPerformanceReviewConsolidation");
        writes
            .MapPost(
                "/{id:guid}/decision",
                (
                    string organizationSlug,
                    Guid id,
                    DecidePerformanceReview request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.DecideAsync(id, request, cancellationToken)
            )
            .WithName("DecidePerformanceReview");
        writes
            .MapPost(
                "/{id:guid}/returns",
                (
                    string organizationSlug,
                    Guid id,
                    ReturnReviewWork request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.ReturnAsync(id, request, cancellationToken)
            )
            .WithName("ReturnPerformanceReviewWork");
        writes
            .MapPost(
                "/{id:guid}/participants/replace",
                (
                    string organizationSlug,
                    Guid id,
                    ReplaceReviewParticipant request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.ReplaceParticipantAsync(id, request, cancellationToken)
            )
            .WithName("ReplacePerformanceReviewParticipant");
        writes
            .MapPost(
                "/{id:guid}/cancel",
                (
                    string organizationSlug,
                    Guid id,
                    CancelPerformanceReview request,
                    IPerformanceReviews service,
                    CancellationToken cancellationToken
                ) => service.CancelAsync(id, request, cancellationToken)
            )
            .WithName("CancelPerformanceReview");
    }
}

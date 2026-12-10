using System.Collections.Concurrent;
using System.Data.Common;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Considerations.Screening;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Contracts.Workflows;
using Umbrine.Hiring.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class HiringWorkflowTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HiringWorkflow_PublishedStageEvidenceAndAcceptedOffer_RecordsOnePersonnelEmployment()
    {
        var data = await new InterviewPreparationTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(
            data.Owner,
            new(ConsiderationPermissions.Decide, true, 0),
            Token
        );
        var plans = scope.GetRequiredService<IHiringWorkflowPlans>();
        var pipeline = scope.GetRequiredService<IHiringPipeline>();
        var screening = scope.GetRequiredService<IScreeningDecisions>();
        var prep = scope.GetRequiredService<IInterviewPreparationService>();
        var sessions = scope.GetRequiredService<IInterviewSessions>();
        var reports = scope.GetRequiredService<IInterviewReports>();
        var publications = scope.GetRequiredService<IInterviewReportCompletions>();
        var publishedReports = scope.GetRequiredService<IInterviewPublishedReports>();
        var handoffs = scope.GetRequiredService<IHiringEmploymentHandoffs>();
        var standalone = await scope
            .GetRequiredService<IOpeningBlueprintService>()
            .GetAsync(data.OpeningSlug, Token);
        var stages = new HiringWorkflowStage[]
        {
            new("Applications", HiringStageKind.ApplicationReview, [], []),
            new(
                "Technical and PM",
                HiringStageKind.Assessment,
                ["Hiring approver"],
                [
                    new("Technical", standalone.Content, RequiresLibraryQuestion: true),
                    new("PM", standalone.Content with { Name = "PM" }),
                ]
            ),
            new("Offer", HiringStageKind.Offer, [], []),
        };
        var template = await plans.PublishAsync(new(null, 0, "Engineering", stages), Token);
        var adopted = await plans.AdoptAsync(data.OpeningSlug, new(template.Id, 1, 0), Token);
        Assert.Empty(adopted.UncoveredCriteria);
        var customized = await plans.SaveBlueprintAsync(
            data.OpeningSlug,
            new(
                1,
                1,
                standalone.Content with
                {
                    Name = "Opening-specific PM",
                },
                adopted.Version,
                standalone.Opening.SourceVersion
            ),
            Token
        );
        customized = await plans.SaveBlueprintAsync(
            data.OpeningSlug,
            new(
                1,
                0,
                standalone.Content,
                customized.Version,
                standalone.Opening.SourceVersion,
                KitQuestions: [new("tech", data.Item.Slug, 1)]
            ),
            Token
        );
        Assert.Equal(
            1,
            Assert.Single(customized.Template.Stages[1].Interviews[0].KitQuestions!).Revision
        );
        Assert.Equal(template.Id, customized.Template.Id);
        Assert.Equal(
            "Opening-specific PM",
            customized.Template.Stages[1].Interviews[1].Blueprint.Name
        );
        Assert.Equal(template.Id, Assert.Single(await plans.ListAsync(Token)).Id);
        var readopted = await plans.AdoptAsync(
            data.OpeningSlug,
            new(template.Id, 1, customized.Version),
            Token
        );
        Assert.Equal(customized.Version, readopted.Version);
        Assert.Equal(
            "Opening-specific PM",
            readopted.Template.Stages[1].Interviews[1].Blueprint.Name
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            pipeline.BeginAsync(data.CaseSlug, 1, adopted.Version, Token)
        );
        var current = await pipeline.BeginAsync(data.CaseSlug, 1, customized.Version, Token);
        Assert.Equal("Applications", current.Template.Stages[0].Name);
        var queue = await scope
            .GetRequiredService<IConsiderationsService>()
            .ListAsync(new(), null, null, data.OpeningSlug, null, null, false, Token);
        Assert.Equal("Applications", Assert.Single(queue.Items).WorkflowStage);
        Assert.DoesNotContain(HiringPipelineAction.Advance, current.AvailableActions);

        var screeningReview = await screening.GetAsync(data.CaseSlug, Token);
        await screening.RecordAsync(
            data.CaseSlug,
            new(
                ScreeningOutcome.ProceedToInterview,
                "",
                screeningReview.Version,
                screeningReview.BasisVersion
            ),
            Token
        );
        current = (await pipeline.GetAsync(data.CaseSlug, Token))!;
        current = await RecordAsync(
            HiringPipelineAction.Advance,
            current,
            handoffNotes: "Ask for a concrete example of incident ownership."
        );
        Assert.Equal(1, current.StagePosition);
        Assert.Equal("Applications", Assert.Single(current.StageHandoffs).StageName);
        var revision = await plans.PublishAsync(
            new(template.Id, 1, "Engineering revised", stages),
            Token
        );
        await plans.AdoptAsync(
            data.OpeningSlug,
            new(template.Id, revision.Revision, customized.Version),
            Token
        );
        Assert.Equal(1, (await pipeline.GetAsync(data.CaseSlug, Token))!.Template.Revision);
        Assert.Equal(
            "Opening-specific PM",
            (await pipeline.GetAsync(data.CaseSlug, Token))!
                .Template
                .Stages[1]
                .Interviews[1]
                .Blueprint
                .Name
        );

        var assignments = new List<HiringAssessmentAssignment>();
        foreach (var activityKey in new[] { 11, 12 })
        {
            var draft = await prep.GetAsync(data.CaseSlug, Token, activityKey);
            var saved = await prep.SaveAsync(
                data.CaseSlug,
                new(
                    draft
                        .Sections.Select(section =>
                            section.Selection with
                            {
                                ParticipantIds = [data.PersonId],
                            }
                        )
                        .ToArray(),
                    draft.Version,
                    draft.SourceVersion
                ),
                Token,
                activityKey
            );
            if (activityKey == 11)
            {
                var kit = Assert.Single(draft.KitQuestions);
                Assert.Equal(data.Item.Slug, kit.Slug);
                Assert.Contains(data.PersonId, kit.EligiblePersonIds);
                Assert.True(saved.MissingRequiredLibraryQuestion);
                await Assert.ThrowsAsync<HiringValidationException>(() =>
                    sessions.StartAsync(
                        data.CaseSlug,
                        new(saved.Version, saved.SourceVersion, "", activityKey),
                        Token
                    )
                );
                saved = await prep.SaveAsync(
                    data.CaseSlug,
                    new(
                        saved
                            .Sections.Select(section =>
                                section.Section.Key == "tech"
                                    ? section.Selection with
                                    {
                                        Materials = [new(data.Item.Slug, 1, data.PersonId)],
                                    }
                                    : section.Selection
                            )
                            .ToArray(),
                        saved.Version,
                        saved.SourceVersion
                    ),
                    Token,
                    activityKey
                );
                Assert.False(saved.MissingRequiredLibraryQuestion);
            }

            var session = await sessions.StartAsync(
                data.CaseSlug,
                new(saved.Version, saved.SourceVersion, "", activityKey),
                Token
            );
            Assert.Equal(
                "Ask for a concrete example of incident ownership.",
                Assert.Single(session.StageHandoffs).Notes
            );
            assignments.Add(new(activityKey - 11, session.Slug, [data.Owner]));
            var report = await reports.GetAsync(session.Slug, Token);
            report = await reports.SaveAsync(
                session.Slug,
                new(
                    report.Version,
                    report.SourceVersion,
                    report.Content with
                    {
                        Summary = $"Published evidence for activity {activityKey}",
                    },
                    "Private decision notes",
                    report.Sources,
                    InterviewOverallRating.Yes
                ),
                Token
            );
            if (activityKey == 12)
                continue;

            await publications.CompleteAsync(
                session.Slug,
                new(report.Version, report.SourceVersion),
                Token
            );
        }

        current = (await pipeline.GetAsync(data.CaseSlug, Token))!;
        Assert.Equal(
            assignments.Select(item => item.SessionSlug),
            current.Assessments.Select(item => item.SessionSlug)
        );
        current = await pipeline.AssignAsync(
            data.CaseSlug,
            new(current.Version, [data.Owner], assignments, "Assign the approver"),
            Token
        );
        Assert.False(current.ReportsReady);
        Assert.DoesNotContain(HiringPipelineAction.Approve, current.AvailableActions);
        Assert.NotNull(current.Reports.Single());
        Assert.Equal(
            InterviewPeerReportAvailability.AwaitingRequiredAssessments,
            (
                await publishedReports.ListAsync(assignments[0].SessionSlug, new(), Token)
            ).PeerAvailability
        );
        var pm = await reports.GetAsync(assignments[1].SessionSlug, Token);
        await publications.CompleteAsync(
            assignments[1].SessionSlug,
            new(pm.Version, pm.SourceVersion),
            Token
        );
        current = (await pipeline.GetAsync(data.CaseSlug, Token))!;
        Assert.True(current.ReportsReady);
        Assert.Equal(
            InterviewPeerReportAvailability.Available,
            (
                await publishedReports.ListAsync(assignments[0].SessionSlug, new(), Token)
            ).PeerAvailability
        );
        Assert.DoesNotContain(HiringPipelineAction.Advance, current.AvailableActions);
        current = await RecordAsync(HiringPipelineAction.Approve, current);
        var previouslyApproved = current;
        current = await RecordAsync(HiringPipelineAction.Advance, current);
        Assert.Equal(2, current.StagePosition);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            RecordAsync(HiringPipelineAction.Advance, previouslyApproved)
        );
        Assert.Null(await handoffs.GetAsync(data.CaseSlug, Token));
        current = await RecordAsync(HiringPipelineAction.SendOffer, current);
        Assert.DoesNotContain(HiringPipelineAction.ConfirmHire, current.AvailableActions);
        current = await RecordAsync(HiringPipelineAction.AcceptOffer, current);
        var start = new DateOnly(2027, 1, 11);
        current = await RecordAsync(HiringPipelineAction.ConfirmHire, current, start);
        var confirmed = (await handoffs.GetAsync(data.CaseSlug, Token))!;
        Assert.Equal(start, confirmed.StartOn);
        Assert.Null(confirmed.EmploymentPeriodId);
        var recorded = await handoffs.ApplyAsync(
            data.CaseSlug,
            new(confirmed.Version, null),
            Token
        );
        Assert.NotNull(recorded.EmploymentPeriodId);
        Assert.NotNull(recorded.PersonSlug);
        Assert.Equal(
            recorded,
            await handoffs.ApplyAsync(data.CaseSlug, new(confirmed.Version, null), Token)
        );
        Assert.Equal(recorded, await handoffs.GetAsync(data.CaseSlug, Token));

        foreach (
            var permission in new[]
            {
                PersonnelPermissions.AssignHr,
                ProbationPermissions.MaintainPresets,
                ProbationPermissions.Prepare,
            }
        )
            await permissions.ChangeAsync(data.Owner, new(permission, true, 0), Token);

        var people = scope.GetRequiredService<IPeople>();
        var person = await people.GetAsync(recorded.PersonSlug, Token);
        await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(data.Owner, true, person.Version),
            Token
        );
        var probation = scope.GetRequiredService<IProbations>();
        var preset = await probation.CreatePresetAsync(
            new(
                "Engineering probation",
                90,
                new(
                    "Practice release recovery",
                    [new("First-month check-in", 30)],
                    new(
                        14,
                        0,
                        ProbationReviewScope.ManualFull,
                        null,
                        null,
                        [
                            new("Self-assessment", ProbationStageRole.Employee),
                            new("Mentor assessment", ProbationStageRole.Mentor),
                        ]
                    )
                )
            ),
            Token
        );
        var eligibility = new ApplyProbationPreset(
            person.Slug,
            preset.Id,
            preset.Version,
            start,
            null
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            probation.ApplyPresetAsync(eligibility, Token)
        );
        eligibility = eligibility with { EmploymentPeriodId = recorded.EmploymentPeriodId };
        var probationCase = await probation.ApplyPresetAsync(eligibility, Token);
        Assert.Equal(start, probationCase.Case.StartOn);
        Assert.Equal(
            probationCase.Case.Id,
            (await probation.ApplyPresetAsync(eligibility, Token)).Case.Id
        );

        current = (await pipeline.GetAsync(data.CaseSlug, Token))!;
        await pipeline.RecordAsync(
            data.CaseSlug,
            new(
                current.Version,
                HiringPipelineAction.Withdraw,
                "Candidate changed their plans.",
                null,
                null,
                null
            ),
            Token
        );
        var withdrawn = (await handoffs.GetAsync(data.CaseSlug, Token))!;
        Assert.True(withdrawn.SourceWithdrawn);
        Assert.Equal(recorded.EmploymentPeriodId, withdrawn.EmploymentPeriodId);
        var intake = await handoffs.ListAsync(new PageRequest(0, 1), Token);
        var withdrawal = Assert.Single(intake.Items);
        Assert.Equal(data.CaseSlug, withdrawal.ConsiderationSlug);
        Assert.True(withdrawal.EmploymentRecorded);
        Assert.True(withdrawal.SourceWithdrawn);
        Assert.Equal(1, intake.TotalCount);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            handoffs.ApplyAsync(data.CaseSlug, new(confirmed.Version, null), Token)
        );
        Assert.Equal(
            ProbationState.Active,
            (await probation.GetAsync(probationCase.Case.Id, Token)).Case.State
        );

        var other = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var foreign = fixture.Services(other.Owner, other.Organization);
        Assert.DoesNotContain(
            await foreign.GetRequiredService<IHiringWorkflowPlans>().ListAsync(Token),
            item => item.Id == template.Id
        );

        Task<HiringPipelineDetail> RecordAsync(
            HiringPipelineAction action,
            HiringPipelineDetail observed,
            DateOnly? date = null,
            string? handoffNotes = null
        ) =>
            pipeline.RecordAsync(
                data.CaseSlug,
                new(
                    observed.Version,
                    action,
                    "",
                    observed.EvidenceVersion,
                    date,
                    null,
                    handoffNotes
                ),
                Token
            );
    }

    [Fact]
    public async Task HiringWorkflow_PeerReportAndApproverRevocation_RequiresCurrentAssignmentAndAuthority()
    {
        var workspace = await new InterviewSessionTests(fixture).PrepareAsync();
        var data = workspace.Data;
        await using var recruiter = fixture.Services(data.Owner, data.Organization);
        await using var assessor = fixture.Services(workspace.Interviewer, data.Organization);
        var permissions = recruiter.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(
            data.Owner,
            new(ConsiderationPermissions.Decide, true, 0),
            Token
        );
        foreach (
            var permission in new[]
            {
                CandidatePermissions.View,
                OpeningPermissions.View,
                ConsiderationPermissions.View,
            }
        )
            await permissions.ChangeAsync(workspace.Interviewer, new(permission, true, 0), Token);

        var grant = await permissions.ChangeAsync(
            workspace.Interviewer,
            new(ConsiderationPermissions.Decide, true, 0),
            Token
        );
        var plans = recruiter.GetRequiredService<IHiringWorkflowPlans>();
        var pipeline = recruiter.GetRequiredService<IHiringPipeline>();
        var assignedPipeline = assessor.GetRequiredService<IHiringPipeline>();
        var screening = recruiter.GetRequiredService<IScreeningDecisions>();
        var blueprints = recruiter.GetRequiredService<IOpeningBlueprintService>();
        var source = await blueprints.GetAsync(data.OpeningSlug, Token);
        var template = await plans.PublishAsync(
            new(
                null,
                0,
                "Panel",
                [
                    new("Applications", HiringStageKind.ApplicationReview, [], []),
                    new(
                        "Panel assessment",
                        HiringStageKind.Assessment,
                        ["Progression approver"],
                        [new("Panel", source.Content, RequiredAssessorCount: 2)]
                    ),
                    new("Offer", HiringStageKind.Offer, [], []),
                ]
            ),
            Token
        );
        var adopted = await plans.AdoptAsync(data.OpeningSlug, new(template.Id, 1, 0), Token);
        var current = await pipeline.BeginAsync(data.CaseSlug, 1, adopted.Version, Token);
        await using (var unassigned = fixture.Services(workspace.Interviewer, data.Organization))
            await Assert.ThrowsAsync<ConsiderationNotFoundException>(() =>
                unassigned.GetRequiredService<IHiringPipeline>().GetAsync(data.CaseSlug, Token)
            );

        var initial = await screening.GetAsync(data.CaseSlug, Token);
        await screening.RecordAsync(
            data.CaseSlug,
            new(ScreeningOutcome.ProceedToInterview, "", initial.Version, initial.BasisVersion),
            Token
        );
        current = (await pipeline.GetAsync(data.CaseSlug, Token))!;
        current = await pipeline.RecordAsync(
            data.CaseSlug,
            new(
                current.Version,
                HiringPipelineAction.Advance,
                "",
                current.EvidenceVersion,
                null,
                null,
                "Check candidate availability."
            ),
            Token
        );
        var prep = recruiter.GetRequiredService<IInterviewPreparationService>();
        var draft = await prep.GetAsync(data.CaseSlug, Token, 11);
        var saved = await prep.SaveAsync(
            data.CaseSlug,
            new(
                draft
                    .Sections.Select(section =>
                        section.Selection with
                        {
                            ParticipantIds = [data.PersonId, workspace.PersonId],
                        }
                    )
                    .ToArray(),
                draft.Version,
                draft.SourceVersion
            ),
            Token,
            11
        );
        var sessions = recruiter.GetRequiredService<IInterviewSessions>();
        var session = await sessions.StartAsync(
            data.CaseSlug,
            new(saved.Version, saved.SourceVersion, "", 11),
            Token
        );
        var repeated = await sessions.StartAsync(
            data.CaseSlug,
            new(saved.Version, saved.SourceVersion, "", 11),
            Token
        );
        Assert.Equal(session.Slug, repeated.Slug);
        current = (await pipeline.GetAsync(data.CaseSlug, Token))!;
        Assert.Equal(session.Slug, Assert.Single(current.Assessments).SessionSlug);
        var sharedSessions = assessor.GetRequiredService<IInterviewSessions>();
        var assignedNotice = Assert.Single(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(
                assessor,
                "hiring.interview",
                Token
            )
        );
        Assert.Equal("hiring.interview-assigned", assignedNotice.Key.Kind);
        Assert.Equal($"/interviews/{session.Slug}", assignedNotice.Path);
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            pipeline.AssignAsync(
                data.CaseSlug,
                new(
                    current.Version,
                    [workspace.Interviewer],
                    [new(0, session.Slug, [data.Owner])],
                    ""
                ),
                Token
            )
        );

        await pipeline.AssignAsync(
            data.CaseSlug,
            new(
                current.Version,
                [workspace.Interviewer],
                [new(0, session.Slug, [data.Owner, workspace.Interviewer])],
                "Add progression approver"
            ),
            Token
        );

        Assert.Equal(
            "Check candidate availability.",
            Assert.Single((await sharedSessions.GetAsync(session.Slug, Token)).StageHandoffs).Notes
        );

        var first = await PublishAsync(recruiter, "Visible panel result");
        var publicReports = assessor.GetRequiredService<IInterviewPublishedReports>();
        Assert.Empty((await publicReports.ListAsync(session.Slug, new(), Token)).Items);
        await Assert.ThrowsAsync<InterviewReportCompletionNotFoundException>(() =>
            publicReports.GetAsync(session.Slug, first, Token)
        );
        var prior = (await assignedPipeline.GetAsync(data.CaseSlug, Token))!;
        Assert.Empty(prior.Reports);
        Assert.DoesNotContain(HiringPipelineAction.Approve, prior.AvailableActions);

        await PublishAsync(assessor, "Independent panel result");
        var ready = (await assignedPipeline.GetAsync(data.CaseSlug, Token))!;
        Assert.Empty(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(
                assessor,
                "hiring.interview",
                Token
            )
        );
        var decisionNotice = Assert.Single(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(
                assessor,
                "hiring.decision-requested",
                Token
            )
        );
        Assert.Equal($"/considerations/{data.CaseSlug}?tab=pipeline", decisionNotice.Path);
        Assert.Equal(2, ready.Reports.Count);
        var visibleFinding = Assert.Single(
            ready.Reports.Single(x => x.PublicationId == first).Findings
        );
        Assert.Equal("The candidate described idempotent retries.", visibleFinding.Evidence);
        Assert.DoesNotContain(
            "Confidential impression",
            System.Text.Json.JsonSerializer.Serialize(ready)
        );
        var disclosed = await publicReports.GetAsync(session.Slug, first, Token);
        Assert.Equal("Visible panel result", disclosed.Content.Summary);
        Assert.DoesNotContain(
            "Confidential impression",
            System.Text.Json.JsonSerializer.Serialize(disclosed)
        );

        await permissions.ChangeAsync(
            workspace.Interviewer,
            new(ConsiderationPermissions.Decide, false, grant.Version),
            Token
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            assignedPipeline.RecordAsync(
                data.CaseSlug,
                new(
                    ready.Version,
                    HiringPipelineAction.Approve,
                    "",
                    ready.EvidenceVersion,
                    null,
                    null
                ),
                Token
            )
        );
        Assert.DoesNotContain(
            HiringPipelineAction.Advance,
            (await pipeline.GetAsync(data.CaseSlug, Token))!.AvailableActions
        );

        async Task<Guid> PublishAsync(IServiceProvider scope, string summary)
        {
            var reports = scope.GetRequiredService<IInterviewReports>();
            var report = await reports.GetAsync(session.Slug, Token);
            report = await reports.SaveAsync(
                session.Slug,
                new(
                    report.Version,
                    report.SourceVersion,
                    report.Content with
                    {
                        Summary = summary,
                        Findings = report
                            .Content.Findings.Select(finding =>
                                finding with
                                {
                                    Evidence = "The candidate described idempotent retries.",
                                }
                            )
                            .ToArray(),
                    },
                    "Confidential impression",
                    report.Sources,
                    InterviewOverallRating.Yes
                ),
                Token
            );
            var publication = await scope
                .GetRequiredService<IInterviewReportCompletions>()
                .CompleteAsync(session.Slug, new(report.Version, report.SourceVersion), Token);
            return publication.LatestCompletion!.Id;
        }
    }

    [Fact]
    public async Task HiringPipelineAccess_PastApproverAfterAdvance_ReadsPipelineWithoutConsiderationListing()
    {
        var stage = await PrepareApprovalStageAsync();
        var data = stage.Workspace.Data;
        await using var recruiter = fixture.Services(data.Owner, data.Organization);
        var pipeline = recruiter.GetRequiredService<IHiringPipeline>();
        await using (var approver = ApproverServices())
        {
            var approverPipeline = approver.GetRequiredService<IHiringPipeline>();
            var assigned = (await approverPipeline.GetAsync(data.CaseSlug, Token))!;
            Assert.Contains(HiringPipelineAction.Approve, assigned.AvailableActions);
            Assert.Equal([data.CaseSlug], await ListConsiderationSlugsAsync(approver));

            await approverPipeline.RecordAsync(
                data.CaseSlug,
                new(
                    assigned.Version,
                    HiringPipelineAction.Approve,
                    "",
                    assigned.EvidenceVersion,
                    null,
                    null
                ),
                Token
            );
        }

        var approved = (await pipeline.GetAsync(data.CaseSlug, Token))!;
        await pipeline.RecordAsync(
            data.CaseSlug,
            new(
                approved.Version,
                HiringPipelineAction.Advance,
                "",
                approved.EvidenceVersion,
                null,
                null
            ),
            Token
        );

        await using (var pastApprover = ApproverServices())
        {
            var past = (
                await pastApprover
                    .GetRequiredService<IHiringPipeline>()
                    .GetAsync(data.CaseSlug, Token)
            )!;
            Assert.Equal(2, past.StagePosition);
            Assert.Empty(past.AssignedApprovers);
            Assert.DoesNotContain(HiringPipelineAction.Approve, past.AvailableActions);
            Assert.DoesNotContain(HiringPipelineAction.Clarify, past.AvailableActions);
            Assert.Empty(await ListConsiderationSlugsAsync(pastApprover));
            Assert.Empty(await ListConsiderationSlugsAsync(pastApprover, state: "all"));
            Assert.Empty(
                await ListConsiderationSlugsAsync(pastApprover, search: "Synthetic", state: "all")
            );
            Assert.Empty(
                await ListConsiderationSlugsAsync(pastApprover, openingSlug: data.OpeningSlug)
            );
            Assert.Empty(
                await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(
                    pastApprover,
                    "hiring.",
                    Token
                )
            );
        }

        var completions = recruiter.GetRequiredService<IInterviewReportCompletions>();
        var report = await recruiter
            .GetRequiredService<IInterviewReports>()
            .GetAsync(stage.SessionSlug, Token);
        var revision = await completions.StartRevisionAsync(
            stage.SessionSlug,
            new(report.Version),
            Token
        );
        await completions.CompleteAsync(
            stage.SessionSlug,
            new(revision.Version, revision.SourceVersion),
            Token
        );

        await using var reviewer = ApproverServices();
        var reviewing = (
            await reviewer.GetRequiredService<IHiringPipeline>().GetAsync(data.CaseSlug, Token)
        )!;
        Assert.True(reviewing.CorrectionPending);
        Assert.Contains(HiringPipelineAction.KeepPriorDecision, reviewing.AvailableActions);
        Assert.DoesNotContain(HiringPipelineAction.Approve, reviewing.AvailableActions);
        var notice = Assert.Single(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(reviewer, "hiring.", Token)
        );
        Assert.Equal("hiring.correction-review", notice.Key.Kind);
        Assert.Equal($"/considerations/{data.CaseSlug}?tab=pipeline", notice.Path);
        Assert.Empty(await ListConsiderationSlugsAsync(reviewer, state: "all"));

        // Each read uses a new scope so tracked pipeline rows cannot hide committed changes.
        ServiceProvider ApproverServices() =>
            fixture.Services(stage.Workspace.Interviewer, data.Organization);
    }

    [Theory]
    [InlineData(HiringPipelineAction.KeepPriorDecision)]
    [InlineData(HiringPipelineAction.DeclineAfterCorrection)]
    public async Task HiringPipelineCorrection_SupersedingPublicationAfterReview_RejectsStaleResolution(
        HiringPipelineAction action
    )
    {
        var stage = await PrepareApprovalStageAsync();
        var data = stage.Workspace.Data;
        await using (var approver = ApproverServices())
        {
            var approverPipeline = approver.GetRequiredService<IHiringPipeline>();
            var assigned = (await approverPipeline.GetAsync(data.CaseSlug, Token))!;
            await approverPipeline.RecordAsync(
                data.CaseSlug,
                new(
                    assigned.Version,
                    HiringPipelineAction.Approve,
                    "",
                    assigned.EvidenceVersion,
                    null,
                    null
                ),
                Token
            );
        }

        await using (var recruiter = fixture.Services(data.Owner, data.Organization))
        {
            var pipeline = recruiter.GetRequiredService<IHiringPipeline>();
            var approved = (await pipeline.GetAsync(data.CaseSlug, Token))!;
            await pipeline.RecordAsync(
                data.CaseSlug,
                new(
                    approved.Version,
                    HiringPipelineAction.Advance,
                    "",
                    approved.EvidenceVersion,
                    null,
                    null
                ),
                Token
            );
        }

        await ReviseAsync();
        HiringPipelineDetail reviewed;
        await using (var reviewer = ApproverServices())
            reviewed = (
                await reviewer.GetRequiredService<IHiringPipeline>().GetAsync(data.CaseSlug, Token)
            )!;
        Assert.True(reviewed.CorrectionPending);
        Assert.Contains(action, reviewed.AvailableActions);

        // The report author publishes again after the reviewer loaded the correction.
        var latest = await ReviseAsync();
        var transitions = await CountTransitionsAsync();
        await using (var reviewer = ApproverServices())
            await Assert.ThrowsAsync<HiringConflictException>(() =>
                reviewer
                    .GetRequiredService<IHiringPipeline>()
                    .RecordAsync(
                        data.CaseSlug,
                        new(
                            reviewed.Version,
                            action,
                            "Reviewed the earlier correction.",
                            reviewed.EvidenceVersion,
                            null,
                            null
                        ),
                        Token
                    )
            );

        HiringPipelineDetail current;
        await using (var reviewer = ApproverServices())
            current = (
                await reviewer.GetRequiredService<IHiringPipeline>().GetAsync(data.CaseSlug, Token)
            )!;
        Assert.Equal(reviewed.Version, current.Version);
        Assert.Equal(HiringPipelineState.Active, current.State);
        Assert.True(current.CorrectionPending);
        Assert.NotEqual(reviewed.EvidenceVersion, current.EvidenceVersion);
        Assert.Equal(transitions, await CountTransitionsAsync());

        await using (var reviewer = ApproverServices())
        {
            var resolved = await reviewer
                .GetRequiredService<IHiringPipeline>()
                .RecordAsync(
                    data.CaseSlug,
                    new(
                        current.Version,
                        action,
                        "Reviewed the latest correction.",
                        current.EvidenceVersion,
                        null,
                        null
                    ),
                    Token
                );
            Assert.False(resolved.CorrectionPending);
            Assert.Equal(
                action == HiringPipelineAction.DeclineAfterCorrection
                    ? HiringPipelineState.Declined
                    : HiringPipelineState.Active,
                resolved.State
            );
        }

        Assert.Equal(
            (transitions.Decisions + 1, transitions.Audits + 1),
            await CountTransitionsAsync()
        );
        var (recordedAction, evidenceVersion, evidenceIds) = await ReadLatestDecisionAsync();
        Assert.Equal((int)action, recordedAction);
        Assert.Equal(current.EvidenceVersion, evidenceVersion);
        Assert.Equal([latest], evidenceIds);

        // Each read uses a new scope so tracked pipeline rows cannot hide committed changes.
        ServiceProvider ApproverServices() =>
            fixture.Services(stage.Workspace.Interviewer, data.Organization);

        async Task<Guid> ReviseAsync()
        {
            await using var publisher = fixture.Services(data.Owner, data.Organization);
            var completions = publisher.GetRequiredService<IInterviewReportCompletions>();
            var report = await publisher
                .GetRequiredService<IInterviewReports>()
                .GetAsync(stage.SessionSlug, Token);
            var revision = await completions.StartRevisionAsync(
                stage.SessionSlug,
                new(report.Version),
                Token
            );
            var completed = await completions.CompleteAsync(
                stage.SessionSlug,
                new(revision.Version, revision.SourceVersion),
                Token
            );
            return completed.LatestCompletion!.Id;
        }

        async Task<(int Decisions, int Audits)> CountTransitionsAsync()
        {
            await using var connection = new Npgsql.NpgsqlConnection(fixture.SetupConnectionString);
            await connection.OpenAsync(Token);
            await using var command = new Npgsql.NpgsqlCommand(
                "SELECT count(*) FROM hiring.pipeline_decisions WHERE \"OrganizationId\" = @org",
                connection
            );
            command.Parameters.AddWithValue("org", data.Organization);
            var decisions = (int)(long)(await command.ExecuteScalarAsync(Token))!;
            await using var scope = fixture.Services(data.Owner, data.Organization);
            var audits = await scope
                .GetRequiredService<HiringDbContext>()
                .Set<AuditRecord>()
                .AsNoTracking()
                .CountAsync(
                    row =>
                        row.TenantKey == data.Organization.ToString("D")
                        && row.Action == "consideration.workflow-transitioned",
                    Token
                );
            return (decisions, audits);
        }

        async Task<(
            int Action,
            string EvidenceVersion,
            Guid[] EvidenceIds
        )> ReadLatestDecisionAsync()
        {
            await using var connection = new Npgsql.NpgsqlConnection(fixture.SetupConnectionString);
            await connection.OpenAsync(Token);
            await using var command = new Npgsql.NpgsqlCommand(
                "SELECT \"Action\", \"EvidenceVersion\", \"EvidenceIds\" FROM hiring.pipeline_decisions WHERE \"OrganizationId\" = @org ORDER BY \"Version\" DESC LIMIT 1",
                connection
            );
            command.Parameters.AddWithValue("org", data.Organization);
            await using var reader = await command.ExecuteReaderAsync(Token);
            Assert.True(await reader.ReadAsync(Token));
            return (reader.GetInt32(0), reader.GetString(1), reader.GetFieldValue<Guid[]>(2));
        }
    }

    [Fact]
    public async Task HiringPipelineAccess_ReassignedApproverWithoutDecision_LosesPipelineAndListing()
    {
        var stage = await PrepareApprovalStageAsync();
        var data = stage.Workspace.Data;
        await using var recruiter = fixture.Services(data.Owner, data.Organization);
        await using var approver = fixture.Services(stage.Workspace.Interviewer, data.Organization);
        var pipeline = recruiter.GetRequiredService<IHiringPipeline>();

        Assert.NotNull(
            await approver.GetRequiredService<IHiringPipeline>().GetAsync(data.CaseSlug, Token)
        );
        Assert.Equal([data.CaseSlug], await ListConsiderationSlugsAsync(approver));
        Assert.Single(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(
                approver,
                "hiring.decision-requested",
                Token
            )
        );

        var current = (await pipeline.GetAsync(data.CaseSlug, Token))!;
        await pipeline.AssignAsync(
            data.CaseSlug,
            new(
                current.Version,
                [data.Owner],
                [new(0, stage.SessionSlug, [data.Owner])],
                "Replace the approver"
            ),
            Token
        );

        await using var replaced = fixture.Services(stage.Workspace.Interviewer, data.Organization);
        await Assert.ThrowsAsync<ConsiderationNotFoundException>(() =>
            replaced.GetRequiredService<IHiringPipeline>().GetAsync(data.CaseSlug, Token)
        );
        Assert.Empty(await ListConsiderationSlugsAsync(replaced, state: "all"));
        Assert.Empty(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(replaced, "hiring.", Token)
        );
    }

    [Fact]
    public async Task HiringPipelineAccess_CoordinatorLosingViewAll_KeepsApplicationReviewAndNotice()
    {
        var workspace = await new InterviewSessionTests(fixture).PrepareAsync();
        var data = workspace.Data;
        await using var owner = fixture.Services(data.Owner, data.Organization);
        var permissions = owner.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(
            data.Owner,
            new(ConsiderationPermissions.Decide, true, 0),
            Token
        );
        foreach (
            var permission in new[]
            {
                CandidatePermissions.View,
                OpeningPermissions.View,
                ConsiderationPermissions.View,
                ConsiderationPermissions.Maintain,
                ConsiderationPermissions.Decide,
                HiringPermissions.View,
                OpeningTypePermissions.View,
            }
        )
            await permissions.ChangeAsync(workspace.Interviewer, new(permission, true, 0), Token);

        var viewAll = await permissions.ChangeAsync(
            workspace.Interviewer,
            new(ConsiderationPermissions.ViewAll, true, 0),
            Token
        );
        var plans = owner.GetRequiredService<IHiringWorkflowPlans>();
        var source = await owner
            .GetRequiredService<IOpeningBlueprintService>()
            .GetAsync(data.OpeningSlug, Token);
        var template = await plans.PublishAsync(
            new(
                null,
                0,
                "Coordinator access",
                [
                    new("Applications", HiringStageKind.ApplicationReview, [], []),
                    new(
                        "Interview",
                        HiringStageKind.Assessment,
                        [],
                        [new("Panel", source.Content)]
                    ),
                    new("Offer", HiringStageKind.Offer, [], []),
                ]
            ),
            Token
        );
        var adopted = await plans.AdoptAsync(data.OpeningSlug, new(template.Id, 1, 0), Token);

        // The coordinator starts the workflow on another person's consideration through view-all.
        await using (var coordinator = fixture.Services(workspace.Interviewer, data.Organization))
            await coordinator
                .GetRequiredService<IHiringPipeline>()
                .BeginAsync(data.CaseSlug, 1, adopted.Version, Token);

        var screening = owner.GetRequiredService<IScreeningDecisions>();
        var initial = await screening.GetAsync(data.CaseSlug, Token);
        await screening.RecordAsync(
            data.CaseSlug,
            new(ScreeningOutcome.ProceedToInterview, "", initial.Version, initial.BasisVersion),
            Token
        );

        await using (var before = fixture.Services(workspace.Interviewer, data.Organization))
        {
            var ready = (
                await before.GetRequiredService<IHiringPipeline>().GetAsync(data.CaseSlug, Token)
            )!;
            Assert.Contains(HiringPipelineAction.Advance, ready.AvailableActions);
            Assert.Single(
                await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(
                    before,
                    "hiring.decision-ready",
                    Token
                )
            );
        }

        await permissions.ChangeAsync(
            workspace.Interviewer,
            new(ConsiderationPermissions.ViewAll, false, viewAll.Version),
            Token
        );

        await using var after = fixture.Services(workspace.Interviewer, data.Organization);
        Assert.Equal([data.CaseSlug], await ListConsiderationSlugsAsync(after));
        var detail = (
            await after.GetRequiredService<IHiringPipeline>().GetAsync(data.CaseSlug, Token)
        )!;
        Assert.Equal(workspace.Interviewer, detail.CoordinatorId);
        Assert.Contains(HiringPipelineAction.Advance, detail.AvailableActions);
        var notice = Assert.Single(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(
                after,
                "hiring.decision-ready",
                Token
            )
        );
        Assert.Equal($"/considerations/{data.CaseSlug}?tab=pipeline", notice.Path);

        // Only the pipeline's internal screening basis is admitted; the direct reads stay owner-scoped.
        await Assert.ThrowsAsync<ConsiderationNotFoundException>(() =>
            after.GetRequiredService<IScreeningDecisions>().GetAsync(data.CaseSlug, Token)
        );
        await Assert.ThrowsAsync<ConsiderationNotFoundException>(() =>
            after.GetRequiredService<IConsiderationsService>().GetAsync(data.CaseSlug, Token)
        );
    }

    [Theory]
    [InlineData(HiringPipelineAction.Decline, HiringPipelineState.Declined)]
    [InlineData(HiringPipelineAction.Withdraw, HiringPipelineState.Withdrawn)]
    public async Task HiringNotices_ClosedCoordinatedConsideration_SkipsPipelineProjection(
        HiringPipelineAction closing,
        HiringPipelineState closedState
    )
    {
        var data = await new InterviewPreparationTests(fixture).PrepareAsync();
        var pipelinePath = $"/considerations/{data.CaseSlug}?tab=pipeline";
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            await scope
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(data.Owner, new(ConsiderationPermissions.Decide, true, 0), Token);
            var plans = scope.GetRequiredService<IHiringWorkflowPlans>();
            var screening = scope.GetRequiredService<IScreeningDecisions>();
            var source = await scope
                .GetRequiredService<IOpeningBlueprintService>()
                .GetAsync(data.OpeningSlug, Token);
            var template = await plans.PublishAsync(
                new(
                    null,
                    0,
                    "Closure",
                    [
                        new("Applications", HiringStageKind.ApplicationReview, [], []),
                        new(
                            "Interview",
                            HiringStageKind.Assessment,
                            [],
                            [new("Panel", source.Content)]
                        ),
                        new("Offer", HiringStageKind.Offer, [], []),
                    ]
                ),
                Token
            );
            var adopted = await plans.AdoptAsync(data.OpeningSlug, new(template.Id, 1, 0), Token);
            await scope
                .GetRequiredService<IHiringPipeline>()
                .BeginAsync(data.CaseSlug, 1, adopted.Version, Token);

            var initial = await screening.GetAsync(data.CaseSlug, Token);
            await screening.RecordAsync(
                data.CaseSlug,
                new(ScreeningOutcome.ProceedToInterview, "", initial.Version, initial.BasisVersion),
                Token
            );
        }

        var open = await ListObservedNoticesAsync();
        var readyNotice = Assert.Single(open.Notices, notice => notice.Path == pipelinePath);
        Assert.Equal("hiring.decision-ready", readyNotice.Key.Kind);
        // The open case proves the recorder sees the pipeline's slug-bound consideration read.
        Assert.Contains(data.CaseSlug, open.Parameters);

        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var pipeline = scope.GetRequiredService<IHiringPipeline>();
            var current = (await pipeline.GetAsync(data.CaseSlug, Token))!;
            var closed = await pipeline.RecordAsync(
                data.CaseSlug,
                new(
                    current.Version,
                    closing,
                    "The candidate is not progressing.",
                    null,
                    null,
                    null
                ),
                Token
            );
            Assert.Equal(closedState, closed.State);
        }

        var after = await ListObservedNoticesAsync();
        Assert.DoesNotContain(after.Notices, notice => notice.Path == pipelinePath);
        Assert.DoesNotContain(data.CaseSlug, after.Parameters);

        async Task<(
            IReadOnlyList<WorkflowNotice> Notices,
            string[] Parameters
        )> ListObservedNoticesAsync()
        {
            var recorder = new StringParameterRecorder();
            await using var observed = fixture.Services(
                data.Owner,
                data.Organization,
                configureServices: services =>
                    services.AddDbContext<HiringDbContext>(options =>
                        options.AddInterceptors(recorder)
                    )
            );
            var notices = await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(
                observed,
                "hiring.",
                Token
            );
            return (notices, recorder.Values);
        }
    }

    [Fact]
    public async Task Unit_HiredPipelineNotices_ProjectOnlyPendingCorrections()
    {
        var data = await new InterviewPreparationTests(fixture).PrepareAsync();
        var sessionSlug = await ConfirmHireAsync(data);
        var path = $"/considerations/{data.CaseSlug}?tab=pipeline";

        await AssertNoPipelineProjectionAsync();

        await using var scope = fixture.Services(data.Owner, data.Organization);
        await using var account = fixture.Services(data.Owner, null);
        var audience = account.GetRequiredService<INotificationAudience>();
        await audience.RecordVerifiedEmailAsync(data.Owner, $"{data.Owner:N}@example.test", Token);
        var target = await audience.FindEmailTargetAsync(data.Organization, data.Owner, Token);
        Assert.NotNull(target);
        var cutoff = target.EmailSince.AddTicks(
            -(target.EmailSince.UtcTicks % TimeSpan.TicksPerSecond)
        );
        await ReviseAsync(cutoff.AddMinutes(-1));
        var staleNotice = Assert.Single((await ReadNoticesAsync()).Notices, notice =>
            notice.Path == path
        );
        Assert.Equal(cutoff.AddMinutes(-1), staleNotice.ActivityAt);
        Assert.False(target.Covers(staleNotice.ActivityAt));
        var publishedAt = cutoff.AddMinutes(1);
        await ReviseAsync(publishedAt);

        var (pending, queried) = await ReadNoticesAsync();
        var notice = Assert.Single(pending, notice => notice.Path == path);
        Assert.Equal("hiring.correction-review", notice.Key.Kind);
        Assert.Equal(publishedAt, notice.ActivityAt);
        Assert.True(target.Covers(notice.ActivityAt));
        Assert.NotEqual(staleNotice.Key, notice.Key);
        Assert.Contains(data.CaseSlug, queried);

        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        var decide = Assert.Single(
            (await permissions.GetAdministrationAsync(Token)).Grants,
            grant =>
                grant.UserId == data.Owner && grant.Permission == ConsiderationPermissions.Decide
        );
        var revoked = await permissions.ChangeAsync(
            data.Owner,
            new(ConsiderationPermissions.Decide, false, decide.Version),
            Token
        );
        var pipeline = scope.GetRequiredService<IHiringPipeline>();
        Assert.NotNull(await pipeline.GetAsync(data.CaseSlug, Token));
        await AssertNoPipelineProjectionAsync();
        await permissions.ChangeAsync(
            data.Owner,
            new(ConsiderationPermissions.Decide, true, revoked.Version),
            Token
        );

        var current = (await pipeline.GetAsync(data.CaseSlug, Token))!;
        await pipeline.RecordAsync(
            data.CaseSlug,
            new(
                current.Version,
                HiringPipelineAction.KeepPriorDecision,
                "Reviewed the new report.",
                current.EvidenceVersion,
                null,
                null
            ),
            Token
        );
        await AssertNoPipelineProjectionAsync();

        async Task ReviseAsync(DateTimeOffset completedAt)
        {
            await using var publisher = fixture.Services(
                data.Owner,
                data.Organization,
                clock: new PublicationClock(completedAt)
            );
            var completions = publisher.GetRequiredService<IInterviewReportCompletions>();
            var report = await publisher
                .GetRequiredService<IInterviewReports>()
                .GetAsync(sessionSlug, Token);
            var revision = await completions.StartRevisionAsync(
                sessionSlug,
                new(report.Version),
                Token
            );
            var completed = await completions.CompleteAsync(
                sessionSlug,
                new(revision.Version, revision.SourceVersion),
                Token
            );
            Assert.Equal(completedAt, completed.LatestCompletion!.CompletedAt);
        }

        async Task AssertNoPipelineProjectionAsync()
        {
            var (notices, values) = await ReadNoticesAsync();
            Assert.DoesNotContain(notices, notice => notice.Path == path);
            Assert.DoesNotContain(data.CaseSlug, values);
        }

        async Task<(
            IReadOnlyList<WorkflowNotice> Notices,
            IReadOnlyCollection<string> Values
        )> ReadNoticesAsync()
        {
            var recorder = new StringParameterRecorder();
            await using var observed = fixture.Services(
                data.Owner,
                data.Organization,
                configureServices: services =>
                    services.AddDbContext<HiringDbContext>(options =>
                        options.AddInterceptors(recorder)
                    )
            );
            var notices = await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(
                observed,
                "hiring.",
                Token
            );
            return (notices, recorder.Values);
        }
    }

    [Fact]
    public async Task HireEmploymentIntake_ArchivedConfirmedSources_KeepOnlyRecordedWithdrawals()
    {
        var data = await new InterviewPreparationTests(fixture).PrepareAsync();
        await ConfirmHireAsync(data);
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var handoffs = scope.GetRequiredService<IHiringEmploymentHandoffs>();
        var confirmed = (await handoffs.GetAsync(data.CaseSlug, Token))!;
        var recorded = await handoffs.ApplyAsync(
            data.CaseSlug,
            new(confirmed.Version, null),
            Token
        );

        await SetArchivedAsync(scope, data.CaseSlug, true);
        var archivedHire = await handoffs.ListAsync(new PageRequest(0, 10), Token);
        Assert.Empty(archivedHire.Items);
        Assert.Equal(0, archivedHire.TotalCount);
        Assert.Null(await handoffs.GetAsync(data.CaseSlug, Token));

        await SetArchivedAsync(scope, data.CaseSlug, false);
        await WithdrawAsync(scope, data.CaseSlug);
        await SetArchivedAsync(scope, data.CaseSlug, true);
        var intake = await handoffs.ListAsync(new PageRequest(0, 10), Token);
        var withdrawal = Assert.Single(intake.Items);
        Assert.Equal(data.CaseSlug, withdrawal.ConsiderationSlug);
        Assert.True(withdrawal.EmploymentRecorded);
        Assert.True(withdrawal.SourceWithdrawn);
        Assert.Equal(1, intake.TotalCount);
        var withdrawn = await handoffs.GetAsync(data.CaseSlug, Token);
        Assert.NotNull(withdrawn);
        Assert.True(withdrawn.SourceWithdrawn);
        Assert.Equal(recorded.EmploymentPeriodId, withdrawn.EmploymentPeriodId);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            handoffs.ApplyAsync(data.CaseSlug, new(withdrawn.Version, null), Token)
        );

        var unrecorded = await new InterviewPreparationTests(fixture).PrepareAsync();
        await ConfirmHireAsync(unrecorded);
        await using var other = fixture.Services(unrecorded.Owner, unrecorded.Organization);
        await WithdrawAsync(other, unrecorded.CaseSlug);
        await SetArchivedAsync(other, unrecorded.CaseSlug, true);
        var otherHandoffs = other.GetRequiredService<IHiringEmploymentHandoffs>();
        var hidden = await otherHandoffs.ListAsync(new PageRequest(0, 10), Token);
        Assert.Empty(hidden.Items);
        Assert.Equal(0, hidden.TotalCount);
        Assert.Null(await otherHandoffs.GetAsync(unrecorded.CaseSlug, Token));
    }

    /// <summary>Confirms the prepared consideration's hire and returns its assessment session slug.</summary>
    private async Task<string> ConfirmHireAsync(InterviewPreparationTests.Workspace data)
    {
        await using var scope = fixture.Services(data.Owner, data.Organization);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(data.Owner, new(ConsiderationPermissions.Decide, true, 0), Token);
        var plans = scope.GetRequiredService<IHiringWorkflowPlans>();
        var pipeline = scope.GetRequiredService<IHiringPipeline>();
        var screening = scope.GetRequiredService<IScreeningDecisions>();
        var source = await scope
            .GetRequiredService<IOpeningBlueprintService>()
            .GetAsync(data.OpeningSlug, Token);
        var template = await plans.PublishAsync(
            new(
                null,
                0,
                "Confirmation",
                [
                    new("Applications", HiringStageKind.ApplicationReview, [], []),
                    new(
                        "Interview",
                        HiringStageKind.Assessment,
                        [],
                        [new("Panel", source.Content)]
                    ),
                    new("Offer", HiringStageKind.Offer, [], []),
                ]
            ),
            Token
        );
        var adopted = await plans.AdoptAsync(data.OpeningSlug, new(template.Id, 1, 0), Token);
        var current = await pipeline.BeginAsync(data.CaseSlug, 1, adopted.Version, Token);
        var initial = await screening.GetAsync(data.CaseSlug, Token);
        await screening.RecordAsync(
            data.CaseSlug,
            new(ScreeningOutcome.ProceedToInterview, "", initial.Version, initial.BasisVersion),
            Token
        );
        current = await RecordAsync(HiringPipelineAction.Advance);

        var prep = scope.GetRequiredService<IInterviewPreparationService>();
        var draft = await prep.GetAsync(data.CaseSlug, Token, 11);
        var saved = await prep.SaveAsync(
            data.CaseSlug,
            new(
                draft
                    .Sections.Select(section =>
                        section.Selection with
                        {
                            ParticipantIds = [data.PersonId],
                        }
                    )
                    .ToArray(),
                draft.Version,
                draft.SourceVersion
            ),
            Token,
            11
        );
        var session = await scope
            .GetRequiredService<IInterviewSessions>()
            .StartAsync(data.CaseSlug, new(saved.Version, saved.SourceVersion, "", 11), Token);
        var reports = scope.GetRequiredService<IInterviewReports>();
        var report = await reports.GetAsync(session.Slug, Token);
        report = await reports.SaveAsync(
            session.Slug,
            new(
                report.Version,
                report.SourceVersion,
                report.Content with
                {
                    Summary = "Published hiring evidence",
                },
                "",
                report.Sources,
                InterviewOverallRating.Yes
            ),
            Token
        );
        await scope
            .GetRequiredService<IInterviewReportCompletions>()
            .CompleteAsync(session.Slug, new(report.Version, report.SourceVersion), Token);

        current = await RecordAsync(HiringPipelineAction.Advance);
        current = await RecordAsync(HiringPipelineAction.SendOffer);
        current = await RecordAsync(HiringPipelineAction.AcceptOffer);
        current = await RecordAsync(HiringPipelineAction.ConfirmHire, new DateOnly(2027, 2, 1));
        Assert.Equal(HiringPipelineState.Hired, current.State);
        return session.Slug;

        async Task<HiringPipelineDetail> RecordAsync(
            HiringPipelineAction action,
            DateOnly? startDate = null
        )
        {
            var observed = (await pipeline.GetAsync(data.CaseSlug, Token))!;
            return await pipeline.RecordAsync(
                data.CaseSlug,
                new(observed.Version, action, "", observed.EvidenceVersion, startDate, null),
                Token
            );
        }
    }

    private static async Task WithdrawAsync(IServiceProvider scope, string considerationSlug)
    {
        var pipeline = scope.GetRequiredService<IHiringPipeline>();
        var current = (await pipeline.GetAsync(considerationSlug, Token))!;
        await pipeline.RecordAsync(
            considerationSlug,
            new(
                current.Version,
                HiringPipelineAction.Withdraw,
                "Candidate changed their plans.",
                null,
                null,
                null
            ),
            Token
        );
    }

    private static async Task SetArchivedAsync(
        IServiceProvider scope,
        string considerationSlug,
        bool archived
    )
    {
        var considerations = scope.GetRequiredService<IConsiderationsService>();
        var current = await considerations.GetAsync(considerationSlug, Token);
        await considerations.SetArchivedAsync(
            considerationSlug,
            new(archived, current.Version),
            Token
        );
    }

    private sealed record ApprovalStage(
        InterviewSessionTests.Workspace Workspace,
        string SessionSlug
    );

    /// <summary>
    /// Reaches an assessment stage whose only approver is the shared interviewer. The recruiter is the
    /// coordinator and sole assessor, and their report is published so the approver can decide.
    /// </summary>
    private async Task<ApprovalStage> PrepareApprovalStageAsync()
    {
        var workspace = await new InterviewSessionTests(fixture).PrepareAsync();
        var data = workspace.Data;
        await using var recruiter = fixture.Services(data.Owner, data.Organization);
        var permissions = recruiter.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(
            data.Owner,
            new(ConsiderationPermissions.Decide, true, 0),
            Token
        );
        foreach (
            var permission in new[]
            {
                CandidatePermissions.View,
                OpeningPermissions.View,
                ConsiderationPermissions.View,
                ConsiderationPermissions.Decide,
            }
        )
            await permissions.ChangeAsync(workspace.Interviewer, new(permission, true, 0), Token);

        var plans = recruiter.GetRequiredService<IHiringWorkflowPlans>();
        var pipeline = recruiter.GetRequiredService<IHiringPipeline>();
        var screening = recruiter.GetRequiredService<IScreeningDecisions>();
        var source = await recruiter
            .GetRequiredService<IOpeningBlueprintService>()
            .GetAsync(data.OpeningSlug, Token);
        var template = await plans.PublishAsync(
            new(
                null,
                0,
                "Approval",
                [
                    new("Applications", HiringStageKind.ApplicationReview, [], []),
                    new(
                        "Panel assessment",
                        HiringStageKind.Assessment,
                        ["Progression approver"],
                        [new("Panel", source.Content)]
                    ),
                    new("Offer", HiringStageKind.Offer, [], []),
                ]
            ),
            Token
        );
        var adopted = await plans.AdoptAsync(data.OpeningSlug, new(template.Id, 1, 0), Token);
        await pipeline.BeginAsync(data.CaseSlug, 1, adopted.Version, Token);
        var initial = await screening.GetAsync(data.CaseSlug, Token);
        await screening.RecordAsync(
            data.CaseSlug,
            new(ScreeningOutcome.ProceedToInterview, "", initial.Version, initial.BasisVersion),
            Token
        );
        var current = (await pipeline.GetAsync(data.CaseSlug, Token))!;
        await pipeline.RecordAsync(
            data.CaseSlug,
            new(
                current.Version,
                HiringPipelineAction.Advance,
                "",
                current.EvidenceVersion,
                null,
                null
            ),
            Token
        );

        var prep = recruiter.GetRequiredService<IInterviewPreparationService>();
        var draft = await prep.GetAsync(data.CaseSlug, Token, 11);
        var saved = await prep.SaveAsync(
            data.CaseSlug,
            new(
                draft
                    .Sections.Select(section =>
                        section.Selection with
                        {
                            ParticipantIds = [data.PersonId],
                        }
                    )
                    .ToArray(),
                draft.Version,
                draft.SourceVersion
            ),
            Token,
            11
        );
        var session = await recruiter
            .GetRequiredService<IInterviewSessions>()
            .StartAsync(data.CaseSlug, new(saved.Version, saved.SourceVersion, "", 11), Token);
        current = (await pipeline.GetAsync(data.CaseSlug, Token))!;
        await pipeline.AssignAsync(
            data.CaseSlug,
            new(
                current.Version,
                [workspace.Interviewer],
                [new(0, session.Slug, [data.Owner])],
                "Assign the progression approver"
            ),
            Token
        );

        var reports = recruiter.GetRequiredService<IInterviewReports>();
        var report = await reports.GetAsync(session.Slug, Token);
        report = await reports.SaveAsync(
            session.Slug,
            new(
                report.Version,
                report.SourceVersion,
                report.Content with
                {
                    Summary = "Published panel evidence",
                },
                "",
                report.Sources,
                InterviewOverallRating.Yes
            ),
            Token
        );
        await recruiter
            .GetRequiredService<IInterviewReportCompletions>()
            .CompleteAsync(session.Slug, new(report.Version, report.SourceVersion), Token);
        Assert.True((await pipeline.GetAsync(data.CaseSlug, Token))!.ReportsReady);
        return new(workspace, session.Slug);
    }

    private static async Task<string[]> ListConsiderationSlugsAsync(
        IServiceProvider scope,
        string? search = null,
        string? openingSlug = null,
        string? state = null
    ) =>
        (
            await scope
                .GetRequiredService<IConsiderationsService>()
                .ListAsync(new(), search, null, openingSlug, state, null, false, Token)
        )
            .Items.Select(item => item.Slug)
            .ToArray();

    private sealed class PublicationClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    /// <summary>Records string parameter values bound to Hiring queries in one test scope.</summary>
    private sealed class StringParameterRecorder : DbCommandInterceptor
    {
        private readonly ConcurrentQueue<string> values = new();

        public string[] Values => values.ToArray();

        public override InterceptionResult<DbDataReader> ReaderExecuting(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result
        )
        {
            Record(command);
            return result;
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default
        )
        {
            Record(command);
            return ValueTask.FromResult(result);
        }

        private void Record(DbCommand command)
        {
            foreach (DbParameter parameter in command.Parameters)
                if (parameter.Value is string value)
                    values.Enqueue(value);
        }
    }
}

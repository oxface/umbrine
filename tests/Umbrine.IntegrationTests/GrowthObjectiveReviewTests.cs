using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed partial class GrowthObjectiveReviewTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Unit_AssignedObjectiveSkill_RetainsHistoricalRequirementAccess()
    {
        var setup = await SetupAsync();
        await using var owner = fixture.Services(setup.Owner, setup.Organization.Id);
        var own = owner.GetRequiredService<IMyRoadmap>();
        var objective = await own.GetObjectiveAsync(setup.Objective.Slug, Token);
        await own.SaveObjectiveAsync(
            objective.Slug,
            new(objective.Content with { Requirements = [] }, objective.Version),
            Token
        );

        await using var reviewer = fixture.Services(setup.Reviewer, setup.Organization.Id);
        var assigned = reviewer.GetRequiredService<IAssignedObjectiveReviews>();
        var retainedSkill = await assigned.SkillAsync(objective.Slug, setup.SkillSlug, 1, Token);

        Assert.Equal(1, retainedSkill.Number);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            assigned.SkillAsync(objective.Slug, setup.SkillSlug, 2, Token)
        );
    }

    [Fact]
    public async Task ObjectiveReview_ReturnAndResubmit_RetainsPartialFindingsAndExactEvidenceWithoutConfirmingLevels()
    {
        var setup = await SetupAsync();
        Assert.Empty((await InboxAsync(setup, setup.Reviewer)).Items);
        var agreed = await AgreeAsync(setup);
        Assert.Empty((await InboxAsync(setup, setup.Reviewer)).Items);
        var first = await SubmitAsync(setup, agreed, "Theory explanation");
        await AssertInboxActionAsync(setup, setup.Reviewer, GrowthInboxAction.ReviewClaim);
        Assert.Empty((await InboxAsync(setup, setup.Owner)).Items);
        var submission = Assert.Single(first.Submissions);
        var returned = await DecideAsync(
            setup,
            setup.Reviewer,
            first,
            false,
            [Finding(setup, "theory", "explained", "note:0")],
            []
        );
        Assert.Equal(ObjectiveReviewStatus.ClaimReturned, returned.Status);
        Assert.Empty((await InboxAsync(setup, setup.Reviewer)).Items);
        await AssertInboxActionAsync(setup, setup.Owner, GrowthInboxAction.ReviseClaim);
        var theory = Assert.Single(Assert.Single(returned.Decisions).Findings);
        await using (var scope = fixture.Services(setup.Owner, setup.Organization.Id))
        {
            var own = scope.GetRequiredService<IMyRoadmap>();
            var objective = await own.GetObjectiveAsync(setup.Objective.Slug, Token);
            await own.SaveObjectiveAsync(
                objective.Slug,
                new(
                    objective.Content with
                    {
                        Progress =
                        [
                            new(
                                "note",
                                new(2026, 11, 1),
                                "Corrected notes",
                                [new("Explanation", null, "corrected text")]
                            ),
                            new(
                                "practical",
                                new(2026, 11, 2),
                                "Tested rollback",
                                [
                                    new(
                                        "Test output",
                                        "https://example.test/result",
                                        "successful rollback"
                                    ),
                                ]
                            ),
                        ],
                    },
                    objective.Version
                ),
                Token
            );
            var work = await scope
                .GetRequiredService<IMyObjectiveReviewWork>()
                .ListAsync(new(), null, Token);
            Assert.True(Assert.Single(work.Items).IsOwn);
            Assert.True(Assert.Single(work.Items).NeedsMyAction);
        }

        await AssertInboxActionAsync(setup, setup.Owner, GrowthInboxAction.ReviseClaim);
        var second = await SubmitAsync(
            setup,
            returned,
            "Theory and tested rollback",
            ["note", "practical"]
        );
        Assert.Empty((await InboxAsync(setup, setup.Owner)).Items);
        await AssertInboxActionAsync(setup, setup.Reviewer, GrowthInboxAction.ReviewClaim);
        Assert.Equal(
            "original evidence",
            second.Submissions[0].Progress[0].Evidence[0].SuppliedText
        );
        Assert.Equal("corrected text", second.Submissions[1].Progress[0].Evidence[0].SuppliedText);
        var accepted = await DecideAsync(
            setup,
            setup.Reviewer,
            second,
            true,
            [Finding(setup, "practical", "tested", "practical:0")],
            [theory.Id]
        );
        Assert.Equal(ObjectiveReviewStatus.Accepted, accepted.Status);
        Assert.Empty((await InboxAsync(setup, setup.Reviewer)).Items);
        Assert.Empty((await InboxAsync(setup, setup.Owner)).Items);
        Assert.Equal(submission.Id, accepted.Decisions[0].SubmissionId);
        Assert.Equal(theory.Id, Assert.Single(accepted.Decisions[1].RetainedFindingIds));
        Assert.Equal(setup.Reviewer, accepted.Decisions[0].DecidedBy.UserId);
        await using var fresh = fixture.Services(setup.Owner, setup.Organization.Id);
        var roadmap = fresh.GetRequiredService<IMyRoadmap>();
        var complete = await roadmap.GetObjectiveAsync(setup.Objective.Slug, Token);
        Assert.Equal(RoadmapObjectiveState.Accepted, complete.State);
        Assert.Empty((await roadmap.GetAsync(Token)).Roadmap!.Content.Baselines);
        Assert.Empty(
            (await fresh.GetRequiredService<IMyAssessmentHistory>().ListAsync(new(), Token)).Items
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            roadmap.ReopenObjectiveAsync(complete.Slug, complete.Version, Token)
        );
    }

    [Fact]
    public async Task ObjectiveReview_HandoverAndScopeChange_PreservesPendingSourcesAndRejectsStaleDecisions()
    {
        var setup = await SetupAsync();
        var agreed = await AgreeAsync(setup);
        var submitted = await SubmitAsync(setup, agreed, "Pending result");
        await using var old = fixture.Services(setup.Reviewer, setup.Organization.Id);
        var previous = old.GetRequiredService<IAssignedObjectiveReviews>();
        await previous.GetAsync(setup.Objective.Slug, Token);
        await AssertInboxActionAsync(setup, setup.Reviewer, GrowthInboxAction.ReviewClaim);
        Assert.Empty((await InboxAsync(setup, setup.Replacement)).Items);
        await ReplaceAssessorAsync(setup, setup.Replacement);

        Assert.Empty((await InboxAsync(setup, setup.Reviewer)).Items);
        await AssertInboxActionAsync(setup, setup.Replacement, GrowthInboxAction.ReviewClaim);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            previous.GetAsync(setup.Objective.Slug, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            previous.DecideClaimAsync(
                setup.Objective.Slug,
                new(
                    submitted.CurrentSubmissionId!.Value,
                    true,
                    "stale",
                    [],
                    [],
                    submitted.Version,
                    submitted.AssignmentVersion
                ),
                Token
            )
        );
        await using var replacement = fixture.Services(setup.Replacement, setup.Organization.Id);
        var reviews = replacement.GetRequiredService<IAssignedObjectiveReviews>();
        var handed = (await reviews.GetAsync(setup.Objective.Slug, Token)).Review;
        Assert.Equal(submitted.CurrentAgreementId, handed.CurrentAgreementId);
        Assert.Equal(submitted.CurrentSubmissionId, handed.CurrentSubmissionId);
        Assert.Equal(ObjectiveReviewStatus.ClaimPending, handed.Status);
        await using (var coordinator = fixture.Services(setup.Owner, setup.Organization.Id))
        {
            var assessors = coordinator.GetRequiredService<IRoadmapAssessors>();
            var history = await assessors.HistoryAsync(
                setup.Person.Slug,
                setup.Objective.RoadmapId,
                new(),
                Token
            );
            Assert.Equal(3, history.TotalCount);
            var entries = new List<GrowthHistoryEntry>();
            foreach (var item in history.Items)
                entries.Add(
                    await assessors.HistoryEntryAsync(
                        setup.Person.Slug,
                        setup.Objective.RoadmapId,
                        item.Id,
                        Token
                    )
                );

            Assert.Contains(entries, entry =>
                entry
                    .Details.GetProperty("Snapshot")
                    .GetProperty("Assessors")
                    .EnumerateArray()
                    .Any(x =>
                        x.GetProperty("Actor").GetProperty("UserId").GetGuid() == setup.Reviewer
                    )
            );
            Assert.Contains(entries, entry =>
                entry
                    .Details.GetProperty("Snapshot")
                    .GetProperty("Assessors")
                    .EnumerateArray()
                    .Any(x =>
                        x.GetProperty("Actor").GetProperty("UserId").GetGuid() == setup.Replacement
                    )
            );
            Assert.All(entries, entry =>
                Assert.DoesNotContain("Rollback objective", entry.Details.ToString())
            );
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                assessors.HistoryEntryAsync(
                    setup.Person.Slug,
                    setup.Objective.RoadmapId,
                    Guid.CreateVersion7(),
                    Token
                )
            );
            await Assert.ThrowsAsync<AccessDeniedException>(() =>
                replacement
                    .GetRequiredService<IRoadmapAssessors>()
                    .HistoryEntryAsync(
                        setup.Person.Slug,
                        setup.Objective.RoadmapId,
                        history.Items[0].Id,
                        Token
                    )
            );
        }

        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            reviews.DecideClaimAsync(
                setup.Objective.Slug,
                new(
                    handed.CurrentSubmissionId!.Value,
                    true,
                    "old assignment",
                    [],
                    [],
                    handed.Version,
                    submitted.AssignmentVersion
                ),
                Token
            )
        );
        await using (var owner = fixture.Services(setup.Owner, setup.Organization.Id))
        {
            var drafts = owner.GetRequiredService<IMyObjectiveReviews>();
            var current = await drafts.GetAsync(setup.Objective.Slug, Token);
            var updated = await drafts.SaveClaimDraftAsync(
                setup.Objective.Slug,
                new("Unsubmitted revision", ["note"], current.ClaimDraft.Version),
                Token
            );
            Assert.Equal(handed.Version, updated.Version);
            Assert.Equal(handed.CurrentSubmissionId, updated.CurrentSubmissionId);
            var own = owner.GetRequiredService<IMyRoadmap>();
            var objective = await own.GetObjectiveAsync(setup.Objective.Slug, Token);
            objective = await own.SaveObjectiveAsync(
                objective.Slug,
                new(objective.Content with { DueOn = new(2026, 12, 1) }, objective.Version),
                Token
            );
            Assert.Equal(
                ObjectiveReviewStatus.ClaimPending,
                (await drafts.GetAsync(objective.Slug, Token)).Status
            );
            await own.SaveObjectiveAsync(
                objective.Slug,
                new(
                    objective.Content with
                    {
                        Activities = "Different agreed work",
                    },
                    objective.Version
                ),
                Token
            );
            var changed = await drafts.GetAsync(objective.Slug, Token);
            Assert.Equal(ObjectiveReviewStatus.Draft, changed.Status);
            Assert.Null(changed.CurrentAgreementId);
            Assert.Single(changed.Submissions);
            Assert.Single(changed.AgreementDecisions);
            await Assert.ThrowsAsync<GrowthConflictException>(() =>
                drafts.SubmitClaimAsync(
                    objective.Slug,
                    new(changed.Version, changed.ClaimDraft.Version, objective.Version),
                    Token
                )
            );
        }

        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            reviews.DecideClaimAsync(
                setup.Objective.Slug,
                new(
                    handed.CurrentSubmissionId!.Value,
                    true,
                    "outdated scope",
                    [],
                    [],
                    handed.Version,
                    handed.AssignmentVersion
                ),
                Token
            )
        );
    }

    [Fact]
    public async Task Unit_RoadmapAssessorAdmission_SeparatesCoordinationReadershipAndApprovalWithLiveReadiness()
    {
        var setup = await SetupAsync();
        await using var admin = fixture.Services(setup.Owner, setup.Organization.Id);
        var coordinate = admin.GetRequiredService<IRoadmapAssessors>();
        var metadata = Assert.Single(
            (await coordinate.ListAsync(setup.Person.Slug, new(), Token)).Items
        );
        Assert.Equal(setup.Objective.RoadmapId, metadata.RoadmapId);
        var set = await coordinate.GetAsync(setup.Person.Slug, metadata.RoadmapId, Token);
        Assert.True(Assert.Single(set.Assessors).IsReady);
        var extra = await admin
            .GetRequiredService<IMyRoadmap>()
            .CreateObjectiveAsync(metadata.RoadmapId, Token);
        var noOp = await coordinate.ChangeAsync(
            setup.Person.Slug,
            metadata.RoadmapId,
            new(setup.Reviewer, true, set.Version),
            Token
        );
        Assert.Equal(set.Version, noOp.Version);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            coordinate.ChangeAsync(
                setup.Person.Slug,
                metadata.RoadmapId,
                new(setup.Reviewer, true, 0),
                Token
            )
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            coordinate.ChangeAsync(
                setup.Person.Slug,
                metadata.RoadmapId,
                new(setup.Owner, true, set.Version),
                Token
            )
        );
        await using var reviewer = fixture.Services(setup.Reviewer, setup.Organization.Id);
        var assigned = reviewer.GetRequiredService<IAssignedObjectiveReviews>();
        await assigned.GetAsync(extra.Slug, Token);
        Assert.Single((await assigned.ListAsync(new(), "rollback", Token)).Items);
        await assigned.SkillAsync(setup.Objective.Slug, setup.SkillSlug, 1, Token);
        Assert.Equal(
            metadata.RoadmapId,
            (
                await reviewer
                    .GetRequiredService<ISharedRoadmaps>()
                    .GetAsync(setup.Person.Slug, Token)
            )
                .Roadmap!
                .Id
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            reviewer.GetRequiredService<IMyRoadmap>().GetAsync(Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            reviewer
                .GetRequiredService<IRoadmapAssessors>()
                .ListAsync(setup.Person.Slug, new(), Token)
        );
        var unrelated = await admin.GetRequiredService<ISkills>().CreateAsync(Token);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            assigned.SkillAsync(setup.Objective.Slug, unrelated.Slug, 1, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            assigned.SkillAsync(setup.Objective.Slug, setup.SkillSlug, 2, Token)
        );
        await admin
            .GetRequiredService<IBusinessRoles>()
            .UpdateAsync(
                setup.Role.Slug,
                new(setup.Role.Name, [], true, setup.Role.Version),
                Token
            );
        Assert.False(
            Assert
                .Single(
                    (
                        await admin
                            .GetRequiredService<IMyObjectiveReviews>()
                            .GetAsync(setup.Objective.Slug, Token)
                    ).Assessors
                )
                .IsReady
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            assigned.GetAsync(setup.Objective.Slug, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            reviewer
                .GetRequiredService<ISharedRoadmaps>()
                .GetRoadmapAsync(setup.Person.Slug, metadata.RoadmapId, Token)
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            admin
                .GetRequiredService<IMyObjectiveReviews>()
                .RequestAgreementAsync(setup.Objective.Slug, new(0, setup.Objective.Version), Token)
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            coordinate.ChangeAsync(
                setup.Person.Slug,
                metadata.RoadmapId,
                new(setup.Reviewer, true, set.Version),
                Token
            )
        );
        var readiness = admin.GetRequiredService<IBusinessResponsibilityReadiness>();
        Assert.False(
            await readiness.IsReadyAsync(
                Guid.NewGuid(),
                GrowthPermissions.ApproveAssignedObjectives,
                Token
            )
        );
        Assert.False(await readiness.IsReadyAsync(setup.Replacement, "unknown.permission", Token));
        await coordinate.ChangeAsync(
            setup.Person.Slug,
            metadata.RoadmapId,
            new(setup.Replacement, true, set.Version),
            Token
        );
        await using var replacement = fixture.Services(setup.Replacement, setup.Organization.Id);
        await replacement
            .GetRequiredService<IAssignedObjectiveReviews>()
            .GetAsync(setup.Objective.Slug, Token);
        var membership = (
            await admin.GetRequiredService<IOrganizationAccess>().ListMembersAsync(Token)
        ).Single(x => x.UserId == setup.Replacement);
        await admin
            .GetRequiredService<IOrganizationAccess>()
            .SuspendMembershipAsync(setup.Replacement, membership.Version, Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            replacement
                .GetRequiredService<IAssignedObjectiveReviews>()
                .GetAsync(setup.Objective.Slug, Token)
        );
        Assert.False(
            await readiness.IsReadyAsync(
                setup.Replacement,
                GrowthPermissions.ApproveAssignedObjectives,
                Token
            )
        );
    }

    [Fact]
    public async Task ObjectiveReview_ConcurrentResubmissionAndDecision_OnlyOneTransitionWins()
    {
        var setup = await SetupAsync();
        var submitted = await SubmitAsync(setup, await AgreeAsync(setup), "First submission");
        await using (var own = fixture.Services(setup.Owner, setup.Organization.Id))
            submitted = await own.GetRequiredService<IMyObjectiveReviews>()
                .SaveClaimDraftAsync(
                    setup.Objective.Slug,
                    new("Next submission", ["note"], submitted.ClaimDraft.Version),
                    Token
                );
        var snapshot = submitted;
        var results = await Task.WhenAll(
            RaceAsync(async () =>
            {
                await using var scope = fixture.Services(setup.Owner, setup.Organization.Id);
                await scope
                    .GetRequiredService<IMyObjectiveReviews>()
                    .SubmitClaimAsync(
                        setup.Objective.Slug,
                        new(snapshot.Version, snapshot.ClaimDraft.Version, setup.Objective.Version),
                        Token
                    );
            }),
            RaceAsync(async () =>
            {
                await DecideAsync(setup, setup.Reviewer, snapshot, true, [], []);
            })
        );
        Assert.Single(results, x => x);
        Assert.Single(results, x => !x);
    }

    [Fact]
    public async Task ObjectiveReview_HttpAndTenantBoundaries_RequireCsrfAndRejectForeignObjectives()
    {
        var setup = await SetupAsync();
        using var client = fixture.Client(setup.SubjectKey);
        var root = $"/api/organizations/{setup.Organization.Slug}/growth";
        var accepted = await client.GetFromJsonAsync<PagedResult<RoadmapObjectiveSummary>>(
            $"{root}/me/roadmap/objectives?state=accepted",
            Token
        );
        Assert.Empty(accepted!.Items);
        var path = $"{root}/me/roadmap/objectives/{setup.Objective.Slug}/review/agreement";
        var review = await client.GetFromJsonAsync<ObjectiveReviewDetail>(
            $"{root}/me/roadmap/objectives/{setup.Objective.Slug}/review",
            Token
        );
        var request = new RequestObjectiveAgreement(review!.Version, setup.Objective.Version);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync(path, request, Token)).StatusCode
        );
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        (await client.PostAsJsonAsync(path, request, Token)).EnsureSuccessStatusCode();
        var foreign = await SetupAsync();
        await using var scope = fixture.Services(setup.Reviewer, setup.Organization.Id);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            scope
                .GetRequiredService<IAssignedObjectiveReviews>()
                .GetAsync(foreign.Objective.Slug, Token)
        );
        await using var own = fixture.Services(setup.Owner, setup.Organization.Id);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            own.GetRequiredService<IMyObjectiveReviews>().GetAsync(foreign.Objective.Slug, Token)
        );
        Assert.False(
            await own.GetRequiredService<IBusinessResponsibilityReadiness>()
                .IsReadyAsync(foreign.Reviewer, GrowthPermissions.ApproveAssignedObjectives, Token)
        );
    }

    [Fact]
    public async Task ObjectiveReview_AuditFailure_RollsBackSubmissionAndPendingState()
    {
        var setup = await SetupAsync();
        var agreed = await AgreeAsync(setup);
        await using (var scope = fixture.Services(setup.Owner, setup.Organization.Id))
            agreed = await scope
                .GetRequiredService<IMyObjectiveReviews>()
                .SaveClaimDraftAsync(setup.Objective.Slug, new("Result", ["note"], 0), Token);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var trigger = new NpgsqlCommand(
            """
            CREATE FUNCTION growth.reject_objective_review_history() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN RAISE EXCEPTION 'fixture history failure'; END; $$;
            CREATE TRIGGER reject_objective_review_history BEFORE INSERT ON growth.history FOR EACH ROW EXECUTE FUNCTION growth.reject_objective_review_history();
            """,
            connection
        );
        await trigger.ExecuteNonQueryAsync(Token);
        try
        {
            await using var scope = fixture.Services(setup.Owner, setup.Organization.Id);
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                scope
                    .GetRequiredService<IMyObjectiveReviews>()
                    .SubmitClaimAsync(
                        setup.Objective.Slug,
                        new(agreed.Version, agreed.ClaimDraft.Version, setup.Objective.Version),
                        Token
                    )
            );
        }
        finally
        {
            await using var cleanup = new NpgsqlCommand(
                "DROP TRIGGER reject_objective_review_history ON growth.history; DROP FUNCTION growth.reject_objective_review_history();",
                connection
            );
            await cleanup.ExecuteNonQueryAsync(CancellationToken.None);
        }

        await using var fresh = fixture.Services(setup.Owner, setup.Organization.Id);
        var result = await fresh
            .GetRequiredService<IMyObjectiveReviews>()
            .GetAsync(setup.Objective.Slug, Token);
        Assert.Equal(ObjectiveReviewStatus.Agreed, result.Status);
        Assert.Empty(result.Submissions);
        Assert.Null(result.CurrentSubmissionId);
    }

    [Fact]
    public async Task ObjectiveReview_RelinkedApprover_RequiresExplicitReassignment()
    {
        var setup = await SetupAsync();
        await using var admin = fixture.Services(setup.Owner, setup.Organization.Id);
        var directory = admin.GetRequiredService<IPersonnelDirectory>();
        var previous = (await directory.FindByUserAsync(setup.Reviewer, Token))!;
        var people = admin.GetRequiredService<IPeople>();
        var person = await people.GetAsync(previous.Slug, Token);
        await people.UnlinkAccountAsync(
            person.Slug,
            new("Correct person link", person.Version),
            Token
        );
        await PersonAsync(
            setup.Owner,
            setup.Organization.Id,
            setup.Reviewer,
            "Different linked person"
        );
        await using var reviewer = fixture.Services(setup.Reviewer, setup.Organization.Id);
        var assigned = reviewer.GetRequiredService<IAssignedObjectiveReviews>();
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            assigned.GetAsync(setup.Objective.Slug, Token)
        );
        Assert.Empty((await assigned.ListAsync(new(), null, Token)).Items);
        var own = await admin
            .GetRequiredService<IMyObjectiveReviews>()
            .GetAsync(setup.Objective.Slug, Token);
        Assert.False(Assert.Single(own.Assessors).IsReady);
        var assignments = admin.GetRequiredService<IRoadmapAssessors>();
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            assignments.ChangeAsync(
                setup.Person.Slug,
                setup.Objective.RoadmapId,
                new(setup.Reviewer, true, own.AssignmentVersion),
                Token
            )
        );
        var removed = await assignments.ChangeAsync(
            setup.Person.Slug,
            setup.Objective.RoadmapId,
            new(setup.Reviewer, false, own.AssignmentVersion),
            Token
        );
        await assignments.ChangeAsync(
            setup.Person.Slug,
            setup.Objective.RoadmapId,
            new(setup.Reviewer, true, removed.Version),
            Token
        );
        Assert.Equal(
            setup.Objective.Slug,
            (await assigned.GetAsync(setup.Objective.Slug, Token)).Objective.Slug
        );
    }

    [Fact]
    public async Task ObjectiveReview_CumulativeLevelScope_AllowsExplicitLowerPointWithoutFullLevelFinding()
    {
        var setup = await SetupAsync();
        await using (var scope = fixture.Services(setup.Owner, setup.Organization.Id))
        {
            var objective = await scope
                .GetRequiredService<IMyRoadmap>()
                .SaveObjectiveAsync(
                    setup.Objective.Slug,
                    new(
                        setup.Objective.Content with
                        {
                            Requirements = [new(setup.SkillSlug, 1, "advanced", null)],
                        },
                        setup.Objective.Version
                    ),
                    Token
                );
            setup = setup with { Objective = objective };
        }

        var submitted = await SubmitAsync(
            setup,
            await AgreeAsync(setup),
            "Explanation against cumulative requirements"
        );
        var wholeLevel = new ObjectiveFindingDraft(
            new(setup.SkillSlug, 1, "advanced", null),
            "",
            ObjectiveFindingOutcome.Demonstrated,
            "Would imply a whole level",
            []
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            DecideAsync(setup, setup.Reviewer, submitted, true, [wholeLevel], [])
        );
        var accepted = await DecideAsync(
            setup,
            setup.Reviewer,
            submitted,
            true,
            [Finding(setup, "theory", "Basic theory demonstrated", "note:0")],
            []
        );
        var finding = Assert.Single(Assert.Single(accepted.Decisions).Findings);
        Assert.Equal("basic", finding.Content.Requirement!.LevelKey);
        Assert.Equal("theory", finding.Content.Requirement.PointKey);
    }

    [Fact]
    public async Task ObjectiveReview_ReturnedPlanEdits_KeepEmployeeFollowupUntilExplicitRequest()
    {
        var setup = await SetupAsync();
        await using var own = fixture.Services(setup.Owner, setup.Organization.Id);
        var service = own.GetRequiredService<IMyObjectiveReviews>();
        var review = await service.GetAsync(setup.Objective.Slug, Token);
        review = await service.RequestAgreementAsync(
            setup.Objective.Slug,
            new(review.Version, setup.Objective.Version),
            Token
        );
        await using var reviewer = fixture.Services(setup.Reviewer, setup.Organization.Id);
        await reviewer
            .GetRequiredService<IAssignedObjectiveReviews>()
            .DecideAgreementAsync(
                setup.Objective.Slug,
                new(
                    review.AgreementRequests[^1].Id,
                    false,
                    "Clarify the planned exercise",
                    review.Version,
                    review.AssignmentVersion
                ),
                Token
            );
        var objective = await own.GetRequiredService<IMyRoadmap>()
            .SaveObjectiveAsync(
                setup.Objective.Slug,
                new(
                    setup.Objective.Content with
                    {
                        Activities = "Run a staged rollback with health verification",
                    },
                    setup.Objective.Version
                ),
                Token
            );
        review = await service.GetAsync(objective.Slug, Token);
        Assert.Equal(ObjectiveReviewStatus.AgreementReturned, review.Status);
        Assert.Empty((await InboxAsync(setup, setup.Owner)).Items);
        Assert.Empty((await InboxAsync(setup, setup.Reviewer)).Items);
        Assert.Single(
            (
                await own.GetRequiredService<IMyObjectiveReviewWork>().ListAsync(new(), null, Token)
            ).Items
        );
        review = await service.RequestAgreementAsync(
            objective.Slug,
            new(review.Version, objective.Version),
            Token
        );
        Assert.Equal(ObjectiveReviewStatus.AgreementPending, review.Status);
        Assert.Equal(2, review.AgreementRequests.Count);
        await AssertInboxActionAsync(setup, setup.Reviewer, GrowthInboxAction.ReviewAgreement);
        await own.GetRequiredService<IMyRoadmap>()
            .CancelObjectiveAsync(
                objective.Slug,
                new("No longer needed before agreement", objective.Version),
                Token
            );
        Assert.Equal(
            ObjectiveReviewStatus.Draft,
            (await service.GetAsync(objective.Slug, Token)).Status
        );
        Assert.Empty((await InboxAsync(setup, setup.Reviewer)).Items);
        Assert.Empty(
            (
                await own.GetRequiredService<IMyObjectiveReviewWork>().ListAsync(new(), null, Token)
            ).Items
        );
    }

    private async Task<Setup> SetupAsync(string? subject = null)
    {
        subject ??= "objective-review-" + Guid.NewGuid();
        var owner = (await fixture.Account(subject)).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Objective review", Token);
        await using var scope = fixture.Services(owner, organization.Id);
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
                GrowthPermissions.ManageOwnRoadmap,
                GrowthPermissions.CoordinateMentoring,
                GrowthPermissions.MaintainFramework,
            }
        )
            await scope
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(owner, new(permission, true, 0), Token);
        var person = await PersonAsync(owner, organization.Id, owner, "Employee");
        var reviewer = await MemberAsync(owner, organization.Id, "Specialist");
        var replacement = await MemberAsync(owner, organization.Id, "Replacement");
        var roles = scope.GetRequiredService<IBusinessRoles>();
        var role = await roles.CreateAsync(
            new("Objective approvers", [GrowthPermissions.ApproveAssignedObjectives]),
            Token
        );
        await roles.ChangeMemberAsync(role.Slug, reviewer, new(true, 0), Token);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(
                replacement,
                new(GrowthPermissions.ApproveAssignedObjectives, true, 0),
                Token
            );
        var skills = scope.GetRequiredService<ISkills>();
        var skill = await skills.CreateAsync(Token);
        skill = await skills.SaveDraftAsync(
            skill.Slug,
            new(
                new(
                    "Rollback",
                    "Rollback knowledge and practice",
                    "",
                    [
                        new(
                            "basic",
                            "Basic",
                            "Explain and demonstrate rollback",
                            [
                                new("theory", "Explain rollback", null),
                                new("practical", "Demonstrate tested rollback", null),
                            ]
                        ),
                        new(
                            "advanced",
                            "Advanced",
                            "Lead rollback exercises including basic expectations",
                            []
                        ),
                    ]
                ),
                skill.Version
            ),
            Token
        );
        await skills.PublishAsync(skill.Slug, skill.Version, Token);
        var roadmap = scope.GetRequiredService<IMyRoadmap>();
        await roadmap.CreateAsync(Token);
        var objective = await roadmap.CreateObjectiveAsync(
            (await roadmap.GetAsync(Token)).Roadmap!.Id,
            Token
        );
        objective = await roadmap.SaveObjectiveAsync(
            objective.Slug,
            new(
                new(
                    "Rollback objective",
                    "Explain and test rollback",
                    "Explanation and test output",
                    null,
                    [
                        new(skill.Slug, 1, "basic", "theory"),
                        new(skill.Slug, 1, "basic", "practical"),
                    ],
                    [
                        new(
                            "note",
                            new(2026, 11, 1),
                            "Written explanation",
                            [new("Explanation", null, "original evidence")]
                        ),
                    ]
                ),
                objective.Version
            ),
            Token
        );
        await scope
            .GetRequiredService<IRoadmapAssessors>()
            .ChangeAsync(person.Slug, objective.RoadmapId, new(reviewer, true, 0), Token);
        return new(
            subject,
            owner,
            organization,
            person,
            reviewer,
            replacement,
            role,
            skill.Slug,
            objective
        );
    }

    [Fact]
    public async Task ObjectiveReview_RoadmapClosure_RequiresResolvedRequestsAndRetainsReadOnlyAssessmentHistory()
    {
        var setup = await SetupAsync();
        var agreed = await AgreeAsync(setup);
        var pending = await SubmitAsync(setup, agreed, "Retained submission");
        await using var owner = fixture.Services(setup.Owner, setup.Organization.Id);
        var own = owner.GetRequiredService<IMyRoadmap>();
        var roadmap = (await own.GetAsync(Token)).Roadmap!;
        var blocked = await Assert.ThrowsAsync<GrowthValidationException>(() =>
            own.CloseAsync(roadmap.Id, roadmap.Version, Token)
        );
        Assert.Equal("growth.roadmap.pending-reviews", blocked.Code);
        await DecideAsync(
            setup,
            setup.Reviewer,
            pending,
            false,
            [Finding(setup, "theory", "Retain this finding", "note:0")],
            []
        );
        await own.CloseAsync(roadmap.Id, roadmap.Version, Token);
        await own.CreateAsync(Token);
        var review = await owner
            .GetRequiredService<IMyObjectiveReviews>()
            .GetAsync(setup.Objective.Slug, Token);
        Assert.True(review.IsRoadmapClosed);
        Assert.Equal("Retained submission", Assert.Single(review.Submissions).Description);
        Assert.Single(Assert.Single(review.Decisions).Findings);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            owner
                .GetRequiredService<IMyObjectiveReviews>()
                .SaveClaimDraftAsync(
                    setup.Objective.Slug,
                    new("Late claim", ["note"], review.ClaimDraft.Version),
                    Token
                )
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            owner
                .GetRequiredService<IMyObjectiveReviews>()
                .SubmitClaimAsync(
                    setup.Objective.Slug,
                    new(review.Version, review.ClaimDraft.Version, setup.Objective.Version),
                    Token
                )
        );
        await using var reviewer = fixture.Services(setup.Reviewer, setup.Organization.Id);
        var retained = await reviewer
            .GetRequiredService<IAssignedObjectiveReviews>()
            .GetAsync(setup.Objective.Slug, Token);
        Assert.True(retained.Review.IsRoadmapClosed);
        Assert.Single(retained.Review.Decisions);
        Assert.False(
            Assert
                .Single(
                    (
                        await reviewer
                            .GetRequiredService<IMyObjectiveReviewWork>()
                            .ListAsync(new(), null, Token)
                    ).Items
                )
                .NeedsMyAction
        );
    }

    private async Task<ObjectiveReviewDetail> AgreeAsync(Setup setup)
    {
        await using var own = fixture.Services(setup.Owner, setup.Organization.Id);
        var service = own.GetRequiredService<IMyObjectiveReviews>();
        var review = await service.GetAsync(setup.Objective.Slug, Token);
        review = await service.RequestAgreementAsync(
            setup.Objective.Slug,
            new(review.Version, setup.Objective.Version),
            Token
        );
        await using var reviewer = fixture.Services(setup.Reviewer, setup.Organization.Id);
        return await reviewer
            .GetRequiredService<IAssignedObjectiveReviews>()
            .DecideAgreementAsync(
                setup.Objective.Slug,
                new(
                    review.AgreementRequests[^1].Id,
                    true,
                    "Agreed work and evidence",
                    review.Version,
                    review.AssignmentVersion
                ),
                Token
            );
    }

    private async Task<ObjectiveReviewDetail> SubmitAsync(
        Setup setup,
        ObjectiveReviewDetail review,
        string description,
        string[]? keys = null
    )
    {
        await using var own = fixture.Services(setup.Owner, setup.Organization.Id);
        var service = own.GetRequiredService<IMyObjectiveReviews>();

        // Read the employee's own draft version: assessor and reader reads never carry it.
        var current = await service.GetAsync(setup.Objective.Slug, Token);
        var saved = await service.SaveClaimDraftAsync(
            setup.Objective.Slug,
            new(description, keys ?? ["note"], current.ClaimDraft.Version),
            Token
        );
        var objective = await own.GetRequiredService<IMyRoadmap>()
            .GetObjectiveAsync(setup.Objective.Slug, Token);
        return await service.SubmitClaimAsync(
            objective.Slug,
            new(saved.Version, saved.ClaimDraft.Version, objective.Version),
            Token
        );
    }

    private async Task<ObjectiveReviewDetail> DecideAsync(
        Setup setup,
        Guid userId,
        ObjectiveReviewDetail review,
        bool accept,
        ObjectiveFindingDraft[] findings,
        Guid[] retained
    )
    {
        await using var scope = fixture.Services(userId, setup.Organization.Id);
        return await scope
            .GetRequiredService<IAssignedObjectiveReviews>()
            .DecideClaimAsync(
                setup.Objective.Slug,
                new(
                    review.CurrentSubmissionId!.Value,
                    accept,
                    accept ? "Agreed work completed" : "Practical evidence missing",
                    findings,
                    retained,
                    review.Version,
                    review.AssignmentVersion
                ),
                Token
            );
    }

    private static ObjectiveFindingDraft Finding(
        Setup setup,
        string point,
        string explanation,
        string evidence
    ) =>
        new(
            new(setup.SkillSlug, 1, "basic", point),
            "",
            ObjectiveFindingOutcome.Demonstrated,
            explanation,
            [evidence]
        );

    private async Task<Guid> MemberAsync(Guid owner, Guid organizationId, string name)
    {
        var userId = (await fixture.Account("objective-review-member-" + Guid.NewGuid())).Id;
        var email = $"{Guid.NewGuid():N}@example.test";
        await using var admin = fixture.Services(owner, organizationId);
        var invite = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using var recipient = fixture.Services(userId, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invite.Token, Token);
        await PersonAsync(owner, organizationId, userId, name);
        return userId;
    }

    private async Task<PersonDetail> PersonAsync(
        Guid owner,
        Guid organizationId,
        Guid userId,
        string name
    )
    {
        await using var scope = fixture.Services(owner, organizationId);
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new(name, null), Token);
        person = await people.ApplyAsync(person.Slug, person.Version, Token);
        return await people.LinkAccountAsync(person.Slug, new(userId, person.Version), Token);
    }

    private static async Task<bool> RaceAsync(Func<Task> action)
    {
        try
        {
            await action();
            return true;
        }
        catch (GrowthConflictException)
        {
            return false;
        }
    }

    private sealed record Session(string CsrfToken);

    private sealed record Setup(
        string SubjectKey,
        Guid Owner,
        OrganizationSummary Organization,
        PersonDetail Person,
        Guid Reviewer,
        Guid Replacement,
        BusinessRole Role,
        string SkillSlug,
        RoadmapObjectiveDetail Objective
    );
}

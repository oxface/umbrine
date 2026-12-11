using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthObjectiveReviewTests
{
    [Fact]
    public async Task Unit_MultipleRoadmapAssessors_AnyOneCanDecideAndConcurrentDecisionsHaveOneWinner()
    {
        var setup = await SetupAsync();
        await using var owner = fixture.Services(setup.Owner, setup.Organization.Id);
        var assignments = owner.GetRequiredService<IRoadmapAssessors>();
        var set = await assignments.GetAsync(setup.Person.Slug, setup.Objective.RoadmapId, Token);
        set = await assignments.ChangeAsync(
            setup.Person.Slug,
            setup.Objective.RoadmapId,
            new(setup.Replacement, true, set.Version),
            Token
        );
        Assert.Equal(2, set.Assessors.Count);
        var own = owner.GetRequiredService<IMyObjectiveReviews>();
        var review = await own.GetAsync(setup.Objective.Slug, Token);
        Assert.False(review.CanDecide);
        var pending = await own.RequestAgreementAsync(
            setup.Objective.Slug,
            new(review.Version, setup.Objective.Version),
            Token
        );
        Assert.Equal(
            1,
            Assert
                .Single((await assignments.ListAsync(setup.Person.Slug, new(), Token)).Items)
                .PendingReviewCount
        );
        await AssertInboxActionAsync(setup, setup.Reviewer, GrowthInboxAction.ReviewAgreement);
        await AssertInboxActionAsync(setup, setup.Replacement, GrowthInboxAction.ReviewAgreement);

        async Task DecideAgreement(Guid actor)
        {
            await using var scope = fixture.Services(actor, setup.Organization.Id);
            await scope
                .GetRequiredService<IAssignedObjectiveReviews>()
                .DecideAgreementAsync(
                    setup.Objective.Slug,
                    new(
                        pending.AgreementRequests[^1].Id,
                        true,
                        "Agreed plan",
                        pending.Version,
                        pending.AssignmentVersion
                    ),
                    Token
                );
        }

        var results = await Task.WhenAll(
            RaceAsync(() => DecideAgreement(setup.Reviewer)),
            RaceAsync(() => DecideAgreement(setup.Replacement))
        );
        Assert.Single(results, x => x);
        Assert.Single(results, x => !x);
        Assert.Empty((await InboxAsync(setup, setup.Reviewer)).Items);
        Assert.Empty((await InboxAsync(setup, setup.Replacement)).Items);
        review = await own.GetAsync(setup.Objective.Slug, Token);
        var firstActor = Assert.Single(review.AgreementDecisions).DecidedBy.UserId;
        var nextActor = firstActor == setup.Reviewer ? setup.Replacement : setup.Reviewer;
        var submitted = await SubmitAsync(setup, review, "Completed the agreed work");
        var accepted = await DecideAsync(setup, nextActor, submitted, true, [], []);
        Assert.Equal(ObjectiveReviewStatus.Accepted, accepted.Status);
        Assert.Equal(
            0,
            Assert
                .Single((await assignments.ListAsync(setup.Person.Slug, new(), Token)).Items)
                .PendingReviewCount
        );
        Assert.Equal(nextActor, Assert.Single(accepted.Decisions).DecidedBy.UserId);
        Assert.Equal(firstActor, Assert.Single(accepted.AgreementDecisions).DecidedBy.UserId);
        await using var previous = fixture.Services(firstActor, setup.Organization.Id);
        Assert.False(
            Assert
                .Single(
                    (
                        await previous
                            .GetRequiredService<IMyObjectiveReviewWork>()
                            .ListAsync(new(), null, Token)
                    ).Items
                )
                .NeedsMyAction
        );
    }

    [Fact]
    public async Task Unit_RoadmapAssessorScope_ExcludesOtherPlansAndDoesNotCarryOver()
    {
        var setup = await SetupAsync();
        await using var owner = fixture.Services(setup.Owner, setup.Organization.Id);
        var plans = owner.GetRequiredService<IMyRoadmap>();
        var current = (await plans.GetAsync(Token)).Roadmap!;
        await plans.CloseAsync(current.Id, current.Version, Token);
        var next = await plans.CreateAsync(Token);
        var nextObjective = await plans.CreateObjectiveAsync(next.Id, Token);
        await using var reviewer = fixture.Services(setup.Reviewer, setup.Organization.Id);
        var shared = reviewer.GetRequiredService<ISharedRoadmaps>();
        var history = await shared.RoadmapsAsync(setup.Person.Slug, new(), Token);
        Assert.Equal(current.Id, Assert.Single(history.Items).Id);
        Assert.Equal(current.Id, (await shared.GetAsync(setup.Person.Slug, Token)).Roadmap!.Id);
        await shared.GetObjectiveAsync(setup.Person.Slug, setup.Objective.Slug, Token);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.GetRoadmapAsync(setup.Person.Slug, next.Id, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.GetObjectiveAsync(setup.Person.Slug, nextObjective.Slug, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            reviewer
                .GetRequiredService<ISharedObjectiveReviews>()
                .GetAsync(setup.Person.Slug, nextObjective.Slug, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            reviewer
                .GetRequiredService<IAssignedObjectiveReviews>()
                .GetAsync(nextObjective.Slug, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            reviewer
                .GetRequiredService<IRoadmapAssessorReadership>()
                .SharedAsync(setup.Person.Slug, next.Id, Token)
        );
        Assert.Empty(
            (
                await owner
                    .GetRequiredService<IRoadmapAssessorReadership>()
                    .OwnAsync(next.Id, Token)
            ).Assessors
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            owner
                .GetRequiredService<IRoadmapAssessors>()
                .ChangeAsync(setup.Person.Slug, current.Id, new(setup.Replacement, true, 1), Token)
        );
    }

    [Fact]
    public async Task SharedRoadmap_PlanOnlyAssessor_OmitsPersonWideMentorsAndReaders()
    {
        var setup = await SetupAsync();
        await using var owner = fixture.Services(setup.Owner, setup.Organization.Id);
        var grants = owner.GetRequiredService<IBusinessPermissions>();
        var mentoring = owner.GetRequiredService<IMentoringAssignments>();
        await grants.ChangeAsync(
            setup.Replacement,
            new(GrowthPermissions.ViewAssignedRoadmaps, true, 0),
            Token
        );
        var roster = await mentoring.GetAsync(setup.Person.Slug, Token);
        roster = await mentoring.ChangeAsync(
            setup.Person.Slug,
            new(setup.Replacement, RoadmapParticipantKind.Mentor, true, roster.Version),
            Token
        );
        // A reader assignment without the read permission is no person-wide relationship.
        roster = await mentoring.ChangeAsync(
            setup.Person.Slug,
            new(setup.Reviewer, RoadmapParticipantKind.Reader, true, roster.Version),
            Token
        );
        var roadmapId = setup.Objective.RoadmapId;

        await using (var reviewer = fixture.Services(setup.Reviewer, setup.Organization.Id))
        {
            var shared = reviewer.GetRequiredService<ISharedRoadmaps>();
            var active = await shared.GetAsync(setup.Person.Slug, Token);
            Assert.Equal(roadmapId, active.Roadmap!.Id);
            Assert.Empty(active.Participants);
            var selected = await shared.GetRoadmapAsync(setup.Person.Slug, roadmapId, Token);
            Assert.Equal(roadmapId, selected.Roadmap!.Id);
            Assert.Empty(selected.Participants);
            Assert.Equal(
                setup.Reviewer,
                Assert
                    .Single(
                        (
                            await reviewer
                                .GetRequiredService<IRoadmapAssessorReadership>()
                                .SharedAsync(setup.Person.Slug, roadmapId, Token)
                        ).Assessors
                    )
                    .Actor.UserId
            );
        }

        await using (var mentor = fixture.Services(setup.Replacement, setup.Organization.Id))
        {
            var shared = mentor.GetRequiredService<ISharedRoadmaps>();
            Assert.Equal(
                roster.Participants,
                (await shared.GetAsync(setup.Person.Slug, Token)).Participants
            );
            Assert.Equal(
                roster.Participants,
                (await shared.GetRoadmapAsync(setup.Person.Slug, roadmapId, Token)).Participants
            );
        }

        await grants.ChangeAsync(
            setup.Reviewer,
            new(GrowthPermissions.ViewAssignedRoadmaps, true, 0),
            Token
        );
        await using (var both = fixture.Services(setup.Reviewer, setup.Organization.Id))
        {
            var shared = both.GetRequiredService<ISharedRoadmaps>();
            Assert.Equal(
                roster.Participants,
                (await shared.GetAsync(setup.Person.Slug, Token)).Participants
            );
            Assert.Equal(
                roster.Participants,
                (await shared.GetRoadmapAsync(setup.Person.Slug, roadmapId, Token)).Participants
            );
        }
    }

    [Fact]
    public async Task Unit_RoadmapAssessorHttp_RequiresCsrfAndKeepsCoordinatorResponsesFreeOfContent()
    {
        var setup = await SetupAsync();
        using var client = fixture.Client(setup.SubjectKey);
        var root =
            $"/api/organizations/{setup.Organization.Slug}/growth/mentoring/{setup.Person.Slug}/roadmaps";
        var response = await client.GetAsync(root, Token);
        response.EnsureSuccessStatusCode();
        Assert.DoesNotContain(
            "Rollback objective",
            await response.Content.ReadAsStringAsync(Token)
        );
        var path = $"{root}/{setup.Objective.RoadmapId}/assessors";
        var current = await client.GetFromJsonAsync<RoadmapAssessorSet>(path, Token);
        var request = new ChangeRoadmapAssessor(setup.Replacement, true, current!.Version);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PutAsJsonAsync(path, request, Token)).StatusCode
        );
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        (await client.PutAsJsonAsync(path, request, Token)).EnsureSuccessStatusCode();
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PutAsJsonAsync(path, request, Token)).StatusCode
        );
        var foreign = await SetupAsync();
        Assert.Equal(
            HttpStatusCode.NotFound,
            (
                await client.GetAsync($"{root}/{foreign.Objective.RoadmapId}/assessors", Token)
            ).StatusCode
        );
    }

    [Fact]
    public async Task Unit_AssessorRemovalDuringDecision_RechecksAssignmentUnderTheRoadmapLock()
    {
        var setup = await SetupAsync();
        var pending = await SubmitAsync(setup, await AgreeAsync(setup), "Pending completion");
        var decision = Task.Run(
            async () =>
            {
                try
                {
                    await DecideAsync(setup, setup.Reviewer, pending, true, [], []);
                    return true;
                }
                catch (GrowthNotFoundException)
                {
                    return false;
                }
            },
            Token
        );
        await using var owner = fixture.Services(setup.Owner, setup.Organization.Id);
        await owner
            .GetRequiredService<IRoadmapAssessors>()
            .ChangeAsync(
                setup.Person.Slug,
                setup.Objective.RoadmapId,
                new(setup.Reviewer, false, pending.AssignmentVersion),
                Token
            );
        var decided = await decision;
        var retained = await owner
            .GetRequiredService<IMyObjectiveReviews>()
            .GetAsync(setup.Objective.Slug, Token);
        Assert.Empty(retained.Assessors);
        Assert.Equal(
            decided ? ObjectiveReviewStatus.Accepted : ObjectiveReviewStatus.ClaimPending,
            retained.Status
        );
        Assert.Equal(decided ? 1 : 0, retained.Decisions.Count);
        await using var former = fixture.Services(setup.Reviewer, setup.Organization.Id);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            former
                .GetRequiredService<IAssignedObjectiveReviews>()
                .GetAsync(setup.Objective.Slug, Token)
        );
    }

    [Fact]
    public async Task Unit_RoadmapAssessorAuditFailure_RollsBackAssignmentAndVersion()
    {
        var setup = await SetupAsync();
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var trigger = new NpgsqlCommand(
            """
            CREATE FUNCTION growth.reject_assessor_history() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN RAISE EXCEPTION 'fixture history failure'; END; $$;
            CREATE TRIGGER reject_assessor_history BEFORE INSERT ON growth.history FOR EACH ROW EXECUTE FUNCTION growth.reject_assessor_history();
            """,
            connection
        );
        await trigger.ExecuteNonQueryAsync(Token);
        try
        {
            await using var owner = fixture.Services(setup.Owner, setup.Organization.Id);
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                owner
                    .GetRequiredService<IRoadmapAssessors>()
                    .ChangeAsync(
                        setup.Person.Slug,
                        setup.Objective.RoadmapId,
                        new(setup.Replacement, true, 1),
                        Token
                    )
            );
        }
        finally
        {
            await using var cleanup = new NpgsqlCommand(
                "DROP TRIGGER reject_assessor_history ON growth.history; DROP FUNCTION growth.reject_assessor_history();",
                connection
            );
            await cleanup.ExecuteNonQueryAsync(CancellationToken.None);
        }

        await using var fresh = fixture.Services(setup.Owner, setup.Organization.Id);
        var current = await fresh
            .GetRequiredService<IRoadmapAssessors>()
            .GetAsync(setup.Person.Slug, setup.Objective.RoadmapId, Token);
        Assert.Equal(1, current.Version);
        Assert.Equal(setup.Reviewer, Assert.Single(current.Assessors).Actor.UserId);
        Assert.Single(
            (
                await fresh
                    .GetRequiredService<IRoadmapAssessors>()
                    .HistoryAsync(setup.Person.Slug, setup.Objective.RoadmapId, new(), Token)
            ).Items
        );
    }

    [Fact]
    public async Task Unit_AssessorAssignmentNoop_AfterConcurrentChangeRejectsStaleVersion()
    {
        var setup = await SetupAsync();
        await using var owner = fixture.Services(setup.Owner, setup.Organization.Id);
        var assignments = owner.GetRequiredService<IRoadmapAssessors>();
        await assignments.ChangeAsync(
            setup.Person.Slug,
            setup.Objective.RoadmapId,
            new(setup.Reviewer, true, 1),
            Token
        );
        await using (var other = fixture.Services(setup.Owner, setup.Organization.Id))
            await other
                .GetRequiredService<IRoadmapAssessors>()
                .ChangeAsync(
                    setup.Person.Slug,
                    setup.Objective.RoadmapId,
                    new(setup.Replacement, true, 1),
                    Token
                );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            assignments.ChangeAsync(
                setup.Person.Slug,
                setup.Objective.RoadmapId,
                new(setup.Reviewer, true, 1),
                Token
            )
        );
        var current = await assignments.ChangeAsync(
            setup.Person.Slug,
            setup.Objective.RoadmapId,
            new(setup.Reviewer, true, 2),
            Token
        );
        Assert.Equal(2, current.Version);
        Assert.Equal(2, current.Assessors.Count);
        Assert.Equal(
            2,
            (
                await assignments.HistoryAsync(
                    setup.Person.Slug,
                    setup.Objective.RoadmapId,
                    new(),
                    Token
                )
            ).TotalCount
        );
    }

    private async Task<RoadmapAssessorSet> ReplaceAssessorAsync(Setup setup, Guid replacement)
    {
        await using var scope = fixture.Services(setup.Owner, setup.Organization.Id);
        var assignments = scope.GetRequiredService<IRoadmapAssessors>();
        var set = await assignments.GetAsync(setup.Person.Slug, setup.Objective.RoadmapId, Token);
        foreach (var assessor in set.Assessors.ToArray())
            set = await assignments.ChangeAsync(
                setup.Person.Slug,
                setup.Objective.RoadmapId,
                new(assessor.Actor.UserId, false, set.Version),
                Token
            );
        return await assignments.ChangeAsync(
            setup.Person.Slug,
            setup.Objective.RoadmapId,
            new(replacement, true, set.Version),
            Token
        );
    }
}

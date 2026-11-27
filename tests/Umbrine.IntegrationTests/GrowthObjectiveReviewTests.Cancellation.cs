using Microsoft.Extensions.DependencyInjection;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthObjectiveReviewTests
{
    [Fact]
    public async Task Unit_JointObjectiveCancellation_ConfirmAfterHandover_CancelsWithoutLosingPartialFindings()
    {
        var setup = await SetupAsync();
        var agreed = await AgreeAsync(setup);
        var claim = await SubmitAsync(setup, agreed, "Explained the rollback procedure");
        var returned = await DecideAsync(
            setup,
            setup.Reviewer,
            claim,
            false,
            [Finding(setup, "theory", "Explanation demonstrated", "note:0")],
            []
        );
        var reason = "The environment was retired before practical testing.";
        var pending = await RequestCancellationAsync(setup, returned.Version, reason);
        var request = Assert.Single(pending.CancellationRequests);
        Assert.Equal(setup.Owner, request.RequestedBy.UserId);
        Assert.Equal(ObjectiveReviewStatus.CancellationPending, pending.Status);
        await AssertInboxActionAsync(
            setup,
            setup.Reviewer,
            GrowthInboxAction.ReviewObjectiveCancellation
        );
        Assert.Empty((await InboxAsync(setup, setup.Owner)).Items);

        await ReplaceAssessorAsync(setup, setup.Replacement);
        Assert.Empty((await InboxAsync(setup, setup.Reviewer)).Items);
        await AssertInboxActionAsync(
            setup,
            setup.Replacement,
            GrowthInboxAction.ReviewObjectiveCancellation
        );
        await using var former = fixture.Services(setup.Reviewer, setup.Organization.Id);
        var decision = new DecideObjectiveCancellation(
            request.Id,
            true,
            "",
            pending.Version,
            pending.AssignmentVersion
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            former
                .GetRequiredService<IAssignedObjectiveReviews>()
                .DecideCancellationAsync(setup.Objective.Slug, decision, Token)
        );

        await using var replacement = fixture.Services(setup.Replacement, setup.Organization.Id);
        var assessor = replacement.GetRequiredService<IAssignedObjectiveReviews>();
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            assessor.DecideCancellationAsync(setup.Objective.Slug, decision, Token)
        );
        var current = await assessor.GetAsync(setup.Objective.Slug, Token);
        var cancelled = await assessor.DecideCancellationAsync(
            setup.Objective.Slug,
            decision with
            {
                ExpectedAssignmentVersion = current.Review.AssignmentVersion,
            },
            Token
        );
        Assert.Equal(ObjectiveReviewStatus.Cancelled, cancelled.Status);
        var retained = Assert.Single(cancelled.CancellationDecisions);
        Assert.Equal(ObjectiveCancellationOutcome.Confirmed, retained.Outcome);
        Assert.Equal(setup.Replacement, retained.DecidedBy.UserId);
        Assert.Equal(returned.Decisions[0].Findings[0].Id, cancelled.Decisions[0].Findings[0].Id);
        Assert.Equal(
            claim.Submissions[0].Progress[0].Evidence[0],
            cancelled.Submissions[0].Progress[0].Evidence[0]
        );
        Assert.Empty((await InboxAsync(setup, setup.Replacement)).Items);
        Assert.Empty((await InboxAsync(setup, setup.Owner)).Items);

        await using var employee = fixture.Services(setup.Owner, setup.Organization.Id);
        var roadmap = employee.GetRequiredService<IMyRoadmap>();
        var objective = await roadmap.GetObjectiveAsync(setup.Objective.Slug, Token);
        Assert.Equal(RoadmapObjectiveState.Cancelled, objective.State);
        Assert.Equal(reason, objective.CancellationReason);
        Assert.Null(objective.CompletedAt);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            roadmap.ReopenObjectiveAsync(objective.Slug, objective.Version, Token)
        );
    }

    [Fact]
    public async Task Unit_JointObjectiveCancellation_DeclineAndWithdraw_RestoreTheExactPendingClaim()
    {
        var setup = await SetupAsync();
        var agreed = await AgreeAsync(setup);
        var claim = await SubmitAsync(setup, agreed, "Original evidence is ready for assessment.");
        var pending = await RequestCancellationAsync(
            setup,
            claim.Version,
            "The objective may be redundant."
        );
        var request = Assert.Single(pending.CancellationRequests);
        await using var reviewer = fixture.Services(setup.Reviewer, setup.Organization.Id);
        var service = reviewer.GetRequiredService<IAssignedObjectiveReviews>();
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            DecideAsync(setup, setup.Reviewer, pending, true, [], [])
        );
        var decision = new DecideObjectiveCancellation(
            request.Id,
            false,
            "",
            pending.Version,
            pending.AssignmentVersion
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            service.DecideCancellationAsync(setup.Objective.Slug, decision, Token)
        );
        var resumed = await service.DecideCancellationAsync(
            setup.Objective.Slug,
            decision with
            {
                Explanation = "This skill is still needed.",
            },
            Token
        );
        Assert.Equal(
            ObjectiveCancellationOutcome.Declined,
            Assert.Single(resumed.CancellationDecisions).Outcome
        );
        Assert.Equal(ObjectiveReviewStatus.ClaimPending, resumed.Status);
        Assert.Equal(claim.CurrentSubmissionId, resumed.CurrentSubmissionId);
        await AssertInboxActionAsync(setup, setup.Reviewer, GrowthInboxAction.ReviewClaim);

        var another = await RequestCancellationAsync(
            setup,
            resumed.Version,
            "The dependency may move teams."
        );
        await using var employee = fixture.Services(setup.Owner, setup.Organization.Id);
        var own = employee.GetRequiredService<IMyObjectiveReviews>();
        var withdrawn = await own.WithdrawCancellationAsync(
            setup.Objective.Slug,
            new(another.CancellationRequests[^1].Id, another.Version),
            Token
        );
        Assert.Equal(
            ObjectiveCancellationOutcome.Withdrawn,
            withdrawn.CancellationDecisions[^1].Outcome
        );
        Assert.Equal(ObjectiveReviewStatus.ClaimPending, withdrawn.Status);
        Assert.Equal(claim.CurrentSubmissionId, withdrawn.CurrentSubmissionId);
        await AssertInboxActionAsync(setup, setup.Reviewer, GrowthInboxAction.ReviewClaim);
    }

    private async Task<ObjectiveReviewDetail> RequestCancellationAsync(
        Setup setup,
        long version,
        string reason
    )
    {
        await using var scope = fixture.Services(setup.Owner, setup.Organization.Id);
        var objective = await scope
            .GetRequiredService<IMyRoadmap>()
            .GetObjectiveAsync(setup.Objective.Slug, Token);
        return await scope
            .GetRequiredService<IMyObjectiveReviews>()
            .RequestCancellationAsync(
                objective.Slug,
                new(reason, version, objective.Version),
                Token
            );
    }
}

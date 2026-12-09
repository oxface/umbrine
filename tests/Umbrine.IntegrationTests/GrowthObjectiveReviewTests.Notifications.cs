using Microsoft.Extensions.DependencyInjection;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthObjectiveReviewTests
{
    [Fact]
    public async Task Unit_ObjectiveNotifications_CurrentHandoffsTrackTheirImmutableOccurrence()
    {
        var setup = await SetupAsync();
        await using var owner = fixture.Services(setup.Owner, setup.Organization.Id);
        await using var assessor = fixture.Services(setup.Reviewer, setup.Organization.Id);
        await using var unrelated = fixture.Services(setup.Replacement, setup.Organization.Id);
        var own = owner.GetRequiredService<IMyObjectiveReviews>();
        var assigned = assessor.GetRequiredService<IAssignedObjectiveReviews>();
        var ownerNotices = owner.GetRequiredService<IMyGrowthNotifications>();
        var assessorNotices = assessor.GetRequiredService<IMyGrowthNotifications>();
        var otherNotices = unrelated.GetRequiredService<IMyGrowthNotifications>();

        var slug = setup.Objective.Slug;
        var pending = await own.RequestAgreementAsync(slug, new(0, setup.Objective.Version), Token);
        var agreement = Assert.Single((await assessorNotices.ListAsync(new(), Token)).Items);
        Assert.Equal(GrowthNotificationKind.ObjectiveAgreementRequested, agreement.Key.Kind);
        Assert.Equal(slug, agreement.Objective!.Slug);
        Assert.Empty((await otherNotices.ListAsync(new(), Token)).Items);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            otherNotices.MarkReadAsync(agreement.Key, Token)
        );

        var agreed = await assigned.DecideAgreementAsync(
            slug,
            new(
                pending.AgreementRequests[^1].Id,
                true,
                "Agreed work and evidence",
                pending.Version,
                pending.AssignmentVersion
            ),
            Token
        );
        var draft = await own.SaveClaimDraftAsync(
            slug,
            new("An unsubmitted draft", [], agreed.ClaimDraft.Version),
            Token
        );
        Assert.Empty((await assessorNotices.ListAsync(new(), Token)).Items);
        var pendingClaim = await own.SubmitClaimAsync(
            slug,
            new(draft.Version, draft.ClaimDraft.Version, setup.Objective.Version),
            Token
        );
        var claim = Assert.Single((await assessorNotices.ListAsync(new(), Token)).Items);
        Assert.Equal(GrowthNotificationKind.ObjectiveClaimSubmitted, claim.Key.Kind);
        await assessorNotices.MarkReadAsync(claim.Key, Token);
        Assert.True(Assert.Single((await assessorNotices.ListAsync(new(), Token)).Items).IsRead);
        var deliveries = new List<GrowthNotificationEmail>();
        Task<bool> Accept(GrowthNotificationEmail email, CancellationToken cancellationToken)
        {
            deliveries.Add(email);
            return Task.FromResult(true);
        }

        var delivery = assessor.GetRequiredService<IGrowthNotificationEmailDelivery>();
        await delivery.DeliverAsync(_ => true, Accept, Token);
        await delivery.DeliverAsync(_ => true, Accept, Token);
        Assert.Equal(claim.Key, Assert.Single(deliveries).Notice.Key);

        var returned = await DecideAsync(setup, setup.Reviewer, pendingClaim, false, [], []);
        Assert.Empty((await assessorNotices.ListAsync(new(), Token)).Items);
        var revision = Assert.Single((await ownerNotices.ListAsync(new(), Token)).Items);
        Assert.Equal(GrowthNotificationKind.ObjectiveClaimReturned, revision.Key.Kind);
        Assert.Equal(returned.Decisions[^1].Id.ToString("N"), revision.Key.Occurrence);
        var revisionDraft = await own.SaveClaimDraftAsync(
            slug,
            new("Revised work", [], (await own.GetAsync(slug, Token)).ClaimDraft.Version),
            Token
        );
        Assert.Equal(
            revision.Key,
            Assert.Single((await ownerNotices.ListAsync(new(), Token)).Items).Key
        );

        await own.SubmitClaimAsync(
            slug,
            new(revisionDraft.Version, revisionDraft.ClaimDraft.Version, setup.Objective.Version),
            Token
        );
        Assert.Empty((await ownerNotices.ListAsync(new(), Token)).Items);
        var resubmission = Assert.Single((await assessorNotices.ListAsync(new(), Token)).Items);
        Assert.False(resubmission.IsRead);
        Assert.NotEqual(claim.Key, resubmission.Key);
        await delivery.DeliverAsync(_ => true, Accept, Token);
        Assert.Equal(2, deliveries.Count);
        Assert.NotEqual(deliveries[0].MessageId, deliveries[1].MessageId);
    }
}

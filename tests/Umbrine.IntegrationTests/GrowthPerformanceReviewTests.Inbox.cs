using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_AssessmentInbox_TracksCurrentAssignmentAndSavedProgress()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s, selfAssessment: true);
        var self = review.Participants.Single(x => x.Person.UserId == s.Employee);
        var first = review.Participants.Single(x => x.Person.UserId == s.First);
        var second = review.Participants.Single(x => x.Person.UserId == s.Second);
        var selfItem = Assert.Single((await InboxAsync(s, s.Employee)).Items);
        Assert.Equal(self.Id, selfItem.Id);
        Assert.Equal("Self-assessment", selfItem.Assessment!.StageName);
        Assert.Empty((await InboxAsync(s, s.First)).Items);
        Assert.Empty((await InboxAsync(s, s.Hr)).Items);

        await using var employee = fixture.Services(s.Employee, s.Organization);
        await using var assessor = fixture.Services(s.First, s.Organization);
        var employeeNotices = employee.GetRequiredService<IMyGrowthNotifications>();
        var assessorNotices = assessor.GetRequiredService<IMyGrowthNotifications>();
        var selfNotice = Assert.Single((await employeeNotices.ListAsync(new(), Token)).Items);
        Assert.Equal(GrowthNotificationKind.AssessmentAssigned, selfNotice.Key.Kind);
        Assert.Equal(self.Id, selfNotice.Key.SubjectId);
        Assert.Empty((await assessorNotices.ListAsync(new(), Token)).Items);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            assessorNotices.MarkReadAsync(selfNotice.Key, Token)
        );

        var selfDraft = await SaveAsync(
            s,
            s.Employee,
            review.Id,
            self.Id,
            Content(s, "Self review")
        );
        await SubmitAsync(s, s.Employee, selfDraft, self.Id);
        Assert.Empty((await InboxAsync(s, s.Employee)).Items);
        Assert.Empty((await employeeNotices.ListAsync(new(), Token)).Items);
        var firstNotice = Assert.Single((await assessorNotices.ListAsync(new(), Token)).Items);
        Assert.Equal(GrowthNotificationKind.AssessmentAssigned, firstNotice.Key.Kind);
        Assert.Equal(first.Id, firstNotice.Key.SubjectId);
        await assessorNotices.MarkReadAsync(firstNotice.Key, Token);
        var firstItem = Assert.Single((await InboxAsync(s, s.First)).Items);
        Assert.Equal(GrowthInboxAction.AssessPerformance, firstItem.Action);
        Assert.Equal(first.Id, firstItem.Id);
        Assert.Equal(review.Id, firstItem.Assessment!.ReviewId);
        Assert.Equal(1, firstItem.Assessment.SkillCount);
        Assert.Equal(0, firstItem.Assessment.RecordedCount);

        var content = Content(s, "Independent assessment");
        var draft = await SaveAsync(s, s.First, review.Id, first.Id, content);
        Assert.True(draft.Participants.Single(p => p.Id == first.Id).CanEdit);
        Assert.Equal(
            1,
            Assert.Single((await InboxAsync(s, s.First)).Items).Assessment!.RecordedCount
        );
        Assert.Equal(
            0,
            Assert.Single((await InboxAsync(s, s.Second)).Items).Assessment!.RecordedCount
        );

        review = await SubmitAsync(s, s.First, draft, first.Id);
        Assert.Empty((await InboxAsync(s, s.First)).Items);

        await using var hr = fixture.Services(s.Hr, s.Organization);
        var service = hr.GetRequiredService<IPerformanceReviews>();
        review = await service.ReturnAsync(
            review.Id,
            new(review.Version, [first.Id], [s.Skill], "Review the evidence again"),
            Token
        );
        var returned = Assert.Single((await InboxAsync(s, s.First)).Items);
        Assert.Equal(first.Id, returned.Id);
        Assert.True(returned.Assessment!.NeedsRevision);
        Assert.Equal(1, returned.Assessment.SkillCount);
        var returnNotice = Assert.Single((await assessorNotices.ListAsync(new(), Token)).Items);
        Assert.Equal(GrowthNotificationKind.AssessmentReturned, returnNotice.Key.Kind);
        Assert.Equal(first.Id, returnNotice.Key.SubjectId);
        Assert.False(returnNotice.IsRead);
        var sent = new List<GrowthNotificationEmail>();
        await assessor
            .GetRequiredService<IGrowthNotificationEmailDelivery>()
            .DeliverAsync(
                _ => true,
                (message, _) =>
                {
                    sent.Add(message);
                    return Task.FromResult(true);
                },
                Token
            );
        Assert.Equal(returnNotice, Assert.Single(sent).Notice);

        var grants = hr.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            s.First,
            new(PerformanceReviewPermissions.Contribute, false, 1),
            Token
        );
        Assert.Empty((await InboxAsync(s, s.First)).Items);
        Assert.Empty((await assessorNotices.ListAsync(new(), Token)).Items);
        await Assert.ThrowsAsync<AccessDeniedException>(() => GetAsync(s, s.First, review.Id));
        Assert.Equal(second.Id, Assert.Single((await InboxAsync(s, s.Second)).Items).Id);
        await service.RemoveParticipantAsync(
            review.Id,
            new(review.Version, second.Id, "Reassigned"),
            Token
        );
        Assert.Empty((await InboxAsync(s, s.Second)).Items);
        await Assert.ThrowsAsync<AccessDeniedException>(() => GetAsync(s, s.Second, review.Id));
    }

    [Fact]
    public async Task Unit_AssessmentInbox_PagesAssignmentsWithinTheirOrganization()
    {
        var s = await SetupAsync();
        var older = await StartAsync(s);
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var people = hr.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Another reviewed employee", null), Token);
        person = await people.ApplyAsync(person.Slug, person.Version, Token);
        person = await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(s.Hr, true, person.Version),
            Token
        );
        var newer = await StartAsync(s with { Person = person });
        var other = await SetupAsync();
        var external = await StartAsync(other);

        var first = await InboxAsync(s, s.First, new(0, 1));
        var second = await InboxAsync(s, s.First, new(1, 1));
        Assert.Equal(2, first.TotalCount);
        Assert.Equal(2, second.TotalCount);
        Assert.Equal(
            new[] { older.Id, newer.Id }.Order(),
            new[]
            {
                Assert.Single(first.Items).Assessment!.ReviewId,
                Assert.Single(second.Items).Assessment!.ReviewId,
            }.Order()
        );
        Assert.Equal(
            external.Id,
            Assert.Single((await InboxAsync(other, other.First)).Items).Assessment!.ReviewId
        );
    }

    [Fact]
    public async Task Unit_FutureAssessorReplacement_PreservesRequiredSelfWorkAndDatesTheLaterOpening()
    {
        var s = await SetupAsync();
        var boundary = await EmailBoundaryAsync(s.Hr, s.Organization);
        var clock = new ReviewScheduleClock(WholeSecond(boundary).AddHours(-2));
        var review = await StartAsync(s, selfAssessment: true, clock: clock);
        var self = Assert.Single(review.Participants, item => item.Person.UserId == s.Employee);
        var original = Assert.Single(review.Participants, item => item.Person.UserId == s.First);
        await using var hr = fixture.Services(s.Hr, s.Organization, clock: clock);
        var grants = hr.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            s.Hr,
            new(PerformanceReviewPermissions.ReturnStage, false, 1),
            Token
        );
        await grants.ChangeAsync(
            s.Hr,
            new(PerformanceReviewPermissions.Contribute, true, 0),
            Token
        );
        var service = hr.GetRequiredService<IPerformanceReviews>();

        clock.Now = WholeSecond(boundary).AddHours(-1);
        review = await service.ReplaceParticipantAsync(
            review.Id,
            new(review.Version, original.Id, s.Hr, "Plan backup coverage for the next stage"),
            Token
        );
        var replacement = Assert.Single(review.Participants, item => item.Person.UserId == s.Hr);
        Assert.True(replacement.Required);
        Assert.False(replacement.CanEdit);
        Assert.Equal(self.Id, Assert.Single((await InboxAsync(s, s.Employee)).Items).Id);
        Assert.Empty(await AssessmentNoticesAsync(s, s.Hr));
        Assert.Empty(await AssessmentNoticesAsync(s, s.First));

        var selfDraft = await SaveAsync(
            s,
            s.Employee,
            review.Id,
            self.Id,
            Content(s, "Self review")
        );
        var openedAt = WholeSecond(boundary).AddHours(1);
        clock.Now = openedAt;
        await using var employee = fixture.Services(s.Employee, s.Organization, clock: clock);
        review = await employee
            .GetRequiredService<IPerformanceReviews>()
            .SubmitContributionAsync(
                review.Id,
                self.Id,
                new(
                    selfDraft.Version,
                    Assert.Single(selfDraft.Participants, item => item.Id == self.Id).Version
                ),
                Token
            );
        clock.Now = openedAt.AddMinutes(5);
        var notice = Assert.Single(await AssessmentNoticesAsync(s, s.Hr));
        Assert.Equal(replacement.Id, notice.Key.SubjectId);
        Assert.Equal(openedAt, notice.ActivityAt);
        var target = await EmailTargetAsync(s.Hr, s.Organization);
        Assert.True(target.Covers(notice.ActivityAt));
        Assert.Empty(await AssessmentNoticesAsync(s, s.First));
        Assert.Empty((await InboxAsync(s, s.Employee)).Items);

        var peer = Assert.Single(review.Participants, item => item.Person.UserId == s.Second);
        var peerDraft = await SaveAsync(
            s,
            s.Second,
            review.Id,
            peer.Id,
            Content(s, "Peer assessment")
        );
        await SubmitAsync(s, s.Second, peerDraft, peer.Id);
        Assert.Equal(
            PerformanceReviewState.Assessing,
            (await service.GetAsync(review.Id, Token)).State
        );
        Assert.Equal(notice, Assert.Single(await AssessmentNoticesAsync(s, s.Hr)));
        var draft = await SaveAsync(
            s,
            s.Hr,
            review.Id,
            replacement.Id,
            Content(s, "Required assessment")
        );
        await SubmitAsync(s, s.Hr, draft, replacement.Id);
        Assert.Equal(
            PerformanceReviewState.Consolidating,
            (await service.GetAsync(review.Id, Token)).State
        );
    }

    [Fact]
    public async Task Unit_ActiveAssessorReplacement_OnlyDatesTheReplacementAfterTheEmailBoundary()
    {
        var s = await SetupAsync();
        var firstBoundary = await EmailBoundaryAsync(s.Hr, s.Organization);
        var peerBoundary = await EmailBoundaryAsync(s.Second, s.Organization);
        var startedAt = WholeSecond(firstBoundary).AddHours(-1);
        var clock = new ReviewScheduleClock(startedAt);
        var review = await StartAsync(s, clock: clock);
        var oldPeerNotice = Assert.Single(await AssessmentNoticesAsync(s, s.Second));
        var original = Assert.Single(review.Participants, item => item.Person.UserId == s.First);
        await using var hr = fixture.Services(s.Hr, s.Organization, clock: clock);
        var grants = hr.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            s.Hr,
            new(PerformanceReviewPermissions.ReturnStage, false, 1),
            Token
        );
        await grants.ChangeAsync(
            s.Hr,
            new(PerformanceReviewPermissions.Contribute, true, 0),
            Token
        );
        var service = hr.GetRequiredService<IPerformanceReviews>();
        var replacedAt = WholeSecond(peerBoundary).AddHours(1);
        clock.Now = replacedAt;
        review = await service.ReplaceParticipantAsync(
            review.Id,
            new(review.Version, original.Id, s.Hr, "Cover the open assessment"),
            Token
        );

        clock.Now = replacedAt.AddMinutes(5);
        var replacement = Assert.Single(review.Participants, item => item.Person.UserId == s.Hr);
        Assert.True(replacement.Required);
        Assert.Contains((await GetAsync(s, s.Hr, review.Id)).Participants, item =>
            item.Id == replacement.Id && item.CanEdit
        );
        var newNotice = Assert.Single(await AssessmentNoticesAsync(s, s.Hr));
        Assert.Equal(replacement.Id, newNotice.Key.SubjectId);
        Assert.Equal(replacedAt, newNotice.ActivityAt);
        Assert.True((await EmailTargetAsync(s.Hr, s.Organization)).Covers(newNotice.ActivityAt));
        Assert.Empty(await AssessmentNoticesAsync(s, s.First));
        var peer = Assert.Single(await AssessmentNoticesAsync(s, s.Second));
        Assert.Equal(oldPeerNotice, peer);
        Assert.Equal(startedAt, peer.ActivityAt);
        Assert.False((await EmailTargetAsync(s.Second, s.Organization)).Covers(peer.ActivityAt));
    }

    [Fact]
    public async Task Unit_ScopeCoordination_OnlyRedatesReopenedWorkFromTheSameReview()
    {
        var s = await SetupAsync();
        var firstBoundary = await EmailBoundaryAsync(s.First, s.Organization);
        var peerBoundary = await EmailBoundaryAsync(s.Second, s.Organization);
        var startedAt = WholeSecond(firstBoundary).AddHours(-1);
        var clock = new ReviewScheduleClock(startedAt);
        var review = await StartAsync(s, clock: clock);
        var first = Assert.Single(review.Participants, item => item.Person.UserId == s.First);
        var oldNotice = Assert.Single(await AssessmentNoticesAsync(s, s.First));
        var oldPeerNotice = Assert.Single(await AssessmentNoticesAsync(s, s.Second));
        var saved = await SaveAsync(
            s,
            s.First,
            review.Id,
            first.Id,
            Content(s, "Submitted assessment")
        );
        review = await SubmitAsync(s, s.First, saved, first.Id);
        Assert.Empty(await AssessmentNoticesAsync(s, s.First));

        var changedAt = WholeSecond(peerBoundary).AddHours(1);
        clock.Now = changedAt;
        await using var hr = fixture.Services(s.Hr, s.Organization, clock: clock);
        var service = hr.GetRequiredService<IPerformanceReviews>();
        await service.ChangeScopeAsync(
            review.Id,
            new(
                review.Version,
                [new(s.Skill, 1, "basic", ["practice"])],
                "Review the selected point"
            ),
            Token
        );

        clock.Now = changedAt.AddMinutes(5);
        var reopened = Assert.Single(await AssessmentNoticesAsync(s, s.First));
        Assert.Equal(first.Id, reopened.Key.SubjectId);
        Assert.Equal(GrowthNotificationKind.AssessmentReturned, reopened.Key.Kind);
        Assert.NotEqual(oldNotice.Key, reopened.Key);
        Assert.Equal(changedAt, reopened.ActivityAt);
        var target = await EmailTargetAsync(s.First, s.Organization);
        Assert.False(target.Covers(oldNotice.ActivityAt));
        Assert.True(target.Covers(reopened.ActivityAt));
        var peer = Assert.Single(await AssessmentNoticesAsync(s, s.Second));
        Assert.Equal(oldPeerNotice, peer);
        Assert.Equal(startedAt, peer.ActivityAt);
        Assert.False((await EmailTargetAsync(s.Second, s.Organization)).Covers(peer.ActivityAt));
    }

    [Fact]
    public async Task Unit_ClosedStageOptionalAssignment_DatesWorkOnlyWhenTheStageReopens()
    {
        var s = await SetupAsync();
        var boundary = await EmailBoundaryAsync(s.Hr, s.Organization);
        var clock = new ReviewScheduleClock(WholeSecond(boundary).AddHours(-2));
        var review = await StartAsync(s, clock: clock);
        var first = Assert.Single(review.Participants, item => item.Person.UserId == s.First);
        await AssessAsync(s, review.Id, Content(s, "Completed stage"));
        await using var hr = fixture.Services(s.Hr, s.Organization, clock: clock);
        await hr.GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(s.Hr, new(PerformanceReviewPermissions.Contribute, true, 0), Token);
        var service = hr.GetRequiredService<IPerformanceReviews>();
        review = await service.GetAsync(review.Id, Token);
        Assert.Equal(PerformanceReviewState.Consolidating, review.State);
        clock.Now = WholeSecond(boundary).AddHours(-1);
        review = await service.AddAssessorAsync(
            review.Id,
            new(review.Version, "assessors", s.Hr, false, "Add optional coverage"),
            Token
        );
        Assert.Equal(PerformanceReviewState.Consolidating, review.State);
        var added = Assert.Single(review.Participants, item => item.Person.UserId == s.Hr);
        Assert.False(added.Required);
        Assert.Empty(await AssessmentNoticesAsync(s, s.Hr));

        var reopenedAt = WholeSecond(boundary).AddHours(1);
        clock.Now = reopenedAt;
        await service.ReturnAsync(
            review.Id,
            new(review.Version, [first.Id], [s.Skill], "Reconsider the observed evidence"),
            Token
        );

        clock.Now = reopenedAt.AddMinutes(5);
        var notice = Assert.Single(await AssessmentNoticesAsync(s, s.Hr));
        Assert.Equal(added.Id, notice.Key.SubjectId);
        Assert.Equal(GrowthNotificationKind.AssessmentAssigned, notice.Key.Kind);
        Assert.Equal(reopenedAt, notice.ActivityAt);
        Assert.True((await EmailTargetAsync(s.Hr, s.Organization)).Covers(notice.ActivityAt));
        Assert.Empty(await AssessmentNoticesAsync(s, s.Second));
    }

    private async Task<GrowthNotification[]> AssessmentNoticesAsync(Setup s, Guid actor)
    {
        await using var scope = fixture.Services(actor, s.Organization);
        var notices = await scope
            .GetRequiredService<IMyGrowthNotifications>()
            .ListCurrentAsync(Token);
        return notices.Where(item => item.Assessment != null).ToArray();
    }

    private async Task<PagedResult<GrowthInboxItem>> InboxAsync(
        Setup s,
        Guid actor,
        PageRequest? page = null
    )
    {
        await using var scope = fixture.Services(actor, s.Organization);
        return await scope.GetRequiredService<IMyGrowthInbox>().ListAsync(page ?? new(), Token);
    }
}

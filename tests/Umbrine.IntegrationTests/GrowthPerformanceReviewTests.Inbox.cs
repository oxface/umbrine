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

        var selfDraft = await SaveAsync(
            s,
            s.Employee,
            review.Id,
            self.Id,
            Content(s, "Self review")
        );
        await SubmitAsync(s, s.Employee, selfDraft, self.Id);
        Assert.Empty((await InboxAsync(s, s.Employee)).Items);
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

        var grants = hr.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            s.First,
            new(PerformanceReviewPermissions.Contribute, false, 1),
            Token
        );
        Assert.Empty((await InboxAsync(s, s.First)).Items);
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

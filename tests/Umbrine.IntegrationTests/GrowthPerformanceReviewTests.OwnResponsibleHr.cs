using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_SubjectAsOwnResponsibleHr_CannotCreateOrPrepareOrInitiateOwnReview()
    {
        var s = await SetupAsync();
        await AssignSubjectAsOwnHrAsync(s);
        var draft = await CreateDraftAsync(s);
        await using var own = fixture.Services(s.Employee, s.Organization);
        var service = own.GetRequiredService<IPerformanceReviews>();

        Assert.Empty(await service.SubjectsAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.CreateAsync(new(s.Person.Slug), Token)
        );

        var detail = await service.GetAsync(draft.Id, Token);
        Assert.False(detail.CanPrepare);
        Assert.False(detail.CanCancel);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.SavePreparationAsync(
                draft.Id,
                new(detail.Preparation with { Title = "Own title" }, detail.Version),
                Token
            )
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.InitiateAsync(draft.Id, detail.Version, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.CancelAsync(draft.Id, new(detail.Version, "Cancel own review"), Token)
        );

        var unchanged = await GetAsync(s, s.Hr, draft.Id);
        Assert.Equal(draft.Version, unchanged.Version);
        Assert.Equal(PerformanceReviewState.Draft, unchanged.State);
        Assert.Equal(draft.Preparation.Title, unchanged.Preparation.Title);
    }

    [Fact]
    public async Task Unit_SubjectAsOwnResponsibleHr_CannotReassignOrCancelActiveReview()
    {
        var s = await SetupAsync();
        await AssignSubjectAsOwnHrAsync(s);
        var review = await StartAsync(s);
        var participant = Assert.Single(review.Participants, x => x.Person.UserId == s.First);
        await using var own = fixture.Services(s.Employee, s.Organization);
        var service = own.GetRequiredService<IPerformanceReviews>();

        var detail = await service.GetAsync(review.Id, Token);
        Assert.False(detail.CanPrepare);
        Assert.False(detail.CanCancel);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.ChangeResponsibilitiesAsync(
                review.Id,
                new(detail.Version, s.Hr, s.Hr, [], "Take over the review"),
                Token
            )
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.ReplaceParticipantAsync(
                review.Id,
                new(detail.Version, participant.Id, s.Second, "Swap my assessor"),
                Token
            )
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.AddAssessorAsync(
                review.Id,
                new(detail.Version, "assessors", s.Hr, true, "Add another assessor"),
                Token
            )
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.CancelAsync(review.Id, new(detail.Version, "Cancel own review"), Token)
        );

        var unchanged = await GetAsync(s, s.Hr, review.Id);
        Assert.Equal(review.Version, unchanged.Version);
        Assert.Equal(PerformanceReviewState.Assessing, unchanged.State);

        // A different responsible HR keeps the authority the subject lacks.
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var cancelled = await hr.GetRequiredService<IPerformanceReviews>()
            .CancelAsync(review.Id, new(unchanged.Version, "Review no longer needed"), Token);
        Assert.Equal(PerformanceReviewState.Cancelled, cancelled.State);
    }

    [Fact]
    public async Task Unit_SubjectAsOwnResponsibleHrWithoutRoadmapGrant_DoesNotSeeOwnReviewThroughHrAuthority()
    {
        var s = await SetupAsync();
        await AssignSubjectAsOwnHrAsync(s);
        var review = await StartAsync(s);
        await using (var hr = fixture.Services(s.Hr, s.Organization))
            await hr.GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(s.Employee, new(GrowthPermissions.ManageOwnRoadmap, false, 1), Token);

        await using var own = fixture.Services(s.Employee, s.Organization);
        var service = own.GetRequiredService<IPerformanceReviews>();

        await Assert.ThrowsAsync<AccessDeniedException>(() => service.GetAsync(review.Id, Token));
        Assert.Empty((await service.ListAsync(new PageRequest(0, 25), Token)).Items);

        await using var other = fixture.Services(s.Hr, s.Organization);
        var visible = await other
            .GetRequiredService<IPerformanceReviews>()
            .ListAsync(new PageRequest(0, 25), Token);
        Assert.Equal(review.Id, Assert.Single(visible.Items).Id);
    }

    // The subject keeps the review permissions and the responsible-HR assignment of an ordinary preparer.
    private async Task AssignSubjectAsOwnHrAsync(Setup s)
    {
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var grants = hr.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PerformanceReviewPermissions.Prepare,
                PerformanceReviewPermissions.Cancel,
            }
        )
            await grants.ChangeAsync(s.Employee, new(permission, true, 0), Token);
        var people = hr.GetRequiredService<IPeople>();
        var person = await people.GetAsync(s.Person.Slug, Token);
        await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(s.Employee, true, person.Version),
            Token
        );
    }

    private async Task<PerformanceReviewDetail> CreateDraftAsync(Setup s)
    {
        await using var hr = fixture.Services(s.Hr, s.Organization);
        return await hr.GetRequiredService<IPerformanceReviews>()
            .CreateAsync(new(s.Person.Slug), Token);
    }
}

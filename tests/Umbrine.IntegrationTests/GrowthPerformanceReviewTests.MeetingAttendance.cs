using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task PerformanceReview_ManagerAndMeetingRoster_PreserveSeparateAssignmentsAndAccess()
    {
        var setup = await SetupAsync();
        var attendee = await MemberAsync(setup.Hr, setup.Organization);
        await using var hr = fixture.Services(setup.Hr, setup.Organization);
        var permissions = hr.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(
            setup.Hr,
            new(PersonnelPermissions.ManageReportingLines, true, 0),
            Token
        );
        var people = hr.GetRequiredService<IPeople>();
        var manager = await people.CreateAsync(new("Current direct manager", null), Token);
        manager = await people.ApplyAsync(manager.Slug, manager.Version, Token);
        var futureManager = await people.CreateAsync(new("Future manager", null), Token);
        futureManager = await people.ApplyAsync(futureManager.Slug, futureManager.Version, Token);
        var lines = hr.GetRequiredService<IPersonReportingLines>();
        var initial = await lines.GetAsync(setup.Person.Slug, Token);
        var current = await lines.RecordAsync(
            setup.Person.Slug,
            new(manager.Id, initial.Today.AddDays(-2), null, initial.Version),
            Token
        );
        await lines.RecordAsync(
            setup.Person.Slug,
            new(futureManager.Id, initial.Today.AddDays(2), null, current.Version),
            Token
        );

        var reviews = hr.GetRequiredService<IPerformanceReviews>();
        var draft = await reviews.CreateAsync(new(setup.Person.Slug), Token);
        var context = await reviews.SuggestionsAsync(draft.Id, Token);
        Assert.Equal(
            new ReviewDirectManager("Current direct manager", initial.Today),
            context.DirectManager
        );
        Assert.DoesNotContain(context.People, person => person.IsDirectManager);
        await people.LinkAccountAsync(manager.Slug, new(setup.First, manager.Version), Token);
        var suggestions = await reviews.SuggestionsAsync(draft.Id, Token);
        var suggested = Assert.Single(suggestions.People, person => person.IsDirectManager);
        Assert.Equal(setup.First, suggested.Person.UserId);
        Assert.True(suggested.CanContribute);
        var selfAssessment = Assert.Single(draft.Participants);
        Assert.True(selfAssessment.IsSelfAssessment);
        Assert.Equal(setup.Employee, selfAssessment.Person.UserId);

        var blank = await reviews.MeetingAttendeesAsync(draft.Id, Token);
        Assert.Empty(blank.Attendees);
        Assert.Contains(blank.Candidates, person => person.UserId == attendee);
        Assert.DoesNotContain(blank.Candidates, person => person.UserId == setup.Employee);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            reviews.ChangeMeetingAttendeesAsync(
                draft.Id,
                new([setup.Employee], blank.Version),
                Token
            )
        );
        var saved = await reviews.ChangeMeetingAttendeesAsync(
            draft.Id,
            new([attendee], blank.Version),
            Token
        );
        Assert.Equal(attendee, Assert.Single(saved.Attendees).UserId);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            reviews.ChangeMeetingAttendeesAsync(draft.Id, new([], blank.Version), Token)
        );
        var persisted = await GetAsync(setup, setup.Hr, draft.Id);
        Assert.Equal(draft.Version, persisted.Version);
        Assert.Equal(selfAssessment.Id, Assert.Single(persisted.Participants).Id);

        await using var attendeeScope = fixture.Services(attendee, setup.Organization);
        var attendeeAccess = attendeeScope.GetRequiredService<IPerformanceReviews>();
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            attendeeAccess.MeetingAttendeesAsync(draft.Id, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            attendeeAccess.GetAsync(draft.Id, Token)
        );
    }
}

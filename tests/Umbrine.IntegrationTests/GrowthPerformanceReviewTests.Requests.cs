using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_EmployeeReviewRequest_PreparesOnePrivateDraftAndTracksItsLifecycle()
    {
        var setup = await SetupAsync();
        await using var employee = fixture.Services(setup.Employee, setup.Organization);
        await using var hr = fixture.Services(setup.Hr, setup.Organization);
        await using var otherHr = fixture.Services(setup.Hr, setup.Organization);
        var own = employee.GetRequiredService<IPerformanceReviewRequests>();
        var assigned = hr.GetRequiredService<IPerformanceReviewRequests>();
        var reviews = hr.GetRequiredService<IPerformanceReviews>();
        var page = new PageRequest(0, 25);
        var employeeNotices = employee.GetRequiredService<IMyGrowthNotifications>();
        var hrNotices = hr.GetRequiredService<IMyGrowthNotifications>();

        var request = await own.SubmitAsync(new("  Review recent delivery work.  "), Token);
        Assert.Equal(PerformanceReviewRequestStatus.AwaitingHr, request.Status);
        Assert.Equal(
            GrowthNotificationKind.ReviewRequestReceived,
            Assert.Single((await hrNotices.ListAsync(page, Token)).Items).Key.Kind
        );
        Assert.Empty((await employeeNotices.ListAsync(page, Token)).Items);
        Assert.Equal("Review recent delivery work.", request.Note);
        Assert.Empty((await reviews.ListAsync(page, Token)).Items);
        Assert.True((await own.ListOwnAsync(page, Token)).HasPendingRequest);
        await Assert.ThrowsAsync<GrowthValidationException>(() => own.SubmitAsync(new(""), Token));
        var assignedRequest = Assert.Single((await assigned.ListAssignedAsync(page, Token)).Items);
        Assert.Equal(request.Id, assignedRequest.Id);
        Assert.Equal(request.Note, assignedRequest.Note);
        Assert.Equal(PerformanceReviewRequestStatus.AwaitingHr, assignedRequest.Status);
        Assert.InRange(
            request.RequestedAt - assignedRequest.RequestedAt,
            TimeSpan.Zero,
            TimeSpan.FromMicroseconds(1)
        );

        var drafts = await Task.WhenAll(
            assigned.PrepareRequestedReviewAsync(request.Id, Token),
            otherHr
                .GetRequiredService<IPerformanceReviewRequests>()
                .PrepareRequestedReviewAsync(request.Id, Token)
        );
        Assert.Equal(drafts[0], drafts[1]);
        Assert.Empty((await hrNotices.ListAsync(page, Token)).Items);
        Assert.Equal(
            GrowthNotificationKind.ReviewRequestInPreparation,
            Assert.Single((await employeeNotices.ListAsync(page, Token)).Items).Key.Kind
        );
        Assert.Single((await reviews.ListAsync(page, Token)).Items);
        var draft = await reviews.GetAsync(drafts[0], Token);
        Assert.Equal(PerformanceReviewState.Draft, draft.State);
        Assert.Empty(draft.Preparation.Reason);
        var visible = Assert.Single((await own.ListOwnAsync(page, Token)).Requests.Items);
        Assert.Equal(PerformanceReviewRequestStatus.InPreparation, visible.Status);
        Assert.Null(visible.ReviewId);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            GetAsync(setup, setup.Employee, draft.Id)
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            own.WithdrawAsync(request.Id, Token)
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() => own.SubmitAsync(new(""), Token));

        draft = await reviews.SavePreparationAsync(
            draft.Id,
            new(
                draft.Preparation with
                {
                    ConsolidatorUserId = setup.Hr,
                    ApproverUserId = setup.Hr,
                    Stages = [new("assessors", "Assessors", [new(setup.First, true)])],
                    Skills = [new(setup.Skill, 1, "basic", [])],
                },
                draft.Version
            ),
            Token
        );
        var active = await reviews.InitiateAsync(draft.Id, draft.Version, Token);
        Assert.Equal(
            PerformanceReviewRequestStatus.InReview,
            Assert.Single((await own.ListOwnAsync(page, Token)).Requests.Items).Status
        );

        await reviews.CancelAsync(active.Id, new(active.Version, "Reschedule"), Token);
        Assert.Contains(
            (await employeeNotices.ListAsync(page, Token)).Items,
            notice =>
                notice.Key.Kind == GrowthNotificationKind.ReviewRequestCancelled
                && notice.Key.SubjectId == request.Id
        );
        var history = await own.ListOwnAsync(page, Token);
        Assert.False(history.HasPendingRequest);
        Assert.Equal(
            PerformanceReviewRequestStatus.ReviewCancelled,
            Assert.Single(history.Requests.Items).Status
        );
        Assert.Equal(
            PerformanceReviewRequestStatus.AwaitingHr,
            (await own.SubmitAsync(new(""), Token)).Status
        );
    }

    [Fact]
    public async Task Unit_EmployeeReviewRequest_RechecksAssignmentAndKeepsDecisionsPrivate()
    {
        var setup = await SetupAsync();
        await using var employee = fixture.Services(setup.Employee, setup.Organization);
        await using var hr = fixture.Services(setup.Hr, setup.Organization);
        await using var unassigned = fixture.Services(setup.First, setup.Organization);
        var own = employee.GetRequiredService<IPerformanceReviewRequests>();
        var assigned = hr.GetRequiredService<IPerformanceReviewRequests>();
        var other = unassigned.GetRequiredService<IPerformanceReviewRequests>();
        var otherNotices = unassigned.GetRequiredService<IMyGrowthNotifications>();
        var page = new PageRequest(0, 25);
        var employeeNotices = employee.GetRequiredService<IMyGrowthNotifications>();
        var hrNotices = hr.GetRequiredService<IMyGrowthNotifications>();
        var grants = hr.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            setup.First,
            new(PerformanceReviewPermissions.Prepare, true, 0),
            Token
        );

        var request = await own.SubmitAsync(new("Confidential context"), Token);
        Assert.Empty((await other.ListAssignedAsync(page, Token)).Items);
        Assert.Empty((await otherNotices.ListAsync(page, Token)).Items);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            other.PrepareRequestedReviewAsync(request.Id, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() => other.SubmitAsync(new(""), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            own.PrepareRequestedReviewAsync(request.Id, Token)
        );

        var people = hr.GetRequiredService<IPeople>();
        var person = await people.GetAsync(setup.Person.Slug, Token);
        person = await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(setup.Hr, false, person.Version),
            Token
        );
        await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(setup.First, true, person.Version),
            Token
        );
        Assert.Empty((await assigned.ListAssignedAsync(page, Token)).Items);
        Assert.Empty((await hrNotices.ListAsync(page, Token)).Items);
        Assert.Equal(
            request.Id,
            Assert.Single((await otherNotices.ListAsync(page, Token)).Items).Key.SubjectId
        );
        Assert.Equal(
            request.Id,
            Assert.Single((await other.ListAssignedAsync(page, Token)).Items).Id
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            assigned.DeclineAsync(request.Id, new("Stale assignment"), Token)
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            other.DeclineAsync(request.Id, new(" "), Token)
        );
        await other.DeclineAsync(
            request.Id,
            new("  Revisit after the current assignment.  "),
            Token
        );
        var response = Assert.Single((await own.ListOwnAsync(page, Token)).Requests.Items);
        Assert.Equal(PerformanceReviewRequestStatus.Declined, response.Status);
        Assert.Equal("Revisit after the current assignment.", response.DecisionReason);
        Assert.Empty((await otherNotices.ListAsync(page, Token)).Items);
        Assert.Equal(
            GrowthNotificationKind.ReviewRequestDeclined,
            Assert.Single((await employeeNotices.ListAsync(page, Token)).Items).Key.Kind
        );

        var next = await own.SubmitAsync(new(""), Token);
        Assert.Equal(
            PerformanceReviewRequestStatus.Withdrawn,
            (await own.WithdrawAsync(next.Id, Token)).Status
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            other.PrepareRequestedReviewAsync(next.Id, Token)
        );
    }
}

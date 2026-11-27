using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthObjectiveReviewTests
{
    [Fact]
    public async Task Unit_EmployeeInbox_RequiresAdmissionAndUsesSelectedOrganization()
    {
        var setup = await SetupAsync();
        var second = await SetupAsync(setup.SubjectKey);
        var unrelated = await SetupAsync();
        var submission = await SubmitAsync(setup, await AgreeAsync(setup), "Ready for review");
        await DecideAsync(setup, setup.Reviewer, submission, false, [], []);

        using var employee = fixture.Client(setup.SubjectKey);
        using var anonymous = fixture.Client();
        var path = $"/api/organizations/{setup.Organization.Slug}/employee/inbox";

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync(path, Token)).StatusCode
        );
        var own = await employee.GetFromJsonAsync<PagedResult<GrowthInboxItem>>(path, Token);
        var item = Assert.Single(own!.Items);
        Assert.Equal(GrowthInboxAction.ReviseClaim, item.Action);
        Assert.Equal(setup.Objective.Slug, item.ObjectiveSlug);
        Assert.Equal(setup.Objective.Content.Title, item.Title);
        Assert.Equal(1, own.TotalCount);

        var other = await employee.GetFromJsonAsync<PagedResult<GrowthInboxItem>>(
            $"/api/organizations/{second.Organization.Slug}/employee/inbox",
            Token
        );
        Assert.Empty(other!.Items);
        Assert.Equal(0, other.TotalCount);

        var secondSubmission = await SubmitAsync(second, await AgreeAsync(second), "Second claim");
        await DecideAsync(second, second.Reviewer, secondSubmission, false, [], []);
        var secondInbox = await employee.GetFromJsonAsync<PagedResult<GrowthInboxItem>>(
            $"/api/organizations/{second.Organization.Slug}/employee/inbox",
            Token
        );
        Assert.Equal(second.Objective.Slug, Assert.Single(secondInbox!.Items).ObjectiveSlug);
        own = await employee.GetFromJsonAsync<PagedResult<GrowthInboxItem>>(path, Token);
        Assert.Equal(setup.Objective.Slug, Assert.Single(own!.Items).ObjectiveSlug);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await employee.GetAsync(
                    $"/api/organizations/{unrelated.Organization.Slug}/employee/inbox",
                    Token
                )
            ).StatusCode
        );
    }

    [Fact]
    public async Task Unit_EmployeeInbox_StopsListingPendingWorkWhenApprovalAccessIsRemoved()
    {
        var setup = await SetupAsync();
        var submission = await SubmitAsync(setup, await AgreeAsync(setup), "Pending completion");
        await AssertInboxActionAsync(setup, setup.Reviewer, GrowthInboxAction.ReviewClaim);
        await using var noticeSession = fixture.Services(setup.Reviewer, setup.Organization.Id);
        var notices = noticeSession.GetRequiredService<IMyGrowthNotifications>();
        Assert.Single((await notices.ListAsync(new(), Token)).Items);

        await using var coordinator = fixture.Services(setup.Owner, setup.Organization.Id);
        await coordinator
            .GetRequiredService<IBusinessRoles>()
            .ChangeMemberAsync(setup.Role.Slug, setup.Reviewer, new(false, 1), Token);

        Assert.Empty((await InboxAsync(setup, setup.Reviewer)).Items);
        Assert.Empty((await notices.ListAsync(new(), Token)).Items);
        await using var reviewer = fixture.Services(setup.Reviewer, setup.Organization.Id);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            reviewer
                .GetRequiredService<IAssignedObjectiveReviews>()
                .GetAsync(setup.Objective.Slug, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            DecideAsync(setup, setup.Reviewer, submission, false, [], [])
        );
    }

    [Fact]
    public async Task EmployeeInbox_LeaveAndGrowthActions_PageAndResolveIndependently()
    {
        var setup = await SetupAsync();
        var claim = await SubmitAsync(setup, await AgreeAsync(setup), "Needs revision");
        await DecideAsync(setup, setup.Reviewer, claim, false, [], []);

        var organizationId = setup.Organization.Id;
        await using var assignee = fixture.Services(setup.Owner, organizationId);
        await assignee
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(setup.Owner, new(AbsencePermissions.Approve, true, 0), Token);
        await using var requesterScope = fixture.Services(setup.Reviewer, organizationId);
        var requester = await requesterScope
            .GetRequiredService<IPersonnelDirectory>()
            .FindByUserAsync(setup.Reviewer, Token);
        Assert.NotNull(requester);

        var absences = requesterScope.GetRequiredService<IPersonnelAbsences>();
        const string privateDescription = "Covering colleague has the handover.";
        var start = new DateOnly(2035, 6, 11);
        var leave = await absences.RequestLeaveAsync(
            requester.Slug,
            new(new(start, start, null), true, [setup.Owner], setup.Owner, privateDescription),
            Token
        );

        using var client = fixture.Client(setup.SubjectKey);
        var organization = $"/api/organizations/{setup.Organization.Slug}";
        var path = $"{organization}/employee/inbox";
        var page = (
            await client.GetFromJsonAsync<PagedResult<JsonElement>>($"{path}?pageSize=2", Token)
        )!;
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(
            ["ApproveLeave", "RespondToLeaveCoverage"],
            page.Items.Select(item => item.GetProperty("action").GetString())
        );
        Assert.All(
            page.Items,
            item =>
            {
                Assert.Equal(leave.Id, item.GetProperty("id").GetGuid());
                Assert.DoesNotContain(privateDescription, item.GetRawText());
            }
        );
        var next = (
            await client.GetFromJsonAsync<PagedResult<JsonElement>>(
                $"{path}?pageIndex=1&pageSize=2",
                Token
            )
        )!;
        Assert.Equal("ReviseClaim", Assert.Single(next.Items).GetProperty("action").GetString());

        var detailsPath = $"{organization}/personnel/absences/{leave.Id:D}/assigned-action";
        var details = (await client.GetFromJsonAsync<LeaveInboxDetails>(detailsPath, Token))!;
        Assert.Equal(privateDescription, details.Assignment.Absence.Description);
        Assert.True(details.Assignment.CanApprove);
        Assert.True(details.Assignment.CanCover);
        await using var unrelated = fixture.Services(setup.Replacement, organizationId);
        await Assert.ThrowsAsync<AbsenceNotFoundException>(() =>
            unrelated.GetRequiredService<ILeaveInbox>().GetDetailsAsync(leave.Id, Token)
        );

        var approved = await assignee
            .GetRequiredService<IPersonnelAbsences>()
            .DecideLeaveAsync(leave.Id, new(AbsenceDecision.Accepted, leave.Version), Token);
        var remaining = (await client.GetFromJsonAsync<PagedResult<JsonElement>>(path, Token))!;
        Assert.Equal(2, remaining.TotalCount);
        Assert.Equal(
            ["RespondToLeaveCoverage", "ReviseClaim"],
            remaining.Items.Select(item => item.GetProperty("action").GetString())
        );

        await using var refreshedRequester = fixture.Services(setup.Reviewer, organizationId);
        await refreshedRequester
            .GetRequiredService<IPersonnelAbsences>()
            .CancelLeaveAsync(leave.Id, new(approved.Version), Token);
        using var unavailable = await client.GetAsync(detailsPath, Token);
        Assert.Equal(HttpStatusCode.NotFound, unavailable.StatusCode);
        var afterCancellation = (
            await client.GetFromJsonAsync<PagedResult<JsonElement>>(path, Token)
        )!;
        Assert.Equal(
            "ReviseClaim",
            Assert.Single(afterCancellation.Items).GetProperty("action").GetString()
        );
    }

    private async Task<PagedResult<GrowthInboxItem>> InboxAsync(Setup setup, Guid actor)
    {
        await using var scope = fixture.Services(actor, setup.Organization.Id);
        return await scope.GetRequiredService<IMyGrowthInbox>().ListAsync(new(), Token);
    }

    private async Task AssertInboxActionAsync(Setup setup, Guid actor, GrowthInboxAction action)
    {
        var inbox = await InboxAsync(setup, actor);
        var item = Assert.Single(inbox.Items);
        Assert.Equal(1, inbox.TotalCount);
        Assert.Equal(setup.Objective.Slug, item.ObjectiveSlug);
        Assert.Equal(action, item.Action);
    }
}

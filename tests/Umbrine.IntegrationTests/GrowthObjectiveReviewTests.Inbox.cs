using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;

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

        await using var coordinator = fixture.Services(setup.Owner, setup.Organization.Id);
        await coordinator
            .GetRequiredService<IBusinessRoles>()
            .ChangeMemberAsync(setup.Role.Slug, setup.Reviewer, new(false, 1), Token);

        Assert.Empty((await InboxAsync(setup, setup.Reviewer)).Items);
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

using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class ProjectParticipationTests
{
    [Fact]
    public async Task MyAssignmentRequestHistory_RepeatedWithdrawals_ReturnsOnlyTheRequestedPage()
    {
        var setup = await SetupRequesterAsync("My assignment request history");
        var clock = At(2035, 3);
        await using var scope = RequestServices(setup.Account, setup.Organization, clock);
        var requests = scope.GetRequiredService<IProjectAssignmentRequests>();
        var withdrawn = new List<Guid>();

        // Withdrawal frees the pending slot, so create/withdraw cycles grow history without bound.
        for (var cycle = 0; cycle < 12; cycle++)
        {
            clock.Now = clock.Now.AddMinutes(1);
            var request = await requests.RequestAsync(
                new(new(2035, 3, 2), $"Interviewed candidate {cycle}"),
                Token
            );
            withdrawn.Add((await requests.WithdrawAsync(request.Id, Token)).Id);
        }

        clock.Now = clock.Now.AddMinutes(1);
        var pending = await requests.RequestAsync(
            new(new(2035, 3, 3), "Ran a training session"),
            Token
        );
        var newestFirst = Enumerable.Reverse(withdrawn).ToArray();

        var first = await requests.ListMyHistoryAsync(new(0, 5), Token);
        var last = await requests.ListMyHistoryAsync(new(2, 5), Token);

        Assert.Equal(12, first.TotalCount);
        Assert.Equal(0, first.PageIndex);
        Assert.Equal(5, first.PageSize);
        Assert.Equal(newestFirst.Take(5), first.Items.Select(item => item.Id));
        Assert.All(first.Items, item =>
            Assert.Equal(AssignmentRequestStatus.Withdrawn, item.Status)
        );
        Assert.Equal(12, last.TotalCount);
        Assert.Equal(newestFirst.Skip(10), last.Items.Select(item => item.Id));
        Assert.Equal(pending.Id, Assert.Single(await requests.ListMyPendingAsync(Token)).Id);
        await Assert.ThrowsAsync<InvalidPageException>(() =>
            requests.ListMyHistoryAsync(new(0, 101), Token)
        );
    }

    [Fact]
    public async Task MyAssignmentRequests_ColleagueRequests_AreNeverListed()
    {
        var setup = await SetupRequesterAsync("My assignment requests isolation");
        var clock = At(2035, 3);
        await using var scope = RequestServices(setup.Account, setup.Organization, clock);
        var requests = scope.GetRequiredService<IProjectAssignmentRequests>();
        var colleague = await AddLinkedMemberAsync(scope, "Morgan Vale");
        await using var colleagueScope = RequestServices(colleague, setup.Organization, clock);
        var colleagueRequests = colleagueScope.GetRequiredService<IProjectAssignmentRequests>();

        var mine = await requests.RequestAsync(new(new(2035, 3, 2), "Mentored a new hire"), Token);
        var myWithdrawn = await requests.RequestAsync(
            new(new(2035, 3, 3), "Reviewed onboarding material"),
            Token
        );
        await requests.WithdrawAsync(myWithdrawn.Id, Token);
        var theirs = await colleagueRequests.RequestAsync(
            new(new(2035, 3, 2), "Joined the interview panel"),
            Token
        );
        var theirDeclined = await colleagueRequests.RequestAsync(
            new(new(2035, 3, 4), "Facilitated a workshop"),
            Token
        );
        await requests.DeclineAsync(theirDeclined.Id, new("Covered by Training"), Token);

        var myHistory = await requests.ListMyHistoryAsync(new(), Token);
        var theirHistory = await colleagueRequests.ListMyHistoryAsync(new(), Token);

        Assert.Equal(mine.Id, Assert.Single(await requests.ListMyPendingAsync(Token)).Id);
        Assert.Equal(myWithdrawn.Id, Assert.Single(myHistory.Items).Id);
        Assert.Equal(1, myHistory.TotalCount);
        Assert.Equal(
            theirs.Id,
            Assert.Single(await colleagueRequests.ListMyPendingAsync(Token)).Id
        );
        Assert.Equal(theirDeclined.Id, Assert.Single(theirHistory.Items).Id);
        Assert.Equal(1, theirHistory.TotalCount);
    }

    [Fact]
    public async Task MyAssignmentRequestEndpoints_PendingAndHistoryPage_ServedAndValidated()
    {
        var subject = "my-assignment-history-" + Guid.NewGuid();
        var account = await fixture.Account(subject);
        await using var global = fixture.Services(account.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("My assignment request history HTTP", Token);
        using var client = fixture.Client(subject);
        var path = $"/api/organizations/{organization.Slug}/employee/project-assignment-requests";

        var unlinkedPending = await client.GetFromJsonAsync<ProjectAssignmentRequestItem[]>(
            path + "/pending",
            Token
        );
        var unlinkedHistory = await client.GetFromJsonAsync<
            PagedResult<ProjectAssignmentRequestItem>
        >(path + "/history", Token);

        Assert.NotNull(unlinkedPending);
        Assert.Empty(unlinkedPending);
        Assert.NotNull(unlinkedHistory);
        Assert.Empty(unlinkedHistory.Items);
        Assert.Equal(0, unlinkedHistory.TotalCount);

        var clock = At(2035, 3);
        await using var scope = RequestServices(account.Id, organization.Id, clock);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
            }
        )
            await grants.ChangeAsync(account.Id, new(permission, true, 0), Token);

        await LinkPersonAsync(scope, account.Id, "Riley Chen");
        var requests = scope.GetRequiredService<IProjectAssignmentRequests>();
        var withdrawn = new List<Guid>();
        for (var cycle = 0; cycle < 3; cycle++)
        {
            clock.Now = clock.Now.AddMinutes(1);
            var request = await requests.RequestAsync(
                new(new(2035, 3, 2), $"Interviewed candidate {cycle}"),
                Token
            );
            withdrawn.Add((await requests.WithdrawAsync(request.Id, Token)).Id);
        }

        clock.Now = clock.Now.AddMinutes(1);
        var pending = await requests.RequestAsync(
            new(new(2035, 3, 3), "Ran a training session"),
            Token
        );

        using var invalid = await client.GetAsync(path + "/history?pageSize=101", Token);
        using var removed = await client.GetAsync(path, Token);
        var page = await client.GetFromJsonAsync<PagedResult<ProjectAssignmentRequestItem>>(
            path + "/history?pageIndex=1&pageSize=2",
            Token
        );
        var pendingItems = await client.GetFromJsonAsync<ProjectAssignmentRequestItem[]>(
            path + "/pending",
            Token
        );

        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, removed.StatusCode);
        Assert.NotNull(page);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(1, page.PageIndex);
        Assert.Equal(2, page.PageSize);
        Assert.Equal(withdrawn[0], Assert.Single(page.Items).Id);
        Assert.NotNull(pendingItems);
        Assert.Equal(pending.Id, Assert.Single(pendingItems).Id);
    }
}

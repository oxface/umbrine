using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed partial class ProjectParticipationTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ProjectEnding_RequiresCurrentPreviewAndKeepsReportingHistory()
    {
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Project lifecycle", Token);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                ProjectPermissions.ManageCatalogue,
                ProjectPermissions.ManageAssignments,
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
            }
        )
            await grants.ChangeAsync(owner.Id, new(permission, true, 0), Token);

        var personnel = scope.GetRequiredService<IPeople>();
        var person = await personnel.CreateAsync(new("Riley Chen", null), Token);
        person = await personnel.ApplyAsync(person.Slug, person.Version, Token);
        person = await personnel.LinkAccountAsync(
            person.Slug,
            new(owner.Id, person.Version),
            Token
        );

        var catalogue = scope.GetRequiredService<IProjectCatalogue>();
        var lifecycle = scope.GetRequiredService<IProjectLifecycle>();
        var assignments = scope.GetRequiredService<IProjectAssignments>();
        var account = await catalogue.CreateCustomerAccountAsync(new("Northstar"), Token);
        var project = await catalogue.CreateProjectAsync(new("Atlas", account.Id), Token);
        var abandoned = await catalogue.CreateProjectAsync(new("Boreal", account.Id), Token);
        var startsOn = new DateOnly(2035, 1, 1);
        var earlierEnd = startsOn.AddDays(3);
        var endsOn = startsOn.AddDays(10);

        await assignments.CreateAssignmentAsync(
            project.Id,
            new(person.Id, "Discovery", startsOn, earlierEnd),
            Token
        );
        var open = await assignments.CreateAssignmentAsync(
            project.Id,
            new(person.Id, "Delivery", startsOn, null),
            Token
        );
        var preview = Assert.Single(await lifecycle.PreviewAsync(project.Id, endsOn, Token));
        Assert.Equal(open.Id, preview.AssignmentId);
        Assert.Equal(
            "projects.customer-account.active-projects",
            (
                await Assert.ThrowsAsync<ProjectValidationException>(() =>
                    lifecycle.CloseCustomerAccountAsync(account.Id, Token)
                )
            ).Code
        );

        var later = await assignments.CreateAssignmentAsync(
            project.Id,
            new(person.Id, "Follow-up", startsOn, endsOn.AddDays(1)),
            Token
        );
        await Assert.ThrowsAsync<ProjectLifecycleConflictException>(() =>
            lifecycle.CompleteAsync(
                project.Id,
                new(endsOn, [new(preview.AssignmentId, preview.EndsOn)]),
                Token
            )
        );
        Assert.Equal(
            ProjectStatus.Active,
            (await catalogue.GetCatalogueAsync(Token))
                .Projects.Single(item => item.Id == project.Id)
                .Status
        );

        var confirmed = (await lifecycle.PreviewAsync(project.Id, endsOn, Token))
            .Select(item => new ConfirmedAssignmentEnding(item.AssignmentId, item.EndsOn))
            .ToArray();
        var completed = await lifecycle.CompleteAsync(project.Id, new(endsOn, confirmed), Token);
        Assert.Equal(ProjectStatus.Completed, completed.Status);
        var ended = await assignments.ListAssignmentsAsync(project.Id, Token);
        Assert.Equal(earlierEnd, ended.Single(item => item.Responsibility == "Discovery").EndsOn);
        Assert.Equal(endsOn, ended.Single(item => item.Id == open.Id).EndsOn);
        Assert.Equal(endsOn, ended.Single(item => item.Id == later.Id).EndsOn);
        Assert.Equal(
            project.Id,
            Assert.Single(await assignments.ListMyProjectsForDateAsync(endsOn, Token)).Id
        );
        Assert.Empty(await assignments.ListMyProjectsForDateAsync(endsOn.AddDays(1), Token));
        await Assert.ThrowsAsync<ProjectValidationException>(() =>
            assignments.CreateAssignmentAsync(
                project.Id,
                new(person.Id, "New work", endsOn, null),
                Token
            )
        );

        Assert.Null((await catalogue.GetCatalogueAsync(Token)).CustomerAccounts.Single().ClosedAt);
        var cancelled = await lifecycle.CancelAsync(
            abandoned.Id,
            new(endsOn, "Customer changed direction", []),
            Token
        );
        Assert.Equal(ProjectStatus.Cancelled, cancelled.Status);
        Assert.Equal("Customer changed direction", cancelled.CancellationReason);
        var closed = await lifecycle.CloseCustomerAccountAsync(account.Id, Token);
        Assert.NotNull(closed.ClosedAt);
        Assert.Equal(closed, await lifecycle.CloseCustomerAccountAsync(account.Id, Token));
        await Assert.ThrowsAsync<ProjectValidationException>(() =>
            catalogue.CreateProjectAsync(new("New work", account.Id), Token)
        );
    }

    [Fact]
    public async Task AssignmentRequest_ApprovalIsAtomicAndUsesTheWorkDate()
    {
        var account = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(account.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Assignment requests", Token);
        await using var scope = RequestServices(account.Id, organization.Id, At(2035, 1));
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                ProjectPermissions.ManageCatalogue,
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
            }
        )
            await grants.ChangeAsync(account.Id, new(permission, true, 0), Token);

        var personnel = scope.GetRequiredService<IPeople>();
        var person = await personnel.CreateAsync(new("Riley Chen", null), Token);
        person = await personnel.ApplyAsync(person.Slug, person.Version, Token);
        await personnel.LinkAccountAsync(person.Slug, new(account.Id, person.Version), Token);

        var catalogue = scope.GetRequiredService<IProjectCatalogue>();
        var requests = scope.GetRequiredService<IProjectAssignmentRequests>();
        var assignments = scope.GetRequiredService<IProjectAssignments>();
        var project = await catalogue.CreateProjectAsync(new("Internal Hiring", null), Token);
        var date = new DateOnly(2035, 1, 3);
        var pending = await requests.RequestAsync(new(date, "Interviewed a candidate"), Token);
        Assert.Equal(AssignmentRequestStatus.Pending, pending.Status);
        Assert.Empty(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(scope, "assignment.", Token)
        );
        Assert.Empty(await assignments.ListMyProjectsForDateAsync(date, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => requests.ListPendingAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            requests.ListHistoryAsync(new(), Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            requests.ApproveAsync(pending.Id, new(project.Id, "Interview"), Token)
        );

        await grants.ChangeAsync(
            account.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            Token
        );
        Assert.Equal(pending.Id, Assert.Single(await requests.ListPendingAsync(Token)).Id);
        var assigned = await requests.ApproveAsync(pending.Id, new(project.Id, "Interview"), Token);
        Assert.Equal(AssignmentRequestStatus.Assigned, assigned.Status);
        var approvalNotice = Assert.Single(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(scope, "assignment.", Token)
        );
        Assert.Equal(new WorkflowNoticeKey("assignment.approved", assigned.Id), approvalNotice.Key);
        Assert.Equal(project.Id, assigned.ProjectId);
        Assert.Equal(
            assigned.AssignmentId,
            Assert.Single(await assignments.ListAssignmentsAsync(project.Id, Token)).Id
        );
        Assert.Equal(
            project.Id,
            Assert.Single(await assignments.ListMyProjectsForDateAsync(date, Token)).Id
        );
        Assert.Empty(await assignments.ListMyProjectsForDateAsync(date.AddDays(1), Token));
        await Assert.ThrowsAsync<AssignmentRequestConflictException>(() =>
            requests.ApproveAsync(pending.Id, new(project.Id, "Duplicate"), Token)
        );
        await Assert.ThrowsAsync<AssignmentRequestConflictException>(() =>
            requests.WithdrawAsync(pending.Id, Token)
        );

        var declined = await requests.RequestAsync(new(date, "Second request"), Token);
        declined = await requests.DeclineAsync(
            declined.Id,
            new("Use your current assignment"),
            Token
        );
        Assert.Equal("Use your current assignment", declined.DecisionNote);
        var withdrawn = await requests.RequestAsync(new(date, "Third request"), Token);
        withdrawn = await requests.WithdrawAsync(withdrawn.Id, Token);
        Assert.Equal(AssignmentRequestStatus.Withdrawn, withdrawn.Status);
        Assert.Empty(await requests.ListMyPendingAsync(Token));
        Assert.Equal(3, (await requests.ListMyHistoryAsync(new(), Token)).TotalCount);
        var notices = await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(
            scope,
            "assignment.",
            Token
        );
        Assert.Contains(notices, item =>
            item.Key == new WorkflowNoticeKey("assignment.declined", declined.Id)
        );
        Assert.DoesNotContain(notices, item => item.Key.SubjectId == withdrawn.Id);
    }

    [Fact]
    public async Task AssignmentRequest_SecondPendingForSameWorkDate_RejectedUntilDecided()
    {
        var setup = await SetupRequesterAsync("Pending assignment requests");
        await using var scope = RequestServices(setup.Account, setup.Organization, At(2035, 2));
        var requests = scope.GetRequiredService<IProjectAssignmentRequests>();
        var date = new DateOnly(2035, 2, 4);

        var first = await requests.RequestAsync(new(date, "Mentored a new hire"), Token);
        var duplicate = await Assert.ThrowsAsync<ProjectValidationException>(() =>
            requests.RequestAsync(new(date, "Mentored the same new hire"), Token)
        );
        Assert.Equal("projects.assignment-request.already-pending", duplicate.Code);
        var nextDay = await requests.RequestAsync(
            new(date.AddDays(1), "Interviewed a candidate"),
            Token
        );

        await requests.WithdrawAsync(first.Id, Token);
        var afterWithdrawal = await requests.RequestAsync(new(date, "Mentoring session"), Token);
        await requests.DeclineAsync(afterWithdrawal.Id, new("Use the Mentoring assignment"), Token);
        var afterDecline = await requests.RequestAsync(new(date, "Mentoring follow-up"), Token);
        Assert.Equal(AssignmentRequestStatus.Pending, afterDecline.Status);

        var colleague = await AddLinkedMemberAsync(scope, "Morgan Vale");
        await using var colleagueScope = RequestServices(
            colleague,
            setup.Organization,
            At(2035, 2)
        );
        var colleagueRequest = await colleagueScope
            .GetRequiredService<IProjectAssignmentRequests>()
            .RequestAsync(new(date, "Joined the interview panel"), Token);

        Assert.Equal(
            new HashSet<Guid> { afterDecline.Id, nextDay.Id, colleagueRequest.Id },
            (await requests.ListPendingAsync(Token)).Select(item => item.Id).ToHashSet()
        );
    }

    [Fact]
    public async Task AssignmentRequest_ConcurrentDuplicates_LeaveOnePending()
    {
        var setup = await SetupRequesterAsync("Concurrent assignment requests");
        var firstDate = new DateOnly(2035, 4, 1);

        // Separate request scopes exercise the participation lock and duplicate check together.
        // The partial unique index remains a database backstop; this does not test that path.
        for (var round = 0; round < 4; round++)
        {
            var date = firstDate.AddDays(round);
            await using var first = RequestServices(setup.Account, setup.Organization, At(2035, 4));
            await using var second = RequestServices(
                setup.Account,
                setup.Organization,
                At(2035, 4)
            );
            var outcomes = await Task.WhenAll(
                Task.Run(() => TryRequestAsync(first, date, Token)),
                Task.Run(() => TryRequestAsync(second, date, Token))
            );

            Assert.Single(outcomes, outcome => outcome is null);
            Assert.Single(outcomes, outcome =>
                outcome == "projects.assignment-request.already-pending"
            );
        }

        await using var scope = RequestServices(setup.Account, setup.Organization, At(2035, 4));
        var pending = await scope
            .GetRequiredService<IProjectAssignmentRequests>()
            .ListPendingAsync(Token);
        Assert.Equal(
            Enumerable.Range(0, 4).Select(firstDate.AddDays).ToHashSet(),
            pending.Select(item => item.WorkDate).ToHashSet()
        );
        Assert.Equal(4, pending.Count);
    }

    private static async Task<string?> TryRequestAsync(
        IServiceProvider services,
        DateOnly date,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await services
                .GetRequiredService<IProjectAssignmentRequests>()
                .RequestAsync(new(date, "Facilitated a workshop"), cancellationToken);
            return null;
        }
        catch (ProjectValidationException error)
        {
            return error.Code;
        }
    }

    [Fact]
    public async Task AssignmentRequestHistory_DecidedRequests_PagedNewestFirst()
    {
        var setup = await SetupRequesterAsync("Assignment request history");
        var clock = new MutableClock(new(2035, 3, 1, 9, 0, 0, TimeSpan.Zero));
        await using var scope = RequestServices(setup.Account, setup.Organization, clock);
        var requests = scope.GetRequiredService<IProjectAssignmentRequests>();
        var project = await scope
            .GetRequiredService<IProjectCatalogue>()
            .CreateProjectAsync(new("Mentoring", null), Token);

        async Task<ProjectAssignmentRequestItem> RequestAsync(int day, string description)
        {
            clock.Now = clock.Now.AddMinutes(1);
            return await requests.RequestAsync(new(new(2035, 3, day), description), Token);
        }

        var declined = await RequestAsync(1, "Interviewed a candidate");
        await requests.DeclineAsync(declined.Id, new("Covered by Hiring"), Token);
        var withdrawn = await RequestAsync(2, "Reviewed onboarding material");
        await requests.WithdrawAsync(withdrawn.Id, Token);
        var assigned = await RequestAsync(3, "Mentored a new hire");
        await requests.ApproveAsync(assigned.Id, new(project.Id, "Mentor"), Token);
        var pending = await RequestAsync(4, "Ran a training session");

        var first = await requests.ListHistoryAsync(new(0, 2), Token);
        Assert.Equal(3, first.TotalCount);
        Assert.Equal(0, first.PageIndex);
        Assert.Equal(2, first.PageSize);
        Assert.Equal([assigned.Id, withdrawn.Id], first.Items.Select(item => item.Id));
        Assert.Equal(
            [AssignmentRequestStatus.Assigned, AssignmentRequestStatus.Withdrawn],
            first.Items.Select(item => item.Status)
        );

        var second = await requests.ListHistoryAsync(new(1, 2), Token);
        Assert.Equal(3, second.TotalCount);
        var oldest = Assert.Single(second.Items);
        Assert.Equal(declined.Id, oldest.Id);
        Assert.Equal("Covered by Hiring", oldest.DecisionNote);
        Assert.Equal(pending.Id, Assert.Single(await requests.ListPendingAsync(Token)).Id);
        await Assert.ThrowsAsync<InvalidPageException>(() =>
            requests.ListHistoryAsync(new(0, 101), Token)
        );
    }

    [Fact]
    public async Task AssignmentRequestHistoryEndpoint_PermissionAndPage_Enforced()
    {
        var subject = "assignment-history-" + Guid.NewGuid();
        var account = await fixture.Account(subject);
        await using var global = fixture.Services(account.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Assignment request history HTTP", Token);
        using var client = fixture.Client(subject);
        var path = $"/api/organizations/{organization.Slug}/projects/assignment-requests/history";

        using var denied = await client.GetAsync(path, Token);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        await using var scope = fixture.Services(account.Id, organization.Id);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(account.Id, new(ProjectPermissions.ManageAssignments, true, 0), Token);
        using var invalid = await client.GetAsync(path + "?pageSize=101", Token);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);

        var page = await client.GetFromJsonAsync<PagedResult<ProjectAssignmentRequestItem>>(
            path + "?pageIndex=0&pageSize=10",
            Token
        );
        Assert.NotNull(page);
        Assert.Empty(page.Items);
        Assert.Equal(10, page.PageSize);
        Assert.Equal(0, page.TotalCount);
    }

    private async Task<RequesterSetup> SetupRequesterAsync(
        string organizationName,
        TimeProvider? clock = null
    )
    {
        var account = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(account.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync(organizationName, Token);
        await using var scope = fixture.Services(account.Id, organization.Id, clock: clock);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                ProjectPermissions.ManageCatalogue,
                ProjectPermissions.ManageAssignments,
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
            }
        )
            await grants.ChangeAsync(account.Id, new(permission, true, 0), Token);

        await LinkPersonAsync(scope, account.Id, "Riley Chen");
        return new(account.Id, organization.Id);
    }

    private ServiceProvider RequestServices(
        Guid user,
        Guid organization,
        TimeProvider? clock = null
    ) =>
        fixture.Services(user, organization, clock: clock, configureServices: services =>
            services.AddTimeReportingModule(fixture.ConnectionString)
        );

    private static MutableClock At(int year, int month) =>
        new(new(year, month, 1, 9, 0, 0, TimeSpan.Zero));

    private async Task<Guid> AddLinkedMemberAsync(IServiceProvider owner, string displayName)
    {
        var user = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        var email = $"{Guid.NewGuid():N}@example.test";
        var invitation = await owner
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using (var recipient = fixture.Services(user, null, email))
            await recipient
                .GetRequiredService<IOrganizationInvitations>()
                .AcceptAsync(invitation.Token, Token);

        await LinkPersonAsync(owner, user, displayName);
        return user;
    }

    private static async Task LinkPersonAsync(
        IServiceProvider services,
        Guid user,
        string displayName
    )
    {
        var personnel = services.GetRequiredService<IPeople>();
        var person = await personnel.CreateAsync(new(displayName, null), Token);
        person = await personnel.ApplyAsync(person.Slug, person.Version, Token);
        await personnel.LinkAccountAsync(person.Slug, new(user, person.Version), Token);
    }

    private sealed record RequesterSetup(Guid Account, Guid Organization);

    private sealed class MutableClock(DateTimeOffset now) : TimeProvider
    {
        internal DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}

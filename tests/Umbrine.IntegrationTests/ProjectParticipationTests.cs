using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class ProjectParticipationTests(FoundationFixture fixture)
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
        await using var scope = fixture.Services(account.Id, organization.Id);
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
        await Assert.ThrowsAsync<AccessDeniedException>(() => requests.ListQueueAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            requests.ApproveAsync(pending.Id, new(project.Id, "Interview"), Token)
        );

        await grants.ChangeAsync(
            account.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            Token
        );
        Assert.Equal(pending.Id, Assert.Single(await requests.ListQueueAsync(Token)).Id);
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
        Assert.Equal(3, (await requests.ListMineAsync(Token)).Count);
        var notices = await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(
            scope,
            "assignment.",
            Token
        );
        Assert.Contains(
            notices,
            item => item.Key == new WorkflowNoticeKey("assignment.declined", declined.Id)
        );
        Assert.DoesNotContain(notices, item => item.Key.SubjectId == withdrawn.Id);
    }
}

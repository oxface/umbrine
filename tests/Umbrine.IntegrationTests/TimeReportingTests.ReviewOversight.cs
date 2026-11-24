using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class TimeReportingTests
{
    [Fact]
    public async Task TimeReporting_ReviewOversightAcrossMonths_TracksPendingReviewsAndReviewerAvailability()
    {
        var ownerSubject = Guid.NewGuid().ToString();
        var reviewerSubject = Guid.NewGuid().ToString();
        var otherReviewerSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(ownerSubject);
        var reviewer = await fixture.Account(reviewerSubject);
        var otherReviewer = await fixture.Account(otherReviewerSubject);
        await using var global = fixture.Services(owner.Id, null);
        var access = global.GetRequiredService<IOrganizationAccess>();
        var organization = await access.CreateAsync("Approval oversight", Token);
        var otherOrganization = await access.CreateAsync("Other approval oversight", Token);
        await using var admin = fixture.Services(owner.Id, organization.Id);
        await using var otherAdmin = fixture.Services(owner.Id, otherOrganization.Id);
        var reviewerEmail = await AdmitReviewerAsync(admin, reviewer.Id);
        var otherReviewerEmail = await AdmitReviewerAsync(admin, otherReviewer.Id);
        var author = await LinkPersonAsync(admin, owner.Id, owner.Id, "Riley Reporter");
        var reviewerPerson = await LinkPersonAsync(admin, owner.Id, reviewer.Id, "Morgan Reviewer");
        var otherReviewerPerson = await LinkPersonAsync(
            admin,
            owner.Id,
            otherReviewer.Id,
            "Casey Reviewer"
        );
        using var ownerClient = fixture.Client(ownerSubject);
        using var reviewerClient = fixture.Client(reviewerSubject, reviewerEmail);
        using var otherReviewerClient = fixture.Client(otherReviewerSubject, otherReviewerEmail);
        await SetCsrfAsync(ownerClient);
        await SetCsrfAsync(reviewerClient);

        var path = $"/api/organizations/{organization.Slug}";
        var reporting = $"{path}/time-reporting";
        var oversight = $"{reporting}/coverage/review-oversight";
        using var adminDenied = await ownerClient.GetAsync(oversight, Token);
        using var reviewerDenied = await reviewerClient.GetAsync(oversight, Token);
        Assert.Equal(HttpStatusCode.Forbidden, adminDenied.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, reviewerDenied.StatusCode);
        await ReadAsync<BusinessPermissionGrant>(
            await ownerClient.PutAsJsonAsync(
                $"{path}/business-grants/{owner.Id}",
                new ChangeBusinessGrant(TimeReportingPermissions.ViewCoverage, true, 0),
                Token
            )
        );

        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner.Id, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        await grants.ChangeAsync(
            owner.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            Token
        );
        await otherAdmin
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner.Id, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        var foreign = await otherAdmin
            .GetRequiredService<IProjectCatalogue>()
            .CreateProjectAsync(new("Foreign project", null), Token);

        var recent = DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(-1);
        var recentMonth = new DateOnly(recent.Year, recent.Month, 1);
        var earlierMonth = recentMonth.AddMonths(-1);
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var assignments = admin.GetRequiredService<IProjectAssignments>();
        var north = await catalogue.CreateCustomerAccountAsync(new("North Customer"), Token);
        var south = await catalogue.CreateCustomerAccountAsync(new("South Customer"), Token);
        var atlas = await SetUpProjectAsync("Atlas", reviewerPerson.Id, accountId: north.Id);
        var boreal = await SetUpProjectAsync("Boreal", reviewerPerson.Id, accountId: north.Id);
        var cedar = await catalogue.CreateProjectAsync(new("Cedar", null), Token);
        var delta = await SetUpProjectAsync("Delta", author.Id, reviewerPerson.Id);
        var echo = await SetUpProjectAsync("Echo", otherReviewerPerson.Id, accountId: south.Id);
        var foxtrot = await SetUpProjectAsync(
            "Foxtrot",
            otherReviewerPerson.Id,
            accountId: south.Id
        );

        var first = await SubmitAsync(earlierMonth, await DraftAsync(atlas, earlierMonth));
        var returned = await ReadAsync<TimeEntry>(
            await reviewerClient.PostAsJsonAsync(
                $"{reporting}/reviews/{first.Id}/return",
                new ReturnTimeEntry("Please verify the date.", first.Version),
                Token
            )
        );
        var second = await SubmitAsync(recentMonth, await DraftAsync(atlas, recentMonth));
        await SubmitAsync(earlierMonth, returned);
        await DraftAsync(atlas, recentMonth);
        await SubmitAsync(earlierMonth, await DraftAsync(boreal, earlierMonth));
        await catalogue.ConfigureTimeReportReviewerAsync(
            boreal.Project.Id,
            new(null, reviewerPerson.Id),
            Token
        );
        var fallbackReview = await SubmitAsync(recentMonth, await DraftAsync(delta, recentMonth));

        using var approvalDenied = await ownerClient.PostAsJsonAsync(
            $"{reporting}/reviews/{second.Id}/approve",
            new ApproveTimeEntry(second.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, approvalDenied.StatusCode);
        await admin
            .GetRequiredService<IPeople>()
            .UnlinkAccountAsync(author.Slug, new("Account changed.", author.Version), Token);

        var recentQueue = await ReadAsync<TimeEntry[]>(
            await reviewerClient.GetAsync($"{reporting}/reviews/{recentMonth:yyyy-MM-dd}", Token)
        );
        var secondSubmission = Assert.Single(
            recentQueue.Single(entry => entry.Id == second.Id).History,
            history => history.Action == WorkEntryAction.Submitted
        );
        var summary = await ReadAsync<ProjectReviewOversight>(
            await ownerClient.GetAsync(oversight, Token)
        );
        Assert.Equal(4, summary.PendingEntries);
        Assert.Equal(3, summary.ProjectsWithPendingEntries);
        Assert.Equal(2, summary.ProjectsWithoutReviewer);
        Assert.Equal(4, summary.Projects.TotalCount);
        Assert.DoesNotContain(summary.Projects.Items, row => row.ProjectId == foreign.Id);

        var blocked = summary.Projects.Items[0];
        Assert.Equal(boreal.Project.Id, blocked.ProjectId);
        Assert.True(blocked.MissingReviewer);
        Assert.Equal(1, blocked.PendingEntries);
        var available = Assert.Single(
            summary.Projects.Items,
            row => row.ProjectId == atlas.Project.Id
        );
        Assert.Equal(2, available.PendingEntries);
        Assert.Equal("Morgan Reviewer", available.PrimaryReviewer);
        Assert.Equal(secondSubmission.ActedAt, available.OldestSubmittedAt);
        Assert.True(summary.AsOf >= available.OldestSubmittedAt);

        var fallback = Assert.Single(
            summary.Projects.Items,
            row => row.ProjectId == delta.Project.Id
        );
        Assert.Null(fallback.PrimaryReviewer);
        Assert.Equal("Morgan Reviewer", fallback.SubstituteReviewer);
        Assert.False(fallback.MissingReviewer);
        var missing = await ReadAsync<ProjectReviewOversight>(
            await ownerClient.GetAsync(
                $"{oversight}?issue=MissingReviewer&pageIndex=1&pageSize=1",
                Token
            )
        );
        Assert.Equal(2, missing.Projects.TotalCount);
        Assert.Equal(4, missing.PendingEntries);
        var needsSetup = Assert.Single(missing.Projects.Items);
        Assert.Equal(cedar.Id, needsSetup.ProjectId);
        Assert.Null(needsSetup.OldestSubmittedAt);

        await ReadAsync<TimeEntry>(
            await reviewerClient.PostAsJsonAsync(
                $"{reporting}/reviews/{fallbackReview.Id}/approve",
                new ApproveTimeEntry(fallbackReview.Version),
                Token
            )
        );
        var pendingOnly = await ReadAsync<ProjectReviewOversight>(
            await ownerClient.GetAsync($"{oversight}?issue=Pending", Token)
        );
        Assert.Equal(3, pendingOnly.PendingEntries);
        Assert.Equal(2, pendingOnly.Projects.TotalCount);
        Assert.Equal(
            new[] { boreal.Project.Id, atlas.Project.Id },
            pendingOnly.Projects.Items.Select(row => row.ProjectId)
        );

        await ReadAsync<TimeEntry>(
            await reviewerClient.PostAsJsonAsync(
                $"{reporting}/reviews/{second.Id}/return",
                new ReturnTimeEntry("Please confirm the hours.", second.Version),
                Token
            )
        );
        var overviewPath = $"{reporting}/coverage/project-reviews";
        var periodQuery = $"period=Month&date={recentMonth:yyyy-MM-dd}";
        using var projectReviewerDenied = await reviewerClient.GetAsync(
            $"{overviewPath}/organization?{periodQuery}",
            Token
        );
        Assert.Equal(HttpStatusCode.Forbidden, projectReviewerDenied.StatusCode);
        var mine = await ReadAsync<ProjectReviewOverview>(
            await reviewerClient.GetAsync($"{overviewPath}/mine?{periodQuery}", Token)
        );
        Assert.Equal(
            new[] { atlas.Project.Id, delta.Project.Id },
            mine.Projects.Items.Select(row => row.ProjectId)
        );
        var returnedProject = mine.Projects.Items[0];
        Assert.Equal(1, returnedProject.ReturnedEntries);
        Assert.Equal(0, returnedProject.PendingEntries);
        Assert.False(returnedProject.NoSubmissions);
        Assert.Null(returnedProject.OldestSubmittedAt);
        var reviewedProject = mine.Projects.Items[1];
        Assert.Equal(3, reviewedProject.ApprovedHours);
        Assert.True(reviewedProject.Reviewed);
        Assert.Equal(reviewerPerson.Id, reviewedProject.SubstituteReviewer?.PersonId);
        Assert.Equal("North Customer", mine.Accounts[0].CustomerAccountName);
        Assert.Equal(1, mine.Accounts[0].Projects);

        var otherProjects = await ReadAsync<ProjectReviewOverview>(
            await otherReviewerClient.GetAsync($"{overviewPath}/mine?{periodQuery}", Token)
        );
        Assert.Equal(
            new[] { echo.Project.Id, foxtrot.Project.Id },
            otherProjects.Projects.Items.Select(row => row.ProjectId)
        );
        Assert.All(otherProjects.Projects.Items, row => Assert.True(row.NoSubmissions));
        Assert.Equal("South Customer", Assert.Single(otherProjects.Accounts).CustomerAccountName);

        var organizationOverview = await ReadAsync<ProjectReviewOverview>(
            await ownerClient.GetAsync($"{overviewPath}/organization?{periodQuery}", Token)
        );
        Assert.Equal(6, organizationOverview.Projects.TotalCount);
        Assert.DoesNotContain(
            organizationOverview.Projects.Items,
            row => row.ProjectId == foreign.Id
        );
        var northRollup = Assert.Single(
            organizationOverview.Accounts,
            row => row.CustomerAccountId == north.Id
        );
        Assert.Equal(2, northRollup.Projects);
        Assert.Equal(1, northRollup.ReturnedEntries);
        Assert.Equal(0, northRollup.PendingEntries);
        var returnedOnly = await ReadAsync<ProjectReviewOverview>(
            await ownerClient.GetAsync(
                $"{overviewPath}/organization?{periodQuery}&status=AwaitingResubmission&reviewerPersonId={reviewerPerson.Id}&pageSize=1",
                Token
            )
        );
        Assert.Equal(returnedProject, Assert.Single(returnedOnly.Projects.Items));
        Assert.Equal(1, Assert.Single(returnedOnly.Accounts).Projects);
        var earlierOverview = await ReadAsync<ProjectReviewOverview>(
            await ownerClient.GetAsync(
                $"{overviewPath}/organization?period=Month&date={earlierMonth:yyyy-MM-dd}&status=AwaitingApproval",
                Token
            )
        );
        Assert.Equal(2, earlierOverview.Projects.TotalCount);
        Assert.All(earlierOverview.Projects.Items, row => Assert.NotNull(row.OldestSubmittedAt));

        async Task<(Project Project, ProjectArticle Article)> SetUpProjectAsync(
            string name,
            Guid primary,
            Guid? substitute = null,
            Guid? accountId = null
        )
        {
            var project = await catalogue.CreateProjectAsync(new(name, accountId), Token);
            var article = await catalogue.AddArticleAsync(project.Id, new("Development"), Token);
            await catalogue.ConfigureTimeReportReviewerAsync(
                project.Id,
                new(primary, null, substitute),
                Token
            );
            await assignments.CreateAssignmentAsync(
                project.Id,
                new(author.Id, "Developer", earlierMonth, null),
                Token
            );
            return (project, article);
        }

        async Task<TimeEntry> DraftAsync(
            (Project Project, ProjectArticle Article) project,
            DateOnly month
        ) =>
            await ReadAsync<TimeEntry>(
                await ownerClient.PostAsJsonAsync(
                    $"{reporting}/months/{month:yyyy-MM-dd}/entries",
                    new CreateTimeEntry(
                        month.AddDays(1),
                        project.Project.Id,
                        project.Article.Id,
                        3,
                        false
                    ),
                    Token
                )
            );

        async Task<TimeEntry> SubmitAsync(DateOnly month, TimeEntry entry) =>
            Assert.Single(
                await ReadAsync<TimeEntry[]>(
                    await ownerClient.PostAsJsonAsync(
                        $"{reporting}/months/{month:yyyy-MM-dd}/submit",
                        new TimeEntryBatch([new(entry.Id, entry.Version)]),
                        Token
                    )
                )
            );
    }
}

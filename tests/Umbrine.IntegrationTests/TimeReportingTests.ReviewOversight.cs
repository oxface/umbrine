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
        var owner = await fixture.Account(ownerSubject);
        var reviewer = await fixture.Account(reviewerSubject);
        await using var global = fixture.Services(owner.Id, null);
        var access = global.GetRequiredService<IOrganizationAccess>();
        var organization = await access.CreateAsync("Approval oversight", Token);
        var otherOrganization = await access.CreateAsync("Other approval oversight", Token);
        await using var admin = fixture.Services(owner.Id, organization.Id);
        await using var otherAdmin = fixture.Services(owner.Id, otherOrganization.Id);
        var reviewerEmail = await AdmitReviewerAsync(admin, reviewer.Id);
        var author = await LinkPersonAsync(admin, owner.Id, owner.Id, "Riley Reporter");
        var reviewerPerson = await LinkPersonAsync(admin, owner.Id, reviewer.Id, "Morgan Reviewer");
        using var ownerClient = fixture.Client(ownerSubject);
        using var reviewerClient = fixture.Client(reviewerSubject, reviewerEmail);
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
        var atlas = await SetUpProjectAsync("Atlas", reviewerPerson.Id);
        var boreal = await SetUpProjectAsync("Boreal", reviewerPerson.Id);
        var cedar = await catalogue.CreateProjectAsync(new("Cedar", null), Token);
        var delta = await SetUpProjectAsync("Delta", author.Id, reviewerPerson.Id);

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

        async Task<(Project Project, ProjectArticle Article)> SetUpProjectAsync(
            string name,
            Guid primary,
            Guid? substitute = null
        )
        {
            var project = await catalogue.CreateProjectAsync(new(name, null), Token);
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

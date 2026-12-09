using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class TimeReportingTests
{
    [Fact]
    public async Task Unit_SubmissionByTheProjectsOnlyReviewer_AwaitsReviewerDesignationUntilAnotherIsAdded()
    {
        const string kind = "time.review-designation";
        var ownerSubject = Guid.NewGuid().ToString();
        var reviewerSubject = Guid.NewGuid().ToString();
        var substituteSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(ownerSubject);
        var reviewer = await fixture.Account(reviewerSubject);
        var substitute = await fixture.Account(substituteSubject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Sole reviewer", Token);
        await using var admin = fixture.Services(owner.Id, organization.Id);
        var reviewerEmail = await AdmitReviewerAsync(admin, reviewer.Id);
        var substituteEmail = await AdmitReviewerAsync(admin, substitute.Id);
        var colleague = await LinkPersonAsync(admin, owner.Id, owner.Id, "Riley Colleague");
        var reviewerPerson = await LinkPersonAsync(admin, owner.Id, reviewer.Id, "Morgan Reviewer");
        var substitutePerson = await LinkPersonAsync(
            admin,
            owner.Id,
            substitute.Id,
            "Casey Substitute"
        );
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                ProjectPermissions.ManageCatalogue,
                ProjectPermissions.ManageAssignments,
            }
        )
            await grants.ChangeAsync(owner.Id, new(permission, true, 0), Token);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var month = new DateOnly(today.Year, today.Month, 1).AddMonths(-1);
        var workDate = month.AddDays(7);
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var assignments = admin.GetRequiredService<IProjectAssignments>();
        var atlas = await catalogue.CreateProjectAsync(new("Atlas", null), Token);
        var article = await catalogue.AddArticleAsync(atlas.Id, new("Development"), Token);
        await catalogue.ConfigureTimeReportReviewerAsync(
            atlas.Id,
            new(reviewerPerson.Id, null),
            Token
        );
        foreach (var person in new[] { reviewerPerson, colleague })
            await assignments.CreateAssignmentAsync(
                atlas.Id,
                new(person.Id, "Developer", month, null),
                Token
            );

        using var ownerClient = fixture.Client(ownerSubject);
        using var reviewerClient = fixture.Client(reviewerSubject, reviewerEmail);
        using var substituteClient = fixture.Client(substituteSubject, substituteEmail);
        await SetCsrfAsync(ownerClient);
        await SetCsrfAsync(reviewerClient);
        await SetCsrfAsync(substituteClient);
        await ReadAsync<BusinessPermissionGrant>(
            await ownerClient.PutAsJsonAsync(
                $"/api/organizations/{organization.Slug}/business-grants/{owner.Id}",
                new ChangeBusinessGrant(TimeReportingPermissions.ViewCoverage, true, 0),
                Token
            )
        );
        var reporting = $"/api/organizations/{organization.Slug}/time-reporting";
        var monthPath = $"{reporting}/months/{month:yyyy-MM-dd}";
        var oversight = $"{reporting}/coverage/review-oversight";

        var ownWork = await SubmitAsync(
            reviewerClient,
            new(workDate, atlas.Id, article.Id, 8, false)
        );

        // The sole reviewer cannot approve their own time, so it raises no review notice for them.
        Assert.DoesNotContain(
            await ReportingNoticesAsync(reviewerClient, organization.Slug),
            item => item.Key.Kind == "time.review"
        );
        var colleagueWork = await SubmitAsync(
            ownerClient,
            new(workDate, atlas.Id, article.Id, 8, false)
        );

        Assert.Contains(await ReportingNoticesAsync(reviewerClient, organization.Slug), item =>
            item.Key.Kind == "time.review"
        );

        using var selfApproval = await reviewerClient.PostAsJsonAsync(
            $"{reporting}/reviews/{ownWork.Id:D}/approve",
            new ApproveTimeEntry(ownWork.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, selfApproval.StatusCode);
        Assert.True((await ReadEntryAsync(reviewerClient, ownWork.Id)).AwaitsReviewerDesignation);
        Assert.False(
            (await ReadEntryAsync(ownerClient, colleagueWork.Id)).AwaitsReviewerDesignation
        );

        var flagged = await ReadAsync<ProjectReviewOversight>(
            await ownerClient.GetAsync(oversight, Token)
        );
        var row = Assert.Single(flagged.Projects.Items, item => item.ProjectId == atlas.Id);
        Assert.Equal(2, row.PendingEntries);
        Assert.Equal(1, row.EntriesAwaitingReviewerDesignation);
        Assert.True(row.AwaitsReviewerDesignation);
        Assert.False(row.MissingReviewer);
        Assert.Equal(1, flagged.ProjectsAwaitingReviewerDesignation);
        var filtered = await ReadAsync<ProjectReviewOversight>(
            await ownerClient.GetAsync($"{oversight}?issue=AwaitingReviewerDesignation", Token)
        );
        Assert.Equal(atlas.Id, Assert.Single(filtered.Projects.Items).ProjectId);
        var missing = await ReadAsync<ProjectReviewOversight>(
            await ownerClient.GetAsync($"{oversight}?issue=MissingReviewer", Token)
        );
        Assert.DoesNotContain(missing.Projects.Items, item => item.ProjectId == atlas.Id);

        var notice = Assert.Single(
            await ReportingNoticesAsync(ownerClient, organization.Slug),
            item => item.Key.Kind == kind
        );
        Assert.Equal(atlas.Id, notice.Key.SubjectId);
        Assert.Equal(WorkflowNoticePortal.Projects, notice.Portal);
        Assert.Equal($"/projects/{atlas.Id:D}", notice.Path);
        var stored = await ReadEntryAsync(reviewerClient, ownWork.Id);
        Assert.Equal(
            stored.History.Single(item => item.Action == WorkEntryAction.Submitted).ActedAt,
            notice.ActivityAt
        );
        Assert.DoesNotContain(
            await ReportingNoticesAsync(reviewerClient, organization.Slug),
            item => item.Key.Kind == kind
        );

        await catalogue.ConfigureTimeReportReviewerAsync(
            atlas.Id,
            new(reviewerPerson.Id, reviewerPerson.Id, substitutePerson.Id),
            Token
        );

        Assert.False((await ReadEntryAsync(reviewerClient, ownWork.Id)).AwaitsReviewerDesignation);
        var cleared = await ReadAsync<ProjectReviewOversight>(
            await ownerClient.GetAsync(oversight, Token)
        );
        Assert.False(
            Assert
                .Single(cleared.Projects.Items, item => item.ProjectId == atlas.Id)
                .AwaitsReviewerDesignation
        );
        Assert.Equal(0, cleared.ProjectsAwaitingReviewerDesignation);
        Assert.DoesNotContain(await ReportingNoticesAsync(ownerClient, organization.Slug), item =>
            item.Key.Kind == kind
        );

        // The block ends when a substitute is designated and recurs when that designation is removed.
        await catalogue.ConfigureTimeReportReviewerAsync(
            atlas.Id,
            new(reviewerPerson.Id, reviewerPerson.Id, null, substitutePerson.Id),
            Token
        );

        var recurred = Assert.Single(
            await ReportingNoticesAsync(ownerClient, organization.Slug),
            item => item.Key.Kind == kind
        );
        Assert.NotEqual(notice.Key, recurred.Key);
        Assert.True(recurred.ActivityAt > notice.ActivityAt);
        await catalogue.ConfigureTimeReportReviewerAsync(
            atlas.Id,
            new(reviewerPerson.Id, reviewerPerson.Id, substitutePerson.Id),
            Token
        );

        var approved = await ReadAsync<TimeEntry>(
            await substituteClient.PostAsJsonAsync(
                $"{reporting}/reviews/{ownWork.Id:D}/approve",
                new ApproveTimeEntry(ownWork.Version),
                Token
            )
        );
        Assert.Equal(WorkEntryStatus.Approved, approved.Status);

        async Task<TimeEntry> SubmitAsync(HttpClient client, CreateTimeEntry input)
        {
            var draft = await ReadAsync<TimeEntry>(
                await client.PostAsJsonAsync($"{monthPath}/entries", input, Token)
            );
            return Assert.Single(
                await ReadAsync<TimeEntry[]>(
                    await client.PostAsJsonAsync(
                        $"{monthPath}/submit",
                        new TimeEntryBatch([new(draft.Id, draft.Version)]),
                        Token
                    )
                )
            );
        }

        async Task<TimeEntry> ReadEntryAsync(HttpClient client, Guid id) =>
            Assert.Single(
                (
                    await ReadAsync<TimeReportingMonth>(await client.GetAsync(monthPath, Token))
                ).Entries,
                entry => entry.Id == id
            );
    }
}

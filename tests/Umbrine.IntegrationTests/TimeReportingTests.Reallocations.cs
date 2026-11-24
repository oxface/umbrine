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
    public async Task TimeReporting_LinkedReallocation_AppliesBothSidesAfterEveryProjectReviewsTheRevision()
    {
        var ownerSubject = Guid.NewGuid().ToString();
        var sourceSubject = Guid.NewGuid().ToString();
        var destinationSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(ownerSubject);
        var sourceReviewer = await fixture.Account(sourceSubject);
        var destinationReviewer = await fixture.Account(destinationSubject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Linked reallocations", Token);
        await using var admin = fixture.Services(owner.Id, organization.Id);
        var sourceEmail = await AdmitReviewerAsync(admin, sourceReviewer.Id);
        var destinationEmail = await AdmitReviewerAsync(admin, destinationReviewer.Id);
        var reporterPerson = await LinkPersonAsync(admin, owner.Id, owner.Id, "Riley Reporter");
        var sourcePerson = await LinkPersonAsync(
            admin,
            owner.Id,
            sourceReviewer.Id,
            "Morgan Reviewer"
        );
        var destinationPerson = await LinkPersonAsync(
            admin,
            owner.Id,
            destinationReviewer.Id,
            "Jordan Reviewer"
        );
        using var reporting = fixture.Client(ownerSubject);
        using var reviewingSource = fixture.Client(sourceSubject, sourceEmail);
        using var reviewingDestination = fixture.Client(destinationSubject, destinationEmail);
        await SetCsrfAsync(reporting);
        await SetCsrfAsync(reviewingSource);
        await SetCsrfAsync(reviewingDestination);

        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner.Id, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        await grants.ChangeAsync(
            owner.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            Token
        );
        var access = admin.GetRequiredService<IOrganizationAccess>();
        var calendar = await access.GetWorkingCalendarAsync(Token);
        await access.SaveWorkingCalendarAsync(
            new("UTC", [DayOfWeek.Monday], [], calendar.Version),
            Token
        );

        var root = $"/api/organizations/{organization.Slug}";
        var time = $"{root}/time-reporting";
        foreach (
            var permission in new[]
            {
                TimeReportingPermissions.ManageSettings,
                TimeReportingPermissions.CloseMonths,
                TimeReportingPermissions.ViewCoverage,
            }
        )
            await ReadAsync<BusinessPermissionGrant>(
                await reporting.PutAsJsonAsync(
                    $"{root}/business-grants/{owner.Id}",
                    new ChangeBusinessGrant(permission, true, 0),
                    Token
                )
            );

        await ReadAsync<TimeReportingSettings>(
            await reporting.PutAsJsonAsync(
                $"{time}/settings",
                new SaveTimeReportingSettings(8, [], [], 0),
                Token
            )
        );
        var march = new DateOnly(2026, 3, 1);
        var april = march.AddMonths(1);
        var firstMonday = march.AddDays(1);
        var originalMonth = $"{time}/months/{march:yyyy-MM-dd}";
        var postingMonth = $"{time}/months/{april:yyyy-MM-dd}";
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var assignments = admin.GetRequiredService<IProjectAssignments>();
        var atlas = await ConfigureAsync("Atlas", sourcePerson.Id);
        var development = await catalogue.AddArticleAsync(
            atlas.Project.Id,
            new("Development"),
            Token
        );
        var boreal = await ConfigureAsync("Boreal", destinationPerson.Id);
        var original = await ReportAsync(firstMonday);
        for (var day = firstMonday.AddDays(7); day < april; day = day.AddDays(7))
            await ReportAsync(day);

        var closing = await ReadAsync<ReportingMonthClosing>(
            await reporting.PostAsJsonAsync(
                $"{time}/coverage/people/{reporterPerson.Id}/months/{march:yyyy-MM-dd}/close",
                new CloseReportingMonth(false),
                Token
            )
        );
        var request = new CreateWorkReallocation(
            original.Id,
            boreal.Project.Id,
            boreal.Article.Id,
            2,
            "Move incident work to Boreal."
        );
        using var excessive = await reporting.PostAsJsonAsync(
            $"{postingMonth}/reallocations",
            request with
            {
                Hours = 9,
            },
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, excessive.StatusCode);
        using var sameAttribution = await reporting.PostAsJsonAsync(
            $"{postingMonth}/reallocations",
            request with
            {
                ProjectId = atlas.Project.Id,
                ArticleId = atlas.Article.Id,
            },
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, sameAttribution.StatusCode);

        var draft = await CreateAsync(request);
        Assert.Equal(-2, draft[0].Hours);
        Assert.Equal(2, draft[1].Hours);
        Assert.All(
            draft,
            entry =>
            {
                Assert.Equal(draft[0].Id, entry.Reallocation!.Id);
                Assert.Equal(original.Id, entry.Adjustment!.OriginalEntryId);
                Assert.Equal(firstMonday, entry.WorkDate);
            }
        );
        using var wrongEditor = await reporting.PutAsJsonAsync(
            $"{postingMonth}/adjustments/{draft[0].Id}",
            new ReviseHoursAdjustment(-3, "Invalid split.", draft[0].Version),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, wrongEditor.StatusCode);

        var submitted = await SubmitAsync(postingMonth, draft[0]);
        Assert.Equal(2, submitted.Length);
        Assert.All(submitted, entry => Assert.Equal(WorkEntryStatus.Submitted, entry.Status));
        var sourceCopy = Assert.Single(
            await ReadAsync<TimeEntry[]>(
                await reviewingSource.GetAsync($"{time}/reviews/{april:yyyy-MM-dd}", Token)
            )
        );
        var destinationCopy = Assert.Single(
            await ReadAsync<TimeEntry[]>(
                await reviewingDestination.GetAsync($"{time}/reviews/{april:yyyy-MM-dd}", Token)
            )
        );
        Assert.Equal(draft[0].Id, sourceCopy.Id);
        Assert.Equal(draft[1].Id, destinationCopy.Id);
        using var outOfScope = await reviewingSource.PostAsJsonAsync(
            $"{time}/reviews/{destinationCopy.Id}/approve",
            new ApproveTimeEntry(destinationCopy.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, outOfScope.StatusCode);

        var firstDecision = await ApproveAsync(reviewingSource, sourceCopy);
        Assert.True(firstDecision.Reallocation!.ProjectApproved);
        var waiting = await ReadPostedAsync();
        Assert.All(waiting.Entries, entry => Assert.Equal(WorkEntryStatus.Submitted, entry.Status));
        Assert.Single(waiting.Entries, entry => entry.Reallocation!.ProjectApproved);
        var originalWeek = $"{time}/overtime/weeks/{firstMonday:yyyy-MM-dd}";
        var before = await ReadAsync<OvertimeWeek>(await reporting.GetAsync(originalWeek, Token));
        Assert.Equal(8, before.ActualWorkedHours);
        Assert.Empty(before.Requests);

        const string returnReason = "Move only the incident follow-up time.";
        var returned = await ReadAsync<TimeEntry>(
            await reviewingDestination.PostAsJsonAsync(
                $"{time}/reviews/{destinationCopy.Id}/return",
                new ReturnTimeEntry(returnReason, destinationCopy.Version),
                Token
            )
        );
        Assert.Equal(WorkEntryStatus.Returned, returned.Status);
        var returnedMonth = await ReadPostedAsync();
        Assert.All(
            returnedMonth.Entries,
            entry =>
            {
                Assert.Equal(WorkEntryStatus.Returned, entry.Status);
                Assert.False(entry.Reallocation!.ProjectApproved);
                Assert.Contains(entry.History, item => item.ReturnReason == returnReason);
            }
        );
        var returnedSource = Assert.Single(returnedMonth.Entries, entry => entry.Id == draft[0].Id);
        Assert.Contains(
            returnedSource.History,
            item => item.Action == WorkEntryAction.ReallocationPartApproved
        );
        var revised = await ReadAsync<TimeEntry[]>(
            await reporting.PutAsJsonAsync(
                $"{postingMonth}/reallocations/{returnedSource.Id}",
                new ReviseWorkReallocation(
                    boreal.Project.Id,
                    boreal.Article.Id,
                    1.5m,
                    "Move the follow-up only.",
                    returnedSource.Version
                ),
                Token
            )
        );
        var revision = await SubmitAsync(postingMonth, revised[0]);
        Assert.All(revision, entry => Assert.False(entry.Reallocation!.ProjectApproved));
        await Task.WhenAll(
            ApproveAsync(reviewingSource, revision[0]),
            ApproveAsync(reviewingDestination, revision[1])
        );

        var applied = await ReadPostedAsync();
        Assert.All(applied.Entries, entry => Assert.Equal(WorkEntryStatus.Approved, entry.Status));
        Assert.Equal(
            new[] { -1.5m, 1.5m },
            applied.Entries.Select(entry => entry.Hours).Order().ToArray()
        );
        var originalReport = await ReadAsync<TimeReportingMonth>(
            await reporting.GetAsync(originalMonth, Token)
        );
        Assert.Equal(closing, originalReport.Closing);
        Assert.Equal(
            original.Version,
            originalReport.Entries.Single(entry => entry.Id == original.Id).Version
        );

        var articleDraft = await CreateAsync(
            request with
            {
                ProjectId = atlas.Project.Id,
                ArticleId = development.Id,
                Hours = 1,
            }
        );
        var sameProject = await SubmitAsync(postingMonth, articleDraft[0]);
        var bulk = await ReadAsync<TimeEntry[]>(
            await reviewingSource.PostAsJsonAsync(
                $"{time}/reviews/approve",
                new TimeEntryBatch(
                    sameProject
                        .Select(entry => new TimeEntryVersion(entry.Id, entry.Version))
                        .ToArray()
                ),
                Token
            )
        );
        Assert.Equal(2, bulk.Length);
        Assert.All(bulk, entry => Assert.Equal(WorkEntryStatus.Approved, entry.Status));
        var after = await ReadAsync<OvertimeWeek>(await reporting.GetAsync(originalWeek, Token));
        Assert.Equal(8, after.ActualWorkedHours);
        Assert.Empty(after.Requests);
        var coverage = await ReadAsync<OwnReportingCoverage>(
            await reporting.GetAsync(
                $"{time}/coverage/my?period=Month&date={april:yyyy-MM-dd}",
                Token
            )
        );
        Assert.Equal(0, coverage.Coverage.SubmittedWorkHours);
        using var overdraw = await reporting.PostAsJsonAsync(
            $"{postingMonth}/adjustments",
            new CreateHoursAdjustment(original.Id, -6, "Would make the source negative."),
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, overdraw.StatusCode);

        var discardedDraft = await CreateAsync(
            request with
            {
                Hours = 1,
                Reason = "Draft to discard.",
            }
        );
        using var discard = await reporting.DeleteAsync(
            $"{postingMonth}/entries/{discardedDraft[1].Id}?expectedVersion={discardedDraft[1].Version}",
            Token
        );
        Assert.Equal(HttpStatusCode.NoContent, discard.StatusCode);
        Assert.DoesNotContain(
            (await ReadPostedAsync()).Entries,
            entry => entry.Reallocation?.Id == discardedDraft[0].Id
        );

        async Task<(Project Project, ProjectArticle Article)> ConfigureAsync(
            string name,
            Guid reviewerId
        )
        {
            var project = await catalogue.CreateProjectAsync(new(name, null), Token);
            var article = await catalogue.AddArticleAsync(project.Id, new("Support"), Token);
            await catalogue.ConfigureTimeReportReviewerAsync(
                project.Id,
                new(reviewerId, null),
                Token
            );
            await assignments.CreateAssignmentAsync(
                project.Id,
                new(reporterPerson.Id, "Developer", march, null),
                Token
            );
            return (project, article);
        }

        async Task<TimeEntry> ReportAsync(DateOnly date)
        {
            var entry = await ReadAsync<TimeEntry>(
                await reporting.PostAsJsonAsync(
                    $"{originalMonth}/entries",
                    new CreateTimeEntry(date, atlas.Project.Id, atlas.Article.Id, 8, false),
                    Token
                )
            );
            return await ApproveAsync(
                reviewingSource,
                Assert.Single(await SubmitAsync(originalMonth, entry))
            );
        }

        async Task<TimeEntry[]> CreateAsync(CreateWorkReallocation details) =>
            await ReadAsync<TimeEntry[]>(
                await reporting.PostAsJsonAsync($"{postingMonth}/reallocations", details, Token)
            );

        async Task<TimeEntry[]> SubmitAsync(string monthPath, TimeEntry entry) =>
            await ReadAsync<TimeEntry[]>(
                await reporting.PostAsJsonAsync(
                    $"{monthPath}/submit",
                    new TimeEntryBatch([new(entry.Id, entry.Version)]),
                    Token
                )
            );

        async Task<TimeEntry> ApproveAsync(HttpClient reviewer, TimeEntry entry) =>
            await ReadAsync<TimeEntry>(
                await reviewer.PostAsJsonAsync(
                    $"{time}/reviews/{entry.Id}/approve",
                    new ApproveTimeEntry(entry.Version),
                    Token
                )
            );

        async Task<TimeReportingMonth> ReadPostedAsync() =>
            await ReadAsync<TimeReportingMonth>(await reporting.GetAsync(postingMonth, Token));
    }
}

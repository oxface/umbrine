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
    public async Task TimeReporting_CoverageAcrossMonths_UsesSubmittedWorkAndRequiresCoordinatorGrant()
    {
        var employeeSubject = Guid.NewGuid().ToString();
        var reviewerSubject = Guid.NewGuid().ToString();
        var employee = await fixture.Account(employeeSubject);
        var reviewer = await fixture.Account(reviewerSubject);
        await using var global = fixture.Services(employee.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Time coverage", Token);
        await using var admin = fixture.Services(employee.Id, organization.Id);
        var reviewerEmail = await AdmitReviewerAsync(admin, reviewer.Id);
        var employeePerson = await LinkPersonAsync(
            admin,
            employee.Id,
            employee.Id,
            "Avery Reporter"
        );
        var reviewerPerson = await LinkPersonAsync(
            admin,
            employee.Id,
            reviewer.Id,
            "Morgan Reviewer"
        );
        using var employeeClient = fixture.Client(employeeSubject);
        using var reviewerClient = fixture.Client(reviewerSubject, reviewerEmail);
        await SetCsrfAsync(employeeClient);
        await SetCsrfAsync(reviewerClient);

        var organizationPath = $"/api/organizations/{organization.Slug}";
        var root = $"{organizationPath}/time-reporting";
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                ProjectPermissions.ManageCatalogue,
                ProjectPermissions.ManageAssignments,
            }
        )
            await grants.ChangeAsync(employee.Id, new(permission, true, 0), Token);

        await GrantReportingPermissionAsync(employee.Id, TimeReportingPermissions.ManageSettings);
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var atlas = await catalogue.CreateProjectAsync(new("Atlas", null), Token);
        var article = await catalogue.AddArticleAsync(atlas.Id, new("Development"), Token);
        await catalogue.ConfigureTimeReportReviewerAsync(
            atlas.Id,
            new(reviewerPerson.Id, null),
            Token
        );
        var monday = new DateOnly(2026, 9, 28);
        var assignments = admin.GetRequiredService<IProjectAssignments>();
        await assignments.CreateAssignmentAsync(
            atlas.Id,
            new(employeePerson.Id, "Developer", monday, null),
            Token
        );
        await assignments.CreateAssignmentAsync(
            atlas.Id,
            new(reviewerPerson.Id, "Coordinator", monday, null),
            Token
        );

        await ReadAsync<TimeReportingSettings>(
            await employeeClient.PutAsJsonAsync(
                $"{root}/settings",
                new SaveTimeReportingSettings(
                    40,
                    [new(employeePerson.Id, 20)],
                    [],
                    0,
                    new(new(DayOfWeek.Friday, new(12, 0)), new(3, new(16, 30)))
                ),
                Token
            )
        );
        var access = admin.GetRequiredService<IOrganizationAccess>();
        var calendar = await access.GetWorkingCalendarAsync(Token);
        await access.SaveWorkingCalendarAsync(
            new(
                calendar.TimeZoneId,
                calendar.WorkingDays.ToArray(),
                [new(monday.AddDays(-1), "Weekend holiday", monday)],
                calendar.Version
            ),
            Token
        );

        var september = $"{root}/months/2026-09-01";
        var october = $"{root}/months/2026-10-01";
        var septemberWork = await CreateDraftAsync(september, monday.AddDays(1), 6);
        var septemberSubmitted = await SubmitAsync(september, septemberWork);
        var octoberWork = await CreateDraftAsync(october, monday.AddDays(4), 3);
        var octoberSubmitted = await SubmitAsync(october, octoberWork);
        await ReadAsync<TimeEntry>(
            await reviewerClient.PostAsJsonAsync(
                $"{root}/reviews/{octoberSubmitted.Id}/approve",
                new ApproveTimeEntry(octoberSubmitted.Version),
                Token
            )
        );
        await CreateDraftAsync(september, monday.AddDays(2), 7);
        var returnedDraft = await CreateDraftAsync(october, monday.AddDays(3), 5);
        var returnedSubmission = await SubmitAsync(october, returnedDraft);
        await ReadAsync<TimeEntry>(
            await reviewerClient.PostAsJsonAsync(
                $"{root}/reviews/{returnedSubmission.Id}/return",
                new ReturnTimeEntry("Check the work dates.", returnedSubmission.Version),
                Token
            )
        );

        const string week = "period=Week&date=2026-10-01";
        var own = await employeeClient.GetFromJsonAsync<OwnReportingCoverage>(
            $"{root}/coverage/my?{week}",
            Token
        );
        Assert.Equal(monday, own!.StartsOn);
        Assert.Equal(monday.AddDays(6), own.EndsOn);
        Assert.Equal(16, own.Coverage.ExpectedHours);
        Assert.Equal(9, own.Coverage.SubmittedWorkHours);
        Assert.Equal(7, own.Coverage.UnreportedHours);
        Assert.Equal(ReportingDeadlineStatus.Overdue, own.Coverage.DeadlineStatus);
        Assert.Equal(new DateTimeOffset(2026, 10, 2, 12, 0, 0, TimeSpan.Zero), own.Deadline!.DueAt);

        var month = await employeeClient.GetFromJsonAsync<OwnReportingCoverage>(
            $"{root}/coverage/my?period=Month&date=2026-09-29",
            Token
        );
        Assert.Equal(new DateOnly(2026, 9, 1), month!.StartsOn);
        Assert.Equal(new DateOnly(2026, 9, 30), month.EndsOn);
        Assert.Equal(84, month.Coverage.ExpectedHours);
        Assert.Equal(6, month.Coverage.SubmittedWorkHours);
        Assert.Equal(
            new DateTimeOffset(2026, 9, 27, 16, 30, 0, TimeSpan.Zero),
            month.Deadline!.DueAt
        );

        using var viewerDenied = await reviewerClient.GetAsync(
            $"{root}/coverage/people?{week}",
            Token
        );
        Assert.Equal(HttpStatusCode.Forbidden, viewerDenied.StatusCode);
        using var settingsManagerDenied = await employeeClient.GetAsync(
            $"{root}/coverage/people?{week}",
            Token
        );
        Assert.Equal(HttpStatusCode.Forbidden, settingsManagerDenied.StatusCode);

        await GrantReportingPermissionAsync(reviewer.Id, TimeReportingPermissions.ViewCoverage);
        var coordinator = await reviewerClient.GetFromJsonAsync<OrganizationReportingCoverage>(
            $"{root}/coverage/people?{week}&pageSize=1",
            Token
        );
        Assert.Equal(2, coordinator!.People.TotalCount);
        var reporterRow = Assert.Single(coordinator.People.Items);
        Assert.Equal(employeePerson.Id, reporterRow.PersonId);
        Assert.Equal(own.Coverage, reporterRow.Coverage);

        var nextPage = await reviewerClient.GetFromJsonAsync<OrganizationReportingCoverage>(
            $"{root}/coverage/people?{week}&pageSize=1&pageIndex=99",
            Token
        );
        Assert.Equal(1, nextPage!.People.PageIndex);
        Assert.Equal(reviewerPerson.Id, Assert.Single(nextPage.People.Items).PersonId);

        var estimate = await CreateDraftAsync(october, monday.AddDays(4), 4, isProvisional: true);
        var submittedEstimate = await SubmitAsync(october, estimate);
        var withEstimate = await employeeClient.GetFromJsonAsync<OwnReportingCoverage>(
            $"{root}/coverage/my?{week}",
            Token
        );
        Assert.Equal(13, withEstimate!.Coverage.SubmittedWorkHours);
        Assert.Equal(4, withEstimate.Coverage.SubmittedProvisionalHours);
        Assert.Equal(3, withEstimate.Coverage.UnreportedHours);
        await ReadAsync<TimeEntry[]>(
            await employeeClient.PostAsJsonAsync(
                $"{october}/confirm",
                new TimeEntryBatch([new(submittedEstimate.Id, submittedEstimate.Version)]),
                Token
            )
        );
        var confirmedEstimate = await employeeClient.GetFromJsonAsync<OwnReportingCoverage>(
            $"{root}/coverage/my?{week}",
            Token
        );
        Assert.Equal(13, confirmedEstimate!.Coverage.SubmittedWorkHours);
        Assert.Equal(0, confirmedEstimate.Coverage.SubmittedProvisionalHours);

        var lateDraft = await CreateDraftAsync(october, monday.AddDays(4), 3);
        var late = await SubmitAsync(october, lateDraft);
        var completed = await employeeClient.GetFromJsonAsync<OwnReportingCoverage>(
            $"{root}/coverage/my?{week}",
            Token
        );
        Assert.Equal(WorkEntryStatus.Submitted, late.Status);
        Assert.Equal(0, completed!.Coverage.UnreportedHours);
        Assert.Equal(ReportingDeadlineStatus.CompletedLate, completed.Coverage.DeadlineStatus);
        var octoberReport = await employeeClient.GetFromJsonAsync<TimeReportingMonth>(
            october,
            Token
        );
        Assert.Contains(
            octoberReport!.Entries,
            entry => entry.Id == octoberSubmitted.Id && entry.Status == WorkEntryStatus.Approved
        );

        var boreal = await SubmitOtherProjectAsync("Boreal", reviewerPerson.Id);
        var cygnus = await SubmitOtherProjectAsync("Cygnus", employeePerson.Id);
        var projectCoveragePath = $"{root}/coverage/projects?projectId={atlas.Id}&{week}";
        var atlasCoverage = await ReadAsync<ProjectReportingCoverage>(
            await reviewerClient.GetAsync(projectCoveragePath, Token)
        );
        Assert.Equal(
            new[] { atlas.Id, boreal.ProjectId },
            atlasCoverage.Projects.Select(project => project.Id)
        );
        Assert.Equal(own.Deadline, atlasCoverage.Deadline);
        Assert.Equal(new ProjectReportingHours(3, 13, 16), atlasCoverage.Totals);
        Assert.Equal(
            atlasCoverage.Totals,
            Assert
                .Single(atlasCoverage.People.Items, row => row.PersonId == employeePerson.Id)
                .Hours
        );
        Assert.Equal(
            new ProjectReportingHours(0, 0, 0),
            Assert
                .Single(atlasCoverage.People.Items, row => row.PersonId == reviewerPerson.Id)
                .Hours
        );
        using var otherProjectCoverage = await reviewerClient.GetAsync(
            $"{root}/coverage/projects?projectId={cygnus.ProjectId}&{week}",
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, otherProjectCoverage.StatusCode);

        var approvePath = $"{root}/reviews/approve";
        var selected = new TimeEntryVersion(septemberSubmitted.Id, septemberSubmitted.Version);
        using var unauthorizedBatch = await reviewerClient.PostAsJsonAsync(
            approvePath,
            new TimeEntryBatch([selected, new(cygnus.Id, cygnus.Version)]),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, unauthorizedBatch.StatusCode);
        using var staleBatch = await reviewerClient.PostAsJsonAsync(
            approvePath,
            new TimeEntryBatch([selected, new(boreal.Id, boreal.Version - 1)]),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, staleBatch.StatusCode);
        using var invalidBatch = await reviewerClient.PostAsJsonAsync(
            approvePath,
            new TimeEntryBatch([selected, selected]),
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalidBatch.StatusCode);
        var afterRefusal = await ReadAsync<ProjectReportingCoverage>(
            await reviewerClient.GetAsync(projectCoveragePath, Token)
        );
        Assert.Equal(atlasCoverage.Totals, afterRefusal.Totals);

        var approved = await ReadAsync<TimeEntry[]>(
            await reviewerClient.PostAsJsonAsync(
                approvePath,
                new TimeEntryBatch([selected, new(boreal.Id, boreal.Version)]),
                Token
            )
        );
        Assert.Equal(
            new[] { atlas.Id, boreal.ProjectId },
            approved.Select(entry => entry.ProjectId)
        );
        Assert.All(
            approved,
            entry =>
            {
                Assert.Equal(WorkEntryStatus.Approved, entry.Status);
                Assert.Equal(
                    reviewer.Id,
                    Assert
                        .Single(entry.History, item => item.Action == WorkEntryAction.Approved)
                        .ActorUserId
                );
            }
        );
        var refreshed = await ReadAsync<ProjectReportingCoverage>(
            await reviewerClient.GetAsync(projectCoveragePath, Token)
        );
        Assert.Equal(new ProjectReportingHours(9, 7, 16), refreshed.Totals);

        async Task<TimeEntry> SubmitOtherProjectAsync(string name, Guid reviewerPersonId)
        {
            var project = await catalogue.CreateProjectAsync(new(name, null), Token);
            var reportingArticle = await catalogue.AddArticleAsync(
                project.Id,
                new("Development"),
                Token
            );
            await catalogue.ConfigureTimeReportReviewerAsync(
                project.Id,
                new(reviewerPersonId, null),
                Token
            );
            await assignments.CreateAssignmentAsync(
                project.Id,
                new(employeePerson.Id, "Developer", monday, null),
                Token
            );
            var draft = await ReadAsync<TimeEntry>(
                await employeeClient.PostAsJsonAsync(
                    $"{october}/entries",
                    new CreateTimeEntry(
                        monday.AddDays(4),
                        project.Id,
                        reportingArticle.Id,
                        2,
                        false
                    ),
                    Token
                )
            );
            return await SubmitAsync(october, draft);
        }

        async Task GrantReportingPermissionAsync(Guid userId, string permission) =>
            await ReadAsync<BusinessPermissionGrant>(
                await employeeClient.PutAsJsonAsync(
                    $"{organizationPath}/business-grants/{userId}",
                    new ChangeBusinessGrant(permission, true, 0),
                    Token
                )
            );

        async Task<TimeEntry> CreateDraftAsync(
            string monthPath,
            DateOnly date,
            decimal hours,
            bool isProvisional = false
        ) =>
            await ReadAsync<TimeEntry>(
                await employeeClient.PostAsJsonAsync(
                    $"{monthPath}/entries",
                    new CreateTimeEntry(date, atlas.Id, article.Id, hours, isProvisional),
                    Token
                )
            );

        async Task<TimeEntry> SubmitAsync(string monthPath, TimeEntry draft) =>
            Assert.Single(
                await ReadAsync<TimeEntry[]>(
                    await employeeClient.PostAsJsonAsync(
                        $"{monthPath}/submit",
                        new TimeEntryBatch([new(draft.Id, draft.Version)]),
                        Token
                    )
                )
            );
    }
}

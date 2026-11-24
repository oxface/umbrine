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
    public async Task Overtime_ReportedAcrossProjectsWithAbsence_SeparatesAuthorizationAndPreservesReportedHours()
    {
        var reporterSubject = Guid.NewGuid().ToString();
        var reviewerSubject = Guid.NewGuid().ToString();
        var approverSubject = Guid.NewGuid().ToString();
        var reporter = await fixture.Account(reporterSubject);
        var reviewer = await fixture.Account(reviewerSubject);
        var approver = await fixture.Account(approverSubject);
        await using var global = fixture.Services(reporter.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Overtime", Token);
        await using var admin = fixture.Services(reporter.Id, organization.Id);
        var reviewerEmail = await AdmitReviewerAsync(admin, reviewer.Id);
        var approverEmail = await AdmitReviewerAsync(admin, approver.Id);
        var reporterPerson = await LinkPersonAsync(
            admin,
            reporter.Id,
            reporter.Id,
            "Riley Employee"
        );
        var reviewerPerson = await LinkPersonAsync(
            admin,
            reporter.Id,
            reviewer.Id,
            "Morgan Reviewer"
        );
        var approverPerson = await LinkPersonAsync(
            admin,
            reporter.Id,
            approver.Id,
            "Taylor Approver"
        );

        using var reporting = fixture.Client(reporterSubject);
        using var reviewing = fixture.Client(reviewerSubject, reviewerEmail);
        using var authorizing = fixture.Client(approverSubject, approverEmail);
        await SetCsrfAsync(reporting);
        await SetCsrfAsync(reviewing);
        await SetCsrfAsync(authorizing);

        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            reporter.Id,
            new(ProjectPermissions.ManageCatalogue, true, 0),
            Token
        );
        await grants.ChangeAsync(
            reporter.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            Token
        );
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var assignments = admin.GetRequiredService<IProjectAssignments>();
        var monday = new DateOnly(2026, 9, 28);
        var atlas = await ConfigureAsync("Atlas");
        var boreal = await ConfigureAsync("Boreal");
        var root = $"/api/organizations/{organization.Slug}";
        var time = $"{root}/time-reporting";
        var overtime = $"{time}/overtime";
        var approvalSettings = $"{root}/projects/{atlas.Project.Id}/overtime-approver";
        await ReadAsync<ProjectOvertimeApprover>(
            await reporting.PutAsJsonAsync(
                approvalSettings,
                new ConfigureProjectOvertimeApprover(approverPerson.Id, null),
                Token
            )
        );
        using var wrongConfiguration = await reviewing.PutAsJsonAsync(
            approvalSettings,
            new ConfigureProjectOvertimeApprover(reviewerPerson.Id, approverPerson.Id),
            Token
        );
        Assert.Equal(HttpStatusCode.Forbidden, wrongConfiguration.StatusCode);

        var access = admin.GetRequiredService<IOrganizationAccess>();
        var calendar = await access.GetWorkingCalendarAsync(Token);
        await access.SaveWorkingCalendarAsync(
            new(
                calendar.TimeZoneId,
                calendar.WorkingDays.ToArray(),
                [new(monday.AddDays(1), "Tuesday holiday", null)],
                calendar.Version
            ),
            Token
        );
        await admin
            .GetRequiredService<IPersonnelAbsences>()
            .ReportSicknessAsync(reporterPerson.Slug, new(new(monday, monday, 8), true), Token);

        var atlasWork = await ReportAsync(atlas, monday.AddDays(2), 18);
        var borealWork = await ReportAsync(boreal, monday.AddDays(4), 10);
        await ReportAsync(atlas, monday.AddDays(3), 5, provisional: true);
        var workspacePath = $"{overtime}/weeks/{monday:yyyy-MM-dd}";
        var week = await ReadAsync<OvertimeWeek>(await reporting.GetAsync(workspacePath, Token));
        Assert.Equal(32, week.ExpectedHours);
        Assert.Equal(8, week.AcceptedAbsenceHours);
        Assert.Equal(28, week.ActualWorkedHours);
        Assert.Equal(4, week.ExcessHours);
        Assert.Equal(4, week.UnrequestedHours);
        Assert.Equal(2, week.Candidates.Count);

        using var noApprover = await reporting.PutAsJsonAsync(
            $"{overtime}/requests/{Guid.NewGuid()}",
            new RequestActualOvertime(borealWork.Id, borealWork.Version, 1),
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noApprover.StatusCode);

        var contenders = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var requestBody = new RequestActualOvertime(
            atlasWork.Id,
            atlasWork.Version,
            3,
            "Production incident."
        );
        var attempts = await Task.WhenAll(
            contenders.Select(id =>
                reporting.PutAsJsonAsync($"{overtime}/requests/{id}", requestBody, Token)
            )
        );
        ReportedOvertimeRequest accepted;
        try
        {
            var success = Assert.Single(attempts, response => response.IsSuccessStatusCode);
            accepted = (await success.Content.ReadFromJsonAsync<ReportedOvertimeRequest>(Token))!;
            var refused = Assert.Single(attempts, response => !response.IsSuccessStatusCode);
            Assert.Contains(
                refused.StatusCode,
                new[] { HttpStatusCode.Conflict, HttpStatusCode.UnprocessableEntity }
            );
        }
        finally
        {
            foreach (var attempt in attempts)
                attempt.Dispose();
        }

        var replayed = await ReadAsync<ReportedOvertimeRequest>(
            await reporting.PutAsJsonAsync($"{overtime}/requests/{accepted.Id}", requestBody, Token)
        );
        Assert.Equal(accepted.Id, replayed.Id);
        var remaining = await ReadAsync<OvertimeWeek>(
            await reporting.GetAsync(workspacePath, Token)
        );
        Assert.Equal(1, remaining.UnrequestedHours);
        var second = await ReadAsync<ReportedOvertimeRequest>(
            await reporting.PutAsJsonAsync(
                $"{overtime}/requests/{Guid.NewGuid()}",
                new RequestActualOvertime(atlasWork.Id, atlasWork.Version, 1),
                Token
            )
        );

        var month = "2026-09-01";
        var reviewerQueue = await ReadAsync<ReportedOvertimeRequest[]>(
            await reviewing.GetAsync($"{overtime}/approvals/{month}", Token)
        );
        Assert.Empty(reviewerQueue);
        var approverQueue = await ReadAsync<ReportedOvertimeRequest[]>(
            await authorizing.GetAsync($"{overtime}/approvals/{month}", Token)
        );
        Assert.Equal(2, approverQueue.Length);
        using var reviewerDecision = await reviewing.PostAsJsonAsync(
            $"{overtime}/requests/{accepted.Id}/decision",
            new DecideOvertime(OvertimeStatus.Approved, accepted.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, reviewerDecision.StatusCode);
        using var approverReview = await authorizing.PostAsJsonAsync(
            $"{time}/reviews/{atlasWork.Id}/approve",
            new ApproveTimeEntry(atlasWork.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, approverReview.StatusCode);

        await ReadAsync<TimeEntry[]>(
            await reviewing.PostAsJsonAsync(
                $"{time}/reviews/approve",
                new TimeEntryBatch([
                    new(atlasWork.Id, atlasWork.Version),
                    new(borealWork.Id, borealWork.Version),
                ]),
                Token
            )
        );
        var afterReview = await ReadAsync<OvertimeWeek>(
            await reporting.GetAsync(workspacePath, Token)
        );
        Assert.All(
            afterReview.Requests,
            request => Assert.Equal(OvertimeStatus.Pending, request.Status)
        );

        var firstDecision = await ReadAsync<ReportedOvertimeRequest>(
            await authorizing.PostAsJsonAsync(
                $"{overtime}/requests/{accepted.Id}/decision",
                new DecideOvertime(OvertimeStatus.Approved, accepted.Version),
                Token
            )
        );
        Assert.Equal(OvertimeStatus.Approved, firstDecision.Status);
        using var missingReason = await authorizing.PostAsJsonAsync(
            $"{overtime}/requests/{second.Id}/decision",
            new DecideOvertime(OvertimeStatus.Refused, second.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, missingReason.StatusCode);
        await ReadAsync<ReportedOvertimeRequest>(
            await authorizing.PostAsJsonAsync(
                $"{overtime}/requests/{second.Id}/decision",
                new DecideOvertime(
                    OvertimeStatus.Refused,
                    second.Version,
                    "Outside the agreed support window."
                ),
                Token
            )
        );

        var employeeWeek = await ReadAsync<OvertimeWeek>(
            await reporting.GetAsync(workspacePath, Token)
        );
        var refusedRequest = Assert.Single(
            employeeWeek.Requests,
            request => request.Status == OvertimeStatus.Refused
        );
        Assert.Equal("Outside the agreed support window.", refusedRequest.DecisionReason);
        Assert.Equal(28, employeeWeek.ActualWorkedHours);
        Assert.Equal(0, employeeWeek.UnrequestedHours);
        var timeReport = await ReadAsync<TimeReportingMonth>(
            await reporting.GetAsync($"{time}/months/{month}", Token)
        );
        var unchanged = Assert.Single(timeReport.Entries, entry => entry.Id == atlasWork.Id);
        Assert.Equal(18, unchanged.Hours);
        Assert.Equal(WorkEntryStatus.Approved, unchanged.Status);

        async Task<(Project Project, ProjectArticle Article)> ConfigureAsync(string name)
        {
            var project = await catalogue.CreateProjectAsync(new(name, null), Token);
            var article = await catalogue.AddArticleAsync(project.Id, new("Support"), Token);
            await catalogue.ConfigureTimeReportReviewerAsync(
                project.Id,
                new(reviewerPerson.Id, null),
                Token
            );
            await assignments.CreateAssignmentAsync(
                project.Id,
                new(reporterPerson.Id, "Developer", monday, null),
                Token
            );
            return (project, article);
        }

        async Task<TimeEntry> ReportAsync(
            (Project Project, ProjectArticle Article) project,
            DateOnly workDate,
            decimal hours,
            bool provisional = false
        )
        {
            var monthStart = new DateOnly(workDate.Year, workDate.Month, 1);
            var monthPath = $"{time}/months/{monthStart:yyyy-MM-dd}";
            var draft = await ReadAsync<TimeEntry>(
                await reporting.PostAsJsonAsync(
                    $"{monthPath}/entries",
                    new CreateTimeEntry(
                        workDate,
                        project.Project.Id,
                        project.Article.Id,
                        hours,
                        provisional
                    ),
                    Token
                )
            );
            return Assert.Single(
                await ReadAsync<TimeEntry[]>(
                    await reporting.PostAsJsonAsync(
                        $"{monthPath}/submit",
                        new TimeEntryBatch([new(draft.Id, draft.Version)]),
                        Token
                    )
                )
            );
        }
    }
}

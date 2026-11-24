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
    public async Task TimeReporting_ClosedHoursAdjustment_PreservesCapacityAndRoutesOriginalWeekOvertime()
    {
        var ownerSubject = Guid.NewGuid().ToString();
        var reviewerSubject = Guid.NewGuid().ToString();
        var approverSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(ownerSubject);
        var reviewer = await fixture.Account(reviewerSubject);
        var approver = await fixture.Account(approverSubject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Prior-period adjustments", Token);
        await using var admin = fixture.Services(owner.Id, organization.Id);
        var reviewerEmail = await AdmitReviewerAsync(admin, reviewer.Id);
        var approverEmail = await AdmitReviewerAsync(admin, approver.Id);
        var reporterPerson = await LinkPersonAsync(admin, owner.Id, owner.Id, "Riley Reporter");
        var reviewerPerson = await LinkPersonAsync(admin, owner.Id, reviewer.Id, "Morgan Reviewer");
        var approverPerson = await LinkPersonAsync(admin, owner.Id, approver.Id, "Taylor Approver");
        using var reporting = fixture.Client(ownerSubject);
        using var reviewing = fixture.Client(reviewerSubject, reviewerEmail);
        using var authorizing = fixture.Client(approverSubject, approverEmail);
        await SetCsrfAsync(reporting);
        await SetCsrfAsync(reviewing);
        await SetCsrfAsync(authorizing);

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
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var project = await catalogue.CreateProjectAsync(new("Atlas", null), Token);
        var article = await catalogue.AddArticleAsync(project.Id, new("Support"), Token);
        await catalogue.ConfigureTimeReportReviewerAsync(
            project.Id,
            new(reviewerPerson.Id, null),
            Token
        );
        await ReadAsync<ProjectOvertimeApprover>(
            await reporting.PutAsJsonAsync(
                $"{root}/projects/{project.Id}/overtime-approver",
                new ConfigureProjectOvertimeApprover(approverPerson.Id, null),
                Token
            )
        );
        var march = new DateOnly(2026, 3, 1);
        var april = march.AddMonths(1);
        var may = april.AddMonths(1);
        var workDate = march.AddDays(1);
        var marchPath = $"{time}/months/{march:yyyy-MM-dd}";
        var aprilPath = $"{time}/months/{april:yyyy-MM-dd}";
        await admin
            .GetRequiredService<IProjectAssignments>()
            .CreateAssignmentAsync(
                project.Id,
                new(reporterPerson.Id, "Developer", march, null),
                Token
            );
        var original = await ReportAsync(marchPath, workDate, 8);
        for (var next = workDate.AddDays(7); next < april; next = next.AddDays(7))
            await ReportAsync(marchPath, next, 8);

        var correction = new CreateHoursAdjustment(original.Id, 2, "Omitted incident follow-up.");
        using var beforeClosure = await reporting.PostAsJsonAsync(
            $"{aprilPath}/adjustments",
            correction,
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, beforeClosure.StatusCode);
        var marchClosure = await ReadAsync<ReportingMonthClosing>(
            await reporting.PostAsJsonAsync(ClosePath(march), new CloseReportingMonth(false), Token)
        );
        using var invalidReduction = await reporting.PostAsJsonAsync(
            $"{aprilPath}/adjustments",
            correction with
            {
                Hours = -9,
            },
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalidReduction.StatusCode);
        using var otherPerson = await reviewing.PostAsJsonAsync(
            $"{aprilPath}/adjustments",
            correction,
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, otherPerson.StatusCode);

        var draft = await ReadAsync<TimeEntry>(
            await reporting.PostAsJsonAsync($"{aprilPath}/adjustments", correction, Token)
        );
        Assert.Equal(new(original.Id, april, correction.Reason), draft.Adjustment);
        Assert.Equal(workDate, draft.WorkDate);
        Assert.Equal(2, draft.Hours);
        using var duplicate = await reporting.PostAsJsonAsync(
            $"{aprilPath}/adjustments",
            correction,
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, duplicate.StatusCode);
        using var wrongEditor = await reporting.PutAsJsonAsync(
            $"{aprilPath}/entries/{draft.Id}",
            new ReviseTimeEntry(april, project.Id, article.Id, 2, false, draft.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, wrongEditor.StatusCode);

        var submitted = await SubmitAsync(aprilPath, draft);
        using var unauthorizedApproval = await authorizing.PostAsJsonAsync(
            $"{time}/reviews/{submitted.Id}/approve",
            new ApproveTimeEntry(submitted.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, unauthorizedApproval.StatusCode);

        var returned = await ReadAsync<TimeEntry>(
            await reviewing.PostAsJsonAsync(
                $"{time}/reviews/{submitted.Id}/return",
                new ReturnTimeEntry("Please add the incident reference.", submitted.Version),
                Token
            )
        );
        const string revisedReason = "Incident 42 follow-up.";
        var revised = await ReadAsync<TimeEntry>(
            await reporting.PutAsJsonAsync(
                $"{aprilPath}/adjustments/{draft.Id}",
                new ReviseHoursAdjustment(2, revisedReason, returned.Version),
                Token
            )
        );
        var resubmitted = await SubmitAsync(aprilPath, revised);
        var approved = await ApproveAsync(resubmitted);
        Assert.Equal(WorkEntryStatus.Approved, approved.Status);
        Assert.Contains(approved.History, item => item.CorrectionReason == correction.Reason);
        Assert.Contains(
            approved.History,
            item => item.ReturnReason == "Please add the incident reference."
        );
        Assert.Equal(revisedReason, approved.Adjustment!.Reason);

        var marchReport = await ReadAsync<TimeReportingMonth>(
            await reporting.GetAsync(marchPath, Token)
        );
        var frozen = Assert.Single(marchReport.Entries, entry => entry.Id == original.Id);
        Assert.Equal(original.Hours, frozen.Hours);
        Assert.Equal(original.Version, frozen.Version);
        Assert.True(frozen.IsInClosedMonth);
        Assert.Equal(marchClosure, marchReport.Closing);

        var capacity = await ReadAsync<OwnReportingCoverage>(
            await reporting.GetAsync(
                $"{time}/coverage/my?period=Month&date={april:yyyy-MM-dd}",
                Token
            )
        );
        Assert.Equal(0, capacity.Coverage.SubmittedWorkHours);
        var decisionQueue = await ReadAsync<ReportedOvertimeRequest[]>(
            await authorizing.GetAsync($"{time}/overtime/approvals/{april:yyyy-MM-dd}", Token)
        );
        var overtime = Assert.Single(decisionQueue);
        Assert.Equal(workDate, overtime.WorkDate);
        Assert.Equal(workDate, overtime.WeekStart);
        Assert.Equal(april, overtime.AdjustmentMonth);
        Assert.Equal(2, overtime.Hours);
        Assert.Equal(revisedReason, overtime.Description);
        Assert.Equal(OvertimeStatus.Pending, overtime.Status);
        using var unauthorizedDecision = await reviewing.PostAsJsonAsync(
            $"{time}/overtime/requests/{overtime.Id}/decision",
            new DecideOvertime(OvertimeStatus.Approved, overtime.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, unauthorizedDecision.StatusCode);

        for (var day = april.AddDays(5); day < may; day = day.AddDays(7))
            await ReportAsync(aprilPath, day, 8);

        var peopleCoverage = await ReadAsync<OrganizationReportingCoverage>(
            await reporting.GetAsync(
                $"{time}/coverage/people?period=Month&date={april:yyyy-MM-dd}",
                Token
            )
        );
        var readiness = Assert
            .Single(peopleCoverage.People.Items, item => item.PersonId == reporterPerson.Id)
            .Readiness!;
        Assert.Equal(readiness.ExpectedHours, readiness.ApprovedWorkHours);
        Assert.True(readiness.HasPendingOvertime);

        using var closureBlocked = await reporting.PostAsJsonAsync(
            ClosePath(april),
            new CloseReportingMonth(false),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, closureBlocked.StatusCode);
        await ReadAsync<ReportedOvertimeRequest>(
            await authorizing.PostAsJsonAsync(
                $"{time}/overtime/requests/{overtime.Id}/decision",
                new DecideOvertime(OvertimeStatus.Approved, overtime.Version),
                Token
            )
        );
        await ReadAsync<ReportingMonthClosing>(
            await reporting.PostAsJsonAsync(ClosePath(april), new CloseReportingMonth(false), Token)
        );

        var mayPath = $"{time}/months/{may:yyyy-MM-dd}";
        var reduction = await ReadAsync<TimeEntry>(
            await reporting.PostAsJsonAsync(
                $"{mayPath}/adjustments",
                correction with
                {
                    Hours = -1,
                    Reason = "Remove a duplicate hour.",
                },
                Token
            )
        );
        await ApproveAsync(await SubmitAsync(mayPath, reduction));
        var week = await ReadAsync<OvertimeWeek>(
            await reporting.GetAsync($"{time}/overtime/weeks/{workDate:yyyy-MM-dd}", Token)
        );
        Assert.Equal(9, week.ActualWorkedHours);
        Assert.Single(week.Requests);

        string ClosePath(DateOnly month) =>
            $"{time}/coverage/people/{reporterPerson.Id}/months/{month:yyyy-MM-dd}/close";

        async Task<TimeEntry> ReportAsync(string monthPath, DateOnly date, decimal hours)
        {
            var record = await ReadAsync<TimeEntry>(
                await reporting.PostAsJsonAsync(
                    $"{monthPath}/entries",
                    new CreateTimeEntry(date, project.Id, article.Id, hours, false),
                    Token
                )
            );
            return await ApproveAsync(await SubmitAsync(monthPath, record));
        }

        async Task<TimeEntry> SubmitAsync(string monthPath, TimeEntry entry) =>
            Assert.Single(
                await ReadAsync<TimeEntry[]>(
                    await reporting.PostAsJsonAsync(
                        $"{monthPath}/submit",
                        new TimeEntryBatch([new(entry.Id, entry.Version)]),
                        Token
                    )
                )
            );

        async Task<TimeEntry> ApproveAsync(TimeEntry entry) =>
            await ReadAsync<TimeEntry>(
                await reviewing.PostAsJsonAsync(
                    $"{time}/reviews/{entry.Id}/approve",
                    new ApproveTimeEntry(entry.Version),
                    Token
                )
            );
    }
}

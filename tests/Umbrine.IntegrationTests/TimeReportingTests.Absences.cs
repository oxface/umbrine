using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class TimeReportingTests
{
    [Fact]
    public async Task TimeReporting_OngoingSicknessAtCutoff_ProjectsWorkingDaysAndPreservesOnTimeCoverage()
    {
        var subject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(subject);
        var cutoff = new DateTimeOffset(2026, 9, 30, 12, 0, 0, TimeSpan.Zero);
        var clock = new ReportingTestClock(cutoff.AddMinutes(-1));
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Sickness reporting cutoff", Token);
        await using var admin = fixture.Services(owner.Id, organization.Id, clock: clock);
        var person = await LinkPersonAsync(admin, owner.Id, owner.Id, "Riley Employee");
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner.Id, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var project = await catalogue.CreateProjectAsync(new("Internal time", null), Token);
        var article = await catalogue.AddArticleAsync(project.Id, new("Sickness"), Token);
        var access = admin.GetRequiredService<IOrganizationAccess>();
        var calendar = await access.GetWorkingCalendarAsync(Token);
        var thursday = new DateOnly(2026, 10, 1);
        var friday = thursday.AddDays(1);
        await access.SaveWorkingCalendarAsync(
            new(
                "UTC",
                calendar.WorkingDays.ToArray(),
                [new(thursday, "Holiday", null)],
                calendar.Version
            ),
            Token
        );

        await using var application = fixture.Application.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock))
        );
        using var employee = application.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );
        employee.DefaultRequestHeaders.Add("Test-Subject", subject);
        await SetCsrfAsync(employee);
        await ReadAsync<BusinessPermissionGrant>(
            await employee.PutAsJsonAsync(
                $"/api/organizations/{organization.Slug}/business-grants/{owner.Id}",
                new ChangeBusinessGrant(TimeReportingPermissions.ManageSettings, true, 0),
                Token
            )
        );
        var root = $"/api/organizations/{organization.Slug}/time-reporting";
        await ReadAsync<TimeReportingSettings>(
            await employee.PutAsJsonAsync(
                $"{root}/settings",
                new SaveTimeReportingSettings(
                    40,
                    [],
                    [new(AbsenceReportingCategory.Sickness, project.Id, article.Id)],
                    0,
                    new(new(DayOfWeek.Wednesday, new(12, 0)), null, ReminderLeadHours: 1)
                ),
                Token
            )
        );

        var absences = admin.GetRequiredService<IPersonnelAbsences>();
        var monday = thursday.AddDays(-3);
        var reported = await absences.ReportSicknessAsync(
            person.Slug,
            new(new(monday.AddDays(1), null, null), true),
            Token
        );
        var absence = await absences.CorrectSicknessAsync(
            reported.Id,
            new(new(monday, null, null), true, reported.Version),
            Token
        );
        var octoberPath = $"{root}/months/{thursday:yyyy-MM-dd}";
        var coveragePath = $"{root}/coverage/my?period=Week&date={monday:yyyy-MM-dd}";
        var before = (
            await employee.GetFromJsonAsync<OwnReportingCoverage>(coveragePath, Token)
        )!.Coverage;
        Assert.Equal(24, before.AcceptedAbsenceHours);
        Assert.Equal(ReportingDeadlineStatus.Due, before.DeadlineStatus);
        Assert.Empty(
            (await employee.GetFromJsonAsync<TimeReportingMonth>(octoberPath, Token))!.Entries
        );

        var reminder = Assert.Single(
            await ReportingNoticesAsync(employee, organization.Slug),
            item => item.DueAt == cutoff
        );
        Assert.Equal("time.weekly-deadline", reminder.Key.Kind);
        // The account link and deadline rules were recorded after the one-hour reminder time.
        Assert.Equal(cutoff.AddMinutes(-1), reminder.ActivityAt);
        Assert.Equal("/time-reporting?month=2026-10-01", reminder.Path);
        clock.Now = cutoff.AddHours(-2);
        Assert.DoesNotContain(await ReportingNoticesAsync(employee, organization.Slug), item =>
            item.DueAt == cutoff
        );

        clock.Now = cutoff;
        var projected = Assert.Single(
            (await employee.GetFromJsonAsync<TimeReportingMonth>(octoberPath, Token))!.Entries
        );
        Assert.Equal(friday, projected.WorkDate);
        Assert.Equal(8, projected.Hours);
        Assert.True(projected.IsProvisional);
        Assert.Equal(WorkEntryStatus.SourceAccepted, projected.Status);
        var onTime = (
            await employee.GetFromJsonAsync<OwnReportingCoverage>(coveragePath, Token)
        )!.Coverage;
        Assert.Equal(32, onTime.AcceptedAbsenceHours);
        Assert.Equal(ReportingDeadlineStatus.Complete, onTime.DeadlineStatus);

        Assert.DoesNotContain(await ReportingNoticesAsync(employee, organization.Slug), item =>
            item.DueAt == cutoff
        );

        clock.Now = cutoff.AddDays(3);
        await absences.CorrectSicknessAsync(
            absence.Id,
            new(new(monday, friday, null), true, absence.Version),
            Token
        );
        var reconciled = Assert.Single(
            (await employee.GetFromJsonAsync<TimeReportingMonth>(octoberPath, Token))!.Entries
        );
        Assert.Equal(projected.Id, reconciled.Id);
        Assert.False(reconciled.IsProvisional);
        Assert.Equal(
            onTime,
            (await employee.GetFromJsonAsync<OwnReportingCoverage>(coveragePath, Token))!.Coverage
        );
    }

    private sealed class ReportingTestClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task TimeReporting_LeaveDecisions_UpdateDurableEntriesAlongsideSickness()
    {
        var ownerSubject = Guid.NewGuid().ToString();
        var colleagueSubject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(ownerSubject);
        var colleague = await fixture.Account(colleagueSubject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Absence reporting", Token);
        await using var admin = fixture.Services(owner.Id, organization.Id);
        var colleagueEmail = await AdmitReviewerAsync(admin, colleague.Id);
        var employee = await LinkPersonAsync(admin, owner.Id, owner.Id, "Riley Employee");
        var reviewer = await LinkPersonAsync(admin, owner.Id, colleague.Id, "Morgan Reviewer");

        using var employeeClient = fixture.Client(ownerSubject);
        using var colleagueClient = fixture.Client(colleagueSubject, colleagueEmail);
        await SetCsrfAsync(employeeClient);
        await SetCsrfAsync(colleagueClient);
        var root = $"/api/organizations/{organization.Slug}/time-reporting";
        var settingsPath = $"{root}/settings";
        using var refused = await employeeClient.GetAsync(settingsPath, Token);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);

        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner.Id, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        await ReadAsync<BusinessPermissionGrant>(
            await employeeClient.PutAsJsonAsync(
                $"/api/organizations/{organization.Slug}/business-grants/{owner.Id}",
                new ChangeBusinessGrant(TimeReportingPermissions.ManageSettings, true, 0),
                Token
            )
        );
        await grants.ChangeAsync(colleague.Id, new(AbsencePermissions.Approve, true, 0), Token);

        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var internalProject = await catalogue.CreateProjectAsync(
            new("Internal absence", null),
            Token
        );
        var sicknessArticle = await catalogue.AddArticleAsync(
            internalProject.Id,
            new("Sickness"),
            Token
        );
        var leaveArticle = await catalogue.AddArticleAsync(
            internalProject.Id,
            new("Unpaid leave"),
            Token
        );
        await catalogue.ConfigureTimeReportReviewerAsync(
            internalProject.Id,
            new(reviewer.Id, null),
            Token
        );

        var customer = await catalogue.CreateCustomerAccountAsync(new("Outside Company"), Token);
        var externalProject = await catalogue.CreateProjectAsync(
            new("External work", customer.Id),
            Token
        );
        var externalArticle = await catalogue.AddArticleAsync(
            externalProject.Id,
            new("Work"),
            Token
        );

        var current = (
            await employeeClient.GetFromJsonAsync<TimeReportingMonth>(
                $"{root}/months/current",
                Token
            )
        )!;
        var month = current.Month.AddMonths(1);
        var monday = month.AddDays(((int)DayOfWeek.Monday - (int)month.DayOfWeek + 7) % 7);
        var sunday = monday.AddDays(-1);
        var thursday = monday.AddDays(3);
        var friday = monday.AddDays(4);
        var monthPath = $"{root}/months/{month:yyyy-MM-dd}";
        var access = admin.GetRequiredService<IOrganizationAccess>();
        var calendar = await access.GetWorkingCalendarAsync(Token);
        await access.SaveWorkingCalendarAsync(
            new(
                calendar.TimeZoneId,
                calendar.WorkingDays.ToArray(),
                [new(sunday, "Weekend holiday", monday), new(thursday, "Thursday holiday", null)],
                calendar.Version
            ),
            Token
        );

        var employeeAbsences = admin.GetRequiredService<IPersonnelAbsences>();
        var sickness = await employeeAbsences.ReportSicknessAsync(
            employee.Slug,
            new(new(sunday, thursday, null), true),
            Token
        );
        var unmapped = (
            await employeeClient.GetFromJsonAsync<TimeReportingMonth>(monthPath, Token)
        )!;
        Assert.True(unmapped.HasUnmappedAbsence);
        Assert.Empty(unmapped.Entries);

        var setup = (
            await employeeClient.GetFromJsonAsync<TimeReportingSettingsWorkspace>(
                settingsPath,
                Token
            )
        )!;
        Assert.Equal(40, setup.Settings.DefaultWeeklyHours);
        Assert.Equal(internalProject.Id, Assert.Single(setup.InternalProjects).Id);
        var request = new SaveTimeReportingSettings(
            40,
            [],
            [
                new(AbsenceReportingCategory.Sickness, internalProject.Id, sicknessArticle.Id),
                new(AbsenceReportingCategory.UnpaidLeave, internalProject.Id, leaveArticle.Id),
            ],
            setup.Settings.Version
        );
        using var invalidDestination = await employeeClient.PutAsJsonAsync(
            settingsPath,
            request with
            {
                Mappings =
                [
                    new(AbsenceReportingCategory.Sickness, externalProject.Id, externalArticle.Id),
                ],
            },
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalidDestination.StatusCode);
        var saved = await ReadAsync<TimeReportingSettings>(
            await employeeClient.PutAsJsonAsync(settingsPath, request, Token)
        );
        using var stale = await employeeClient.PutAsJsonAsync(settingsPath, request, Token);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        var reported = (
            await employeeClient.GetFromJsonAsync<TimeReportingMonth>(monthPath, Token)
        )!;
        Assert.False(reported.HasUnmappedAbsence);
        Assert.Equal(
            new[] { monday.AddDays(1), monday.AddDays(2) },
            reported.Entries.Select(entry => entry.WorkDate)
        );
        Assert.Equal(16, reported.Entries.Sum(entry => entry.Hours));
        Assert.All(reported.Entries, entry =>
        {
            Assert.Equal(WorkEntryStatus.SourceAccepted, entry.Status);
            Assert.Equal(internalProject.Id, entry.ProjectId);
            Assert.Equal(sicknessArticle.Id, entry.ArticleId);
            Assert.Equal(
                new(sickness.Id, AbsenceReportingCategory.Sickness, true),
                entry.AbsenceSource
            );
        });

        var personnelPath = $"/api/organizations/{organization.Slug}/personnel";
        var requestsPath = $"{personnelPath}/people/{employee.Slug}/absences/leave";
        var leaveRequest = new RequestLeave(
            new(friday, friday, 2),
            false,
            [colleague.Id],
            colleague.Id,
            "Private handover"
        );
        var leave = await ReadAsync<AbsenceDetail>(
            await employeeClient.PostAsJsonAsync(requestsPath, leaveRequest, Token)
        );
        await AssertStoredLeaveAsync(organization.Id, leave);
        var withPending = (
            await employeeClient.GetFromJsonAsync<TimeReportingMonth>(monthPath, Token)
        )!;
        var pending = Assert.Single(withPending.Entries, entry =>
            entry.AbsenceSource?.AbsenceId == leave.Id
        );
        Assert.Equal(WorkEntryStatus.LeavePending, pending.Status);
        Assert.Equal(2, pending.Hours);
        var coveragePath = $"{root}/coverage/my?period=Month&date={month:yyyy-MM-dd}";
        var pendingCoverage = (
            await employeeClient.GetFromJsonAsync<OwnReportingCoverage>(coveragePath, Token)
        )!.Coverage;
        Assert.Equal(16, pendingCoverage.AcceptedAbsenceHours);
        Assert.Equal(2, pendingCoverage.PendingLeaveHours);
        Assert.Equal(pendingCoverage.ExpectedHours - 16, pendingCoverage.UnreportedHours);

        var leavePath = $"{personnelPath}/absences/{leave.Id}";
        using var noReason = await colleagueClient.PostAsJsonAsync(
            $"{leavePath}/leave-decision",
            new DecideLeave(AbsenceDecision.Declined, leave.Version, "   "),
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noReason.StatusCode);
        await AssertStoredLeaveAsync(organization.Id, leave);

        const string approvalNote = "The handover plan works.";
        var approved = await ReadAsync<AbsenceDetail>(
            await colleagueClient.PostAsJsonAsync(
                $"{leavePath}/leave-decision",
                new DecideLeave(AbsenceDecision.Accepted, leave.Version, $"  {approvalNote}  "),
                Token
            )
        );
        Assert.Equal(AbsenceStatus.Pending, approved.Status);
        Assert.Equal(approvalNote, Assert.Single(approved.ApprovalDecisions!).Description);
        await AssertStoredLeaveAsync(organization.Id, approved);
        var confirmed = await ReadAsync<AbsenceDetail>(
            await colleagueClient.PostAsJsonAsync(
                $"{leavePath}/coverage-decision",
                new DecideAbsence(AbsenceDecision.Accepted, approved.Version),
                Token
            )
        );
        Assert.Equal(AbsenceStatus.Confirmed, confirmed.Status);
        await AssertStoredLeaveAsync(organization.Id, confirmed);
        var acceptedCoverage = (
            await employeeClient.GetFromJsonAsync<OwnReportingCoverage>(coveragePath, Token)
        )!.Coverage;
        Assert.Equal(18, acceptedCoverage.AcceptedAbsenceHours);
        Assert.Equal(0, acceptedCoverage.PendingLeaveHours);
        Assert.Equal(pendingCoverage.UnreportedHours - 2, acceptedCoverage.UnreportedHours);

        var overrideRequest = request with
        {
            PersonalTargets = [new(employee.Id, 20)],
            ExpectedVersion = saved.Version,
        };
        await ReadAsync<TimeReportingSettings>(
            await employeeClient.PutAsJsonAsync(settingsPath, overrideRequest, Token)
        );
        var nextMonth = (
            await employeeClient.GetFromJsonAsync<TimeReportingMonth>(monthPath, Token)
        )!;
        var repeated = (
            await employeeClient.GetFromJsonAsync<TimeReportingMonth>(monthPath, Token)
        )!;
        Assert.Equal(3, nextMonth.Entries.Count);
        Assert.Equal(
            nextMonth.Entries.Select(entry => entry.Id),
            repeated.Entries.Select(entry => entry.Id)
        );
        Assert.Equal(
            reported.Entries.Select(entry => entry.Id),
            nextMonth.Entries.Take(2).Select(entry => entry.Id)
        );
        Assert.All(nextMonth.Entries.Take(2), entry => Assert.Equal(4, entry.Hours));

        var leaveEntry = nextMonth.Entries[^1];
        Assert.Equal(pending.Id, leaveEntry.Id);
        Assert.Equal(friday, leaveEntry.WorkDate);
        Assert.Equal(2, leaveEntry.Hours);
        Assert.Equal(leaveArticle.Id, leaveEntry.ArticleId);
        Assert.Equal(WorkEntryStatus.SourceAccepted, leaveEntry.Status);
        Assert.Equal(
            new(leave.Id, AbsenceReportingCategory.UnpaidLeave, false),
            leaveEntry.AbsenceSource
        );
        var reviews = await colleagueClient.GetFromJsonAsync<TimeEntry[]>(
            $"{root}/reviews/{month:yyyy-MM-dd}",
            Token
        );
        Assert.Empty(reviews!);

        using var submit = await employeeClient.PostAsJsonAsync(
            $"{monthPath}/submit",
            new TimeEntryBatch([new(leaveEntry.Id, leaveEntry.Version)]),
            Token
        );
        Assert.Equal(HttpStatusCode.NotFound, submit.StatusCode);

        var secondDate = friday.AddDays(1);
        var second = await ReadAsync<AbsenceDetail>(
            await employeeClient.PostAsJsonAsync(
                requestsPath,
                leaveRequest with
                {
                    Period = new(secondDate, secondDate, 3),
                },
                Token
            )
        );
        const string rejectionNote = "The requested handover date is unavailable.";
        var secondPath = $"{personnelPath}/absences/{second.Id}";
        var rejected = await ReadAsync<AbsenceDetail>(
            await colleagueClient.PostAsJsonAsync(
                $"{secondPath}/leave-decision",
                new DecideLeave(AbsenceDecision.Declined, second.Version, rejectionNote),
                Token
            )
        );
        Assert.Equal(AbsenceStatus.Rejected, rejected.Status);
        await AssertStoredLeaveAsync(organization.Id, rejected);
        var requesterCopy = (
            await employeeClient.GetFromJsonAsync<AbsenceDetail>(secondPath, Token)
        )!;
        var decision = Assert.Single(requesterCopy.ApprovalDecisions!);
        Assert.Equal(colleague.Id, decision.UserId);
        Assert.Equal(rejectionNote, decision.Description);
        var updated = (
            await employeeClient.GetFromJsonAsync<TimeReportingMonth>(monthPath, Token)
        )!;
        Assert.Equal(
            WorkEntryStatus.LeaveRejected,
            Assert
                .Single(updated.Entries, entry => entry.AbsenceSource?.AbsenceId == second.Id)
                .Status
        );
        var priorDate = new DateOnly(2026, 9, 29);
        var lateSettings = (
            await employeeClient.GetFromJsonAsync<TimeReportingSettingsWorkspace>(
                settingsPath,
                Token
            )
        )!.Settings;
        await ReadAsync<TimeReportingSettings>(
            await employeeClient.PutAsJsonAsync(
                settingsPath,
                new SaveTimeReportingSettings(
                    1,
                    [],
                    request.Mappings,
                    lateSettings.Version,
                    new(null, new(3, new(16, 30)))
                ),
                Token
            )
        );
        await employeeAbsences.ReportSicknessAsync(
            employee.Slug,
            new(new(priorDate, priorDate, 8), true),
            Token
        );
        var lateCoverage = (
            await employeeClient.GetFromJsonAsync<OwnReportingCoverage>(
                $"{root}/coverage/my?period=Month&date={priorDate:yyyy-MM-dd}",
                Token
            )
        )!.Coverage;
        Assert.Equal(8, lateCoverage.AcceptedAbsenceHours);
        Assert.Equal(ReportingDeadlineStatus.CompletedLate, lateCoverage.DeadlineStatus);

        var openCoverage = (
            await employeeClient.GetFromJsonAsync<OwnReportingCoverage>(coveragePath, Token)
        )!.Coverage;
        var provisionalDate = friday.AddDays(7);
        var pendingAtClosure = await ReadAsync<AbsenceDetail>(
            await employeeClient.PostAsJsonAsync(
                requestsPath,
                leaveRequest with
                {
                    Period = new(provisionalDate, provisionalDate, openCoverage.UnreportedHours),
                },
                Token
            )
        );
        var closePath = $"{root}/coverage/people/{employee.Id:D}/months/{month:yyyy-MM-dd}/close";
        using var closeWithoutGrant = await employeeClient.PostAsJsonAsync(
            closePath,
            new CloseReportingMonth(true),
            Token
        );
        Assert.Equal(HttpStatusCode.Forbidden, closeWithoutGrant.StatusCode);
        await ReadAsync<BusinessPermissionGrant>(
            await employeeClient.PutAsJsonAsync(
                $"/api/organizations/{organization.Slug}/business-grants/{owner.Id}",
                new ChangeBusinessGrant(TimeReportingPermissions.CloseMonths, true, 0),
                Token
            )
        );
        using var closeWithoutProvisional = await employeeClient.PostAsJsonAsync(
            closePath,
            new CloseReportingMonth(false),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, closeWithoutProvisional.StatusCode);

        using var selfClosure = await employeeClient.PostAsJsonAsync(
            closePath,
            new CloseReportingMonth(true),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, selfClosure.StatusCode);
        foreach (var grantee in new[] { owner.Id, colleague.Id })
            await ReadAsync<BusinessPermissionGrant>(
                await employeeClient.PutAsJsonAsync(
                    $"/api/organizations/{organization.Slug}/business-grants/{grantee}",
                    new ChangeBusinessGrant(TimeReportingPermissions.ViewCoverage, true, 0),
                    Token
                )
            );

        var peoplePath = $"{root}/coverage/people?period=Month&date={month:yyyy-MM-dd}";
        var ownerView = await ReadAsync<OrganizationReportingCoverage>(
            await employeeClient.GetAsync(peoplePath, Token)
        );
        var ownRow = Assert.Single(ownerView.People.Items, row => row.PersonId == employee.Id);
        Assert.True(ownRow.Coverage.PendingLeaveHours > 0);
        Assert.False(ownRow.CanCountPendingLeave);
        Assert.True(
            Assert
                .Single(ownerView.People.Items, row => row.PersonId == reviewer.Id)
                .CanCountPendingLeave
        );
        var colleagueView = await ReadAsync<OrganizationReportingCoverage>(
            await colleagueClient.GetAsync(peoplePath, Token)
        );
        Assert.True(
            Assert
                .Single(colleagueView.People.Items, row => row.PersonId == employee.Id)
                .CanCountPendingLeave
        );
        Assert.False(
            Assert
                .Single(colleagueView.People.Items, row => row.PersonId == reviewer.Id)
                .CanCountPendingLeave
        );

        await ReadAsync<BusinessPermissionGrant>(
            await employeeClient.PutAsJsonAsync(
                $"/api/organizations/{organization.Slug}/business-grants/{colleague.Id}",
                new ChangeBusinessGrant(TimeReportingPermissions.CloseMonths, true, 0),
                Token
            )
        );
        var closing = await ReadAsync<ReportingMonthClosing>(
            await colleagueClient.PostAsJsonAsync(closePath, new CloseReportingMonth(true), Token)
        );
        var closureNotice = Assert.Single(
            await ReportingNoticesAsync(employeeClient, organization.Slug),
            item => item.Key.Kind == "time.month-closed"
        );
        Assert.Equal($"/time-reporting?month={month:yyyy-MM-dd}", closureNotice.Path);

        Assert.Equal(colleague.Id, closing.ClosedByUserId);
        Assert.Equal(openCoverage.UnreportedHours, closing.ProvisionalLeaveHours);
        var finalReport = await ReadAsync<TimeReportingMonth>(
            await employeeClient.GetAsync(monthPath, Token)
        );
        Assert.Equal(closing, finalReport.Closing);
        var frozenLeave = Assert.Single(finalReport.Entries, entry =>
            entry.AbsenceSource?.AbsenceId == pendingAtClosure.Id
        );
        Assert.True(frozenLeave.IsProvisional);
        Assert.True(frozenLeave.IsInClosedMonth);
        Assert.Equal(pendingAtClosure.Version, frozenLeave.Version);
        Assert.Equal(WorkEntryStatus.LeavePending, frozenLeave.Status);

        var rejectedAfterClosure = await ReadAsync<AbsenceDetail>(
            await colleagueClient.PostAsJsonAsync(
                $"{personnelPath}/absences/{pendingAtClosure.Id}/leave-decision",
                new DecideLeave(AbsenceDecision.Declined, pendingAtClosure.Version, rejectionNote),
                Token
            )
        );
        Assert.Equal(AbsenceStatus.Rejected, rejectedAfterClosure.Status);
        await AssertStoredLeaveAsync(organization.Id, rejectedAfterClosure);
        var afterRejection = await ReadAsync<TimeReportingMonth>(
            await employeeClient.GetAsync(monthPath, Token)
        );
        var frozenAfterRejection = Assert.Single(afterRejection.Entries, entry =>
            entry.Id == frozenLeave.Id
        );
        Assert.Equal(frozenLeave.Hours, frozenAfterRejection.Hours);
        Assert.Equal(frozenLeave.Status, frozenAfterRejection.Status);
        Assert.Equal(closing, afterRejection.Closing);
        var proposals = await ReadAsync<PagedResult<AbsenceReconciliationProposal>>(
            await employeeClient.GetAsync($"{root}/absence-adjustments", Token)
        );
        var leaveAdjustment = Assert.Single(proposals.Items, item =>
            item.AbsenceId == pendingAtClosure.Id
        );
        Assert.Equal(AbsenceReconciliationStatus.Pending, leaveAdjustment.Status);
        Assert.Equal(rejectedAfterClosure.Version, leaveAdjustment.SourceVersion);
        var removed = Assert.Single(leaveAdjustment.Changes);
        Assert.Equal(provisionalDate, removed.WorkDate);
        Assert.Equal(-frozenLeave.Hours, removed.Hours);
    }

    private async Task AssertStoredLeaveAsync(Guid organizationId, AbsenceDetail absence)
    {
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(
            """
            SELECT "Status", "Version"
            FROM time_reporting.leave_entries
            WHERE "OrganizationId" = @organization AND "Id" = @id
            """,
            connection
        );
        command.Parameters.AddWithValue("organization", organizationId);
        command.Parameters.AddWithValue("id", absence.Id);
        await using var reader = await command.ExecuteReaderAsync(Token);
        Assert.True(await reader.ReadAsync(Token));
        Assert.Equal((int)absence.Status, reader.GetInt32(0));
        Assert.Equal(absence.Version, reader.GetInt64(1));
        Assert.False(await reader.ReadAsync(Token));
    }
}

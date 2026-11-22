using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class WorkingCalendarAndAbsenceTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task WorkingCalendar_AdminCanSave_ActiveMembersReadAndStaleWritesFail()
    {
        var (owner, organization) = await CreateOrganizationAsync();
        var member = await AdmitMemberAsync(owner, organization);
        await using var admin = fixture.Services(owner, organization);
        await using var viewer = fixture.Services(member, organization);
        var access = admin.GetRequiredService<IOrganizationAccess>();
        var reader = viewer.GetRequiredService<IOrganizationAccess>();
        var initial = await reader.GetWorkingCalendarAsync(Token);
        Assert.Equal("UTC", initial.TimeZoneId);
        Assert.Empty(initial.Holidays);
        Assert.Equal(
            [
                DayOfWeek.Monday,
                DayOfWeek.Tuesday,
                DayOfWeek.Wednesday,
                DayOfWeek.Thursday,
                DayOfWeek.Friday,
            ],
            initial.WorkingDays
        );
        var holiday = new DateOnly(2027, 1, 1);
        var update = new SaveWorkingCalendar(
            "Europe/Warsaw",
            [DayOfWeek.Wednesday, DayOfWeek.Monday],
            [holiday],
            initial.Version
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            reader.SaveWorkingCalendarAsync(update, Token)
        );
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            access.SaveWorkingCalendarAsync(update with { TimeZoneId = "Bad/TimeZone" }, Token)
        );
        var saved = await access.SaveWorkingCalendarAsync(update, Token);
        Assert.Equal(initial.Version + 1, saved.Version);
        var readBack = await reader.GetWorkingCalendarAsync(Token);
        Assert.Equal("Europe/Warsaw", readBack.TimeZoneId);
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Wednesday], readBack.WorkingDays);
        Assert.Equal(holiday, Assert.Single(readBack.Holidays));
        var unchanged = await access.SaveWorkingCalendarAsync(
            update with
            {
                WorkingDays = [DayOfWeek.Monday, DayOfWeek.Wednesday],
                ExpectedVersion = saved.Version,
            },
            Token
        );
        Assert.Equal(saved.Version, unchanged.Version);
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            access.SaveWorkingCalendarAsync(update, Token)
        );
        Assert.Contains(
            await access.GetHistoryAsync(Token),
            entry => entry.Details is OrganizationWorkingCalendarChangedV1
        );
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Leave_ApprovalsAndCoverageCanArriveSeparately_OnlyBothConfirmLeave(
        bool isPaid
    )
    {
        var (owner, organization) = await CreateOrganizationAsync();
        var employee = await AdmitMemberAsync(owner, organization);
        var approver = await AdmitMemberAsync(owner, organization);
        var secondApprover = await AdmitMemberAsync(owner, organization);
        var coverer = await AdmitMemberAsync(owner, organization);
        var replacementCoverer = await AdmitMemberAsync(owner, organization);
        var person = await LinkPersonAsync(owner, organization, employee);
        await using var admin = fixture.Services(owner, organization);
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(approver, new(AbsencePermissions.Approve, true, 0), Token);
        await grants.ChangeAsync(secondApprover, new(AbsencePermissions.Approve, true, 0), Token);
        await using var employeeScope = fixture.Services(employee, organization);
        var period = isPaid
            ? new AbsencePeriod(new(2035, 4, 3), new(2035, 4, 7), null)
            : new AbsencePeriod(new(2035, 4, 3), new(2035, 4, 3), 2.5m);
        var leave = await employeeScope
            .GetRequiredService<IPersonnelAbsences>()
            .RequestLeaveAsync(
                person.Slug,
                new(period, isPaid, [approver, secondApprover], coverer),
                Token
            );
        Assert.Equal(AbsenceStatus.Pending, leave.Status);
        await using var covererScope = fixture.Services(coverer, organization);
        var declined = await covererScope
            .GetRequiredService<IPersonnelAbsences>()
            .DecideCoverageAsync(leave.Id, new(AbsenceDecision.Declined, leave.Version), Token);
        Assert.Equal(AbsenceStatus.Pending, declined.Status);
        await using var coordinatorScope = fixture.Services(employee, organization);
        var reassigned = await coordinatorScope
            .GetRequiredService<IPersonnelAbsences>()
            .ChangeLeaveCovererAsync(leave.Id, new(replacementCoverer, declined.Version), Token);
        await using var replacementScope = fixture.Services(replacementCoverer, organization);
        var covered = await replacementScope
            .GetRequiredService<IPersonnelAbsences>()
            .DecideCoverageAsync(
                leave.Id,
                new(AbsenceDecision.Accepted, reassigned.Version),
                Token
            );
        Assert.Equal(AbsenceStatus.Pending, covered.Status);
        await using var approverScope = fixture.Services(approver, organization);
        var decisions = approverScope.GetRequiredService<IPersonnelAbsences>();
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            decisions.DecideLeaveAsync(
                leave.Id,
                new(AbsenceDecision.Accepted, leave.Version),
                Token
            )
        );
        var firstApproval = await decisions.DecideLeaveAsync(
            leave.Id,
            new(AbsenceDecision.Accepted, covered.Version),
            Token
        );
        Assert.Equal(AbsenceStatus.Pending, firstApproval.Status);
        Assert.Equal(approver, Assert.Single(firstApproval.ApprovedUserIds));
        await using var secondScope = fixture.Services(secondApprover, organization);
        var confirmed = await secondScope
            .GetRequiredService<IPersonnelAbsences>()
            .DecideLeaveAsync(
                leave.Id,
                new(AbsenceDecision.Accepted, firstApproval.Version),
                Token
            );
        Assert.Equal(AbsenceStatus.Confirmed, confirmed.Status);
        Assert.Equal([approver, secondApprover], confirmed.ApprovedUserIds);
        Assert.Equal(AbsenceKind.Leave, confirmed.Kind);
        Assert.Equal(isPaid, confirmed.IsPaid);
        Assert.Equal(period, confirmed.Period);

        await using var freshEmployee = fixture.Services(employee, organization);
        var cancelled = await freshEmployee
            .GetRequiredService<IPersonnelAbsences>()
            .CancelLeaveAsync(leave.Id, new(confirmed.Version), Token);
        Assert.Equal(AbsenceStatus.Cancelled, cancelled.Status);
    }

    [Fact]
    public async Task Sickness_EmployeeCanCorrectOpenReport_DatesHoursAndAuditAreRetained()
    {
        var (owner, organization) = await CreateOrganizationAsync();
        var employee = await AdmitMemberAsync(owner, organization);
        var person = await LinkPersonAsync(owner, organization, employee);
        await using var employeeScope = fixture.Services(employee, organization);
        var absences = employeeScope.GetRequiredService<IPersonnelAbsences>();
        var date = new DateOnly(2026, 2, 13);
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            absences.ReportSicknessAsync(person.Slug, new(new(date, null, 2), false), Token)
        );
        var report = await absences.ReportSicknessAsync(
            person.Slug,
            new(new(date, null, null), false),
            Token
        );
        Assert.Equal(AbsenceStatus.Reported, report.Status);
        Assert.Null(report.Period.EndOn);

        var changed = await absences.CorrectSicknessAsync(
            report.Id,
            new(new(date, date, 3.5m), false, report.Version),
            Token
        );
        Assert.Equal(3.5m, changed.Period.Hours);
        Assert.False(changed.IsPaid);

        await using var admin = fixture.Services(owner, organization);
        await Assert.ThrowsAsync<AbsenceNotFoundException>(() =>
            admin.GetRequiredService<IPersonnelAbsences>().GetAsync(report.Id, Token)
        );
        var (_, otherOrganization) = await CreateOrganizationAsync(employee);
        await using var other = fixture.Services(employee, otherOrganization);
        await Assert.ThrowsAsync<AbsenceNotFoundException>(() =>
            other.GetRequiredService<IPersonnelAbsences>().GetAsync(report.Id, Token)
        );

        var rows = await admin
            .GetRequiredService<PersonnelDbContext>()
            .Set<AuditRecord>()
            .Where(row => row.SubjectKey == report.Id.ToString("D"))
            .Select(row => row.Action)
            .ToListAsync(Token);
        Assert.Contains("absence.sickness-reported", rows);
        Assert.Contains("absence.sickness-corrected", rows);
    }

    private async Task<(Guid Owner, Guid Organization)> CreateOrganizationAsync(
        Guid? account = null
    )
    {
        var owner = account ?? (await fixture.Account(Guid.NewGuid().ToString())).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Calendar", Token);

        return (owner, organization.Id);
    }

    private async Task<Guid> AdmitMemberAsync(Guid owner, Guid organization)
    {
        var user = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        var email = $"{Guid.NewGuid():N}@example.test";
        await using var admin = fixture.Services(owner, organization);
        var invitation = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using var recipient = fixture.Services(user, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invitation.Token, Token);

        return user;
    }

    private async Task<PersonDetail> LinkPersonAsync(Guid owner, Guid organization, Guid employee)
    {
        await using var admin = fixture.Services(owner, organization);
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner, new(PersonnelPermissions.Manage, true, 0), Token);
        await grants.ChangeAsync(owner, new(PersonnelPermissions.LinkAccounts, true, 0), Token);
        var people = admin.GetRequiredService<IPeople>();
        var draft = await people.CreateAsync(new("Employee", null), Token);
        var person = await people.ApplyAsync(draft.Slug, draft.Version, Token);

        return await people.LinkAccountAsync(person.Slug, new(employee, person.Version), Token);
    }
}

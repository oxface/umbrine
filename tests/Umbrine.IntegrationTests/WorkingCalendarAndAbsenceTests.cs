using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;
using Umbrine.Projects.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed partial class WorkingCalendarAndAbsenceTests(FoundationFixture fixture)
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
        var holiday = new CalendarHoliday(new(2027, 1, 1), " New Year's Day ", new(2027, 1, 4));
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
        var invalidObservation = await Assert.ThrowsAsync<AccessValidationException>(() =>
            access.SaveWorkingCalendarAsync(
                update with
                {
                    Holidays = [holiday with { ObservedOn = new(2027, 1, 2) }],
                },
                Token
            )
        );
        Assert.Equal(
            "organization.working-calendar.observed-date-invalid",
            invalidObservation.Code
        );
        var saved = await access.SaveWorkingCalendarAsync(update, Token);
        Assert.Equal(initial.Version + 1, saved.Version);
        var readBack = await reader.GetWorkingCalendarAsync(Token);
        Assert.Equal("Europe/Warsaw", readBack.TimeZoneId);
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Wednesday], readBack.WorkingDays);
        Assert.Equal(holiday with { Name = "New Year's Day" }, Assert.Single(readBack.Holidays));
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
        Assert.Contains(await access.GetHistoryAsync(Token), entry =>
            entry.Details is OrganizationWorkingCalendarChangedV2
        );
    }

    [Fact]
    public async Task Leave_ProjectManagerSuggestions_RespectDatesAndCurrentApprovalEligibility()
    {
        var (owner, organization) = await CreateOrganizationAsync();
        var requester = await AdmitMemberAsync(owner, organization);
        var otherMember = await AdmitMemberAsync(owner, organization);
        await using var admin = fixture.Services(owner, organization);
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
                ProjectPermissions.ManageCatalogue,
                ProjectPermissions.ManageAssignments,
                AbsencePermissions.Approve,
            }
        )
            await grants.ChangeAsync(owner, new(permission, true, 0), Token);

        var people = admin.GetRequiredService<IPeople>();
        var requesterPerson = await CreateLinkedPersonAsync(people, requester, "Riley");
        var manager = await CreateLinkedPersonAsync(people, owner, "Morgan");
        var otherManager = await CreateLinkedPersonAsync(people, otherMember, "Casey");

        var catalogue = admin.GetRequiredService<IProjectCatalogue>();
        var assignments = admin.GetRequiredService<IProjectAssignments>();
        var start = new DateOnly(2035, 4, 6);
        var end = start.AddDays(2);
        foreach (
            var (name, personId, startsOn, endsOn) in new (string, Guid, DateOnly, DateOnly?)[]
            {
                ("Atlas", manager.Id, start.AddDays(-7), start),
                ("Boreal", manager.Id, end, null),
                ("Closed", manager.Id, start.AddDays(-7), start.AddDays(-1)),
                ("Future", manager.Id, end.AddDays(1), null),
                ("Own project", requesterPerson.Id, start, null),
                ("Support", otherManager.Id, start, null),
            }
        )
        {
            var project = await catalogue.CreateProjectAsync(new(name, null), Token);
            Assert.Equal(
                new ProjectManager(null),
                await catalogue.GetManagerAsync(project.Id, Token)
            );
            await catalogue.ConfigureManagerAsync(project.Id, new(personId, null), Token);
            await Assert.ThrowsAsync<ProjectManagerConflictException>(() =>
                catalogue.ConfigureManagerAsync(project.Id, new(null, null), Token)
            );
            await assignments.CreateAssignmentAsync(
                project.Id,
                new(requesterPerson.Id, "Developer", startsOn, endsOn),
                Token
            );
        }

        // An eligible member can still be selected manually without matching project dates.
        var manual = await AdmitMemberAsync(owner, organization);
        await grants.ChangeAsync(manual, new(AbsencePermissions.Approve, true, 0), Token);
        await grants.ChangeAsync(requester, new(AbsencePermissions.Approve, true, 0), Token);
        await using (var requesterScope = fixture.Services(requester, organization))
        {
            var absences = requesterScope.GetRequiredService<IPersonnelAbsences>();
            var suggestion = Assert.Single(
                await absences.ListApproverSuggestionsAsync(start, end, Token)
            );
            Assert.Equal(owner, suggestion.UserId);
            Assert.Equal("Morgan", suggestion.DisplayName);
            Assert.Equal(["Atlas", "Boreal"], suggestion.ProjectNames);
            Assert.Contains((await absences.GetRequestOptionsAsync(Token)).Approvers, person =>
                person.UserId == manual
            );
            Assert.Empty(
                await absences.ListApproverSuggestionsAsync(
                    start.AddDays(1),
                    start.AddDays(1),
                    Token
                )
            );
        }

        await grants.ChangeAsync(owner, new(AbsencePermissions.Approve, false, 1), Token);
        await using var refreshedScope = fixture.Services(requester, organization);
        Assert.Empty(
            await refreshedScope
                .GetRequiredService<IPersonnelAbsences>()
                .ListApproverSuggestionsAsync(start, end, Token)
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
        var roles = admin.GetRequiredService<IBusinessRoles>();
        var role = await roles.CreateAsync(
            new("Leave approver", [AbsencePermissions.Approve]),
            Token
        );
        await roles.ChangeMemberAsync(role.Slug, secondApprover, new(true, 0), Token);
        await using var employeeScope = fixture.Services(employee, organization);
        var employeeAbsences = employeeScope.GetRequiredService<IPersonnelAbsences>();
        var options = await employeeAbsences.GetRequestOptionsAsync(Token);
        Assert.Equal(
            new[] { approver, secondApprover }.Order(),
            options.Approvers.Select(option => option.UserId).Order()
        );
        Assert.Contains(options.Coverers, option => option.UserId == coverer);
        Assert.DoesNotContain(options.Coverers, option => option.UserId == employee);

        var period = isPaid
            ? new AbsencePeriod(new(2035, 4, 3), new(2035, 4, 7), null)
            : new AbsencePeriod(new(2035, 4, 3), new(2035, 4, 3), 2.5m);
        const string handover = "Cover the on-call handover while I am out.";
        var description = isPaid ? handover : null;
        var request = new RequestLeave(
            period,
            isPaid,
            [approver, secondApprover],
            coverer,
            $"  {description}  "
        );
        var longDescription = await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            employeeAbsences.RequestLeaveAsync(
                person.Slug,
                request with
                {
                    Description = new string('x', 1001),
                },
                Token
            )
        );
        Assert.Equal("personnel.absence.description-too-long", longDescription.Code);

        var leave = await employeeAbsences.RequestLeaveAsync(person.Slug, request, Token);
        Assert.Equal(AbsenceStatus.Pending, leave.Status);
        Assert.Equal(description, leave.Description);
        var myLeave = await employeeAbsences.GetWorkspaceAsync(Token);
        Assert.Equal(person.Slug, myLeave.PersonSlug);
        var ownAbsence = Assert.Single(myLeave.Own);
        Assert.Equal(leave.Id, ownAbsence.Id);
        Assert.Equal(description, ownAbsence.Description);
        var administratorAbsences = admin.GetRequiredService<IPersonnelAbsences>();
        await Assert.ThrowsAsync<AbsenceNotFoundException>(() =>
            administratorAbsences.GetAsync(leave.Id, Token)
        );
        Assert.Empty((await administratorAbsences.GetWorkspaceAsync(Token)).Assigned);
        var leaveEvents = await admin
            .GetRequiredService<PersonnelDbContext>()
            .Set<AuditRecord>()
            .Where(entry =>
                entry.Action == "absence.leave-requested"
                && entry.SubjectKey == leave.Id.ToString("D")
            )
            .ToArrayAsync(Token);
        Assert.False(Assert.Single(leaveEvents).Details.TryGetProperty("Description", out _));
        Assert.Empty(myLeave.Assigned);
        Assert.Contains(myLeave.Participants, participant => participant.UserId == coverer);

        await using var covererScope = fixture.Services(coverer, organization);
        var coverage = covererScope.GetRequiredService<IPersonnelAbsences>();
        var covererWorkspace = await coverage.GetWorkspaceAsync(Token);
        Assert.Null(covererWorkspace.PersonSlug);
        Assert.Empty(covererWorkspace.Own);
        var assignedCoverage = Assert.Single(covererWorkspace.Assigned);
        Assert.Equal(leave.Id, assignedCoverage.Absence.Id);
        Assert.Equal(description, assignedCoverage.Absence.Description);
        Assert.True(assignedCoverage.CanCover);
        Assert.False(assignedCoverage.CanApprove);
        await Assert.ThrowsAsync<AbsenceNotFoundException>(() =>
            coverage.GetRequestOptionsAsync(Token)
        );

        var declined = await coverage.DecideCoverageAsync(
            leave.Id,
            new(AbsenceDecision.Declined, leave.Version),
            Token
        );
        Assert.Equal(AbsenceStatus.Pending, declined.Status);
        Assert.Empty((await coverage.GetWorkspaceAsync(Token)).Assigned);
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
        var assignedApproval = Assert.Single((await decisions.GetWorkspaceAsync(Token)).Assigned);
        Assert.Equal(leave.Id, assignedApproval.Absence.Id);
        Assert.Equal(description, assignedApproval.Absence.Description);
        Assert.True(assignedApproval.CanApprove);
        Assert.False(assignedApproval.CanCover);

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
        Assert.Empty((await decisions.GetWorkspaceAsync(Token)).Assigned);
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
        Assert.Equal(description, confirmed.Description);

        await using var freshEmployee = fixture.Services(employee, organization);
        var cancelled = await freshEmployee
            .GetRequiredService<IPersonnelAbsences>()
            .CancelLeaveAsync(leave.Id, new(confirmed.Version), Token);
        Assert.Equal(AbsenceStatus.Cancelled, cancelled.Status);
    }

    [Fact]
    public async Task Leave_AccountEverLinkedToRequester_IsRefusedAsApprover()
    {
        var (owner, organization) = await CreateOrganizationAsync();
        var former = await AdmitMemberAsync(owner, organization);
        var employee = await AdmitMemberAsync(owner, organization);
        var independent = await AdmitMemberAsync(owner, organization);
        var relinked = await AdmitMemberAsync(owner, organization);
        var coverer = await AdmitMemberAsync(owner, organization);
        var person = await LinkPersonAsync(owner, organization, former);
        await using var admin = fixture.Services(owner, organization);
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        foreach (var approver in new[] { former, independent, relinked })
            await grants.ChangeAsync(approver, new(AbsencePermissions.Approve, true, 0), Token);
        var people = admin.GetRequiredService<IPeople>();
        person = await RelinkAsync(people, person, employee);

        await using var employeeScope = fixture.Services(employee, organization);
        var absences = employeeScope.GetRequiredService<IPersonnelAbsences>();
        var options = await absences.GetRequestOptionsAsync(Token);
        Assert.DoesNotContain(options.Approvers, option => option.UserId == former);
        Assert.Contains(options.Approvers, option => option.UserId == independent);
        var request = new RequestLeave(
            new AbsencePeriod(new(2035, 4, 3), new(2035, 4, 4), null),
            true,
            [former],
            coverer,
            null
        );
        var refused = await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            absences.RequestLeaveAsync(person.Slug, request, Token)
        );
        Assert.Equal("personnel.absence.approvers-invalid", refused.Code);

        // An approver whose account is later linked to the requester's record cannot decide it.
        var leave = await absences.RequestLeaveAsync(
            person.Slug,
            request with
            {
                ApproverUserIds = [independent, relinked],
            },
            Token
        );
        await RelinkAsync(people, person, relinked);
        await using var relinkedScope = fixture.Services(relinked, organization);
        var relinkedAbsences = relinkedScope.GetRequiredService<IPersonnelAbsences>();
        Assert.Empty((await relinkedAbsences.GetWorkspaceAsync(Token)).Assigned);
        await Assert.ThrowsAsync<AbsenceNotFoundException>(() =>
            relinkedAbsences.DecideLeaveAsync(
                leave.Id,
                new(AbsenceDecision.Accepted, leave.Version),
                Token
            )
        );

        await using var independentScope = fixture.Services(independent, organization);
        var approved = await independentScope
            .GetRequiredService<IPersonnelAbsences>()
            .DecideLeaveAsync(leave.Id, new(AbsenceDecision.Accepted, leave.Version), Token);
        Assert.Equal(AbsenceStatus.Pending, approved.Status);
        Assert.Equal([independent], approved.ApprovedUserIds);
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
        Assert.Null(report.Description);
        Assert.Null(report.Period.EndOn);

        var changed = await absences.CorrectSicknessAsync(
            report.Id,
            new(new(date, date, 3.5m), false, report.Version),
            Token
        );
        Assert.Equal(3.5m, changed.Period.Hours);
        Assert.False(changed.IsPaid);

        await using var admin = fixture.Services(owner, organization);
        var administratorAbsences = admin.GetRequiredService<IPersonnelAbsences>();
        await Assert.ThrowsAsync<AbsenceNotFoundException>(() =>
            administratorAbsences.GetAsync(report.Id, Token)
        );
        var administratorWorkspace = await administratorAbsences.GetWorkspaceAsync(Token);
        Assert.Empty(administratorWorkspace.Own);
        Assert.Empty(administratorWorkspace.Assigned);
        Assert.Empty(administratorWorkspace.Participants);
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
        return await CreateLinkedPersonAsync(
            admin.GetRequiredService<IPeople>(),
            employee,
            "Employee"
        );
    }

    private static async Task<PersonDetail> CreateLinkedPersonAsync(
        IPeople people,
        Guid employee,
        string displayName
    )
    {
        var draft = await people.CreateAsync(new(displayName, null), Token);
        var person = await people.ApplyAsync(draft.Slug, draft.Version, Token);

        return await people.LinkAccountAsync(person.Slug, new(employee, person.Version), Token);
    }

    private static async Task<PersonDetail> RelinkAsync(
        IPeople people,
        PersonDetail person,
        Guid account
    )
    {
        var current = await people.GetAsync(person.Slug, Token);
        var unlinked = await people.UnlinkAccountAsync(
            current.Slug,
            new("Linked to the wrong account", current.Version),
            Token
        );

        return await people.LinkAccountAsync(unlinked.Slug, new(account, unlinked.Version), Token);
    }
}

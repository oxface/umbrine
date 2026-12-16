using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class MembershipReadmissionTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Unit_EveryAdmission_HasDistinctAdmissionIdReplacedByReadmission()
    {
        var owner = await fixture.Account(Guid.NewGuid().ToString("D"));
        var first = await fixture.Account(Guid.NewGuid().ToString("D"));
        var second = await fixture.Account(Guid.NewGuid().ToString("D"));
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Admission identity", Token);
        await using var admin = fixture.Services(owner.Id, organization.Id);
        var invitations = admin.GetRequiredService<IOrganizationInvitations>();
        foreach (var account in new[] { first, second })
        {
            var email = $"{account.Id:N}@example.test";
            var invitation = await invitations.CreateAsync(email, Token);
            await using var invited = fixture.Services(account.Id, null, email);
            await invited
                .GetRequiredService<IOrganizationInvitations>()
                .AcceptAsync(invitation.Token, Token);
        }

        var members = admin.GetRequiredService<IOrganizationMemberDirectory>();
        var admissions = new List<Guid>();
        foreach (var account in new[] { owner, first, second })
            admissions.Add((await members.FindAsync(account.Id, Token))!.AdmissionId);

        Assert.DoesNotContain(Guid.Empty, admissions);
        Assert.Equal(3, admissions.Distinct().Count());
        Assert.Equal(
            admissions.Order(),
            (await members.ListActiveAsync(Token))
                .Where(member =>
                    member.UserId == owner.Id
                    || member.UserId == first.Id
                    || member.UserId == second.Id
                )
                .Select(member => member.AdmissionId)
                .Order()
        );

        var access = admin.GetRequiredService<IOrganizationAccess>();
        var membership = (await access.ListMembersAsync(Token)).Single(member =>
            member.UserId == first.Id
        );
        await access.SuspendMembershipAsync(first.Id, membership.Version, Token);
        membership = (await access.ListMembersAsync(Token)).Single(member =>
            member.UserId == first.Id
        );
        await access.ReadmitMembershipAsync(first.Id, new(membership.Version, "Returned"), Token);

        var readmitted = (await members.FindAsync(first.Id, Token))!.AdmissionId;
        Assert.NotEqual(Guid.Empty, readmitted);
        Assert.DoesNotContain(readmitted, admissions);
        Assert.Equal(admissions[2], (await members.FindAsync(second.Id, Token))!.AdmissionId);
    }

    [Fact]
    public async Task Readmission_ReturningEmployee_PreservesIdentityAndPersonalWorkWithFreshAuthority()
    {
        const string email = "returning@example.test";
        var ownerSubject = Guid.NewGuid().ToString("D");
        var employeeSubject = Guid.NewGuid().ToString("D");
        var owner = await fixture.Account(ownerSubject);
        var employee = await fixture.Account(employeeSubject);
        var stranger = await fixture.Account(Guid.NewGuid().ToString("D"));
        await using var globalOwner = fixture.Services(owner.Id, null);
        await using var globalEmployee = fixture.Services(employee.Id, null, email);
        await using var wrongRecipient = fixture.Services(stranger.Id, null, "wrong@example.test");
        await using var sameAddress = fixture.Services(stranger.Id, null, email);
        var organization = await globalOwner
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Readmission test", Token);
        var independent = await globalEmployee
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Independent membership", Token);

        await using var admin = fixture.Services(owner.Id, organization.Id);
        var access = admin.GetRequiredService<IOrganizationAccess>();
        var invites = admin.GetRequiredService<IOrganizationInvitations>();
        var acceptance = globalEmployee.GetRequiredService<IOrganizationInvitations>();
        var originalInvitation = await invites.CreateAsync(email, Token);
        await acceptance.AcceptAsync(originalInvitation.Token, Token);
        await GiveExistingTechnicalAuthorityAsync(organization.Id, employee.Id);

        var grants = admin.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.AssignHr,
                PersonnelPermissions.LinkAccounts,
                OnboardingPermissions.Manage,
                OnboardingPermissions.MaintainPresets,
                OffboardingPermissions.Manage,
                ProjectPermissions.ManageCatalogue,
            }
        )
            await grants.ChangeAsync(owner.Id, new(permission, true, 0), Token);

        var priorGrant = await grants.ChangeAsync(
            employee.Id,
            new(PersonnelPermissions.View, true, 0),
            Token
        );
        var roles = admin.GetRequiredService<IBusinessRoles>();
        var role = await roles.CreateAsync(
            new("Former approvals", [AbsencePermissions.Approve]),
            Token
        );
        var priorAssignment = await roles.ChangeMemberAsync(
            role.Slug,
            employee.Id,
            new(true, 0),
            Token
        );
        var inactiveRole = await roles.UpdateAsync(
            role.Slug,
            new(role.Name, role.Permissions.ToArray(), false, role.Version),
            Token
        );

        var profiles = admin.GetRequiredService<IPeople>();
        var employment = admin.GetRequiredService<IPersonEmployment>();
        var hires = admin.GetRequiredService<IConfirmedHireEmployment>();
        var profile = new PersonProfile("Returning colleague", email);
        var original = await hires.RecordAsync(
            new(Guid.NewGuid(), profile, new(2025, 1, 13)),
            null,
            Token
        );
        var slug = original.PersonSlug;
        var person = await profiles.GetAsync(slug, Token);
        var linked = await profiles.LinkAccountAsync(slug, new(employee.Id, person.Version), Token);
        await profiles.ChangeResponsibleHrAsync(slug, new(owner.Id, true, linked.Version), Token);
        var end = new DateOnly(2025, 7, 11);
        await employment.RecordEndAsync(
            slug,
            original.Id,
            new(end, DepartureReason.Resignation, null),
            Token
        );

        var projects = admin.GetRequiredService<IProjectCatalogue>();
        var project = await projects.CreateProjectAsync(new("Retained designations", null), Token);
        await projects.ConfigureTimeReportReviewerAsync(project.Id, new(person.Id, null), Token);
        await projects.ConfigureOvertimeApproverAsync(project.Id, new(person.Id, null), Token);

        var originalMember = Assert.Single(await access.ListMembersAsync(Token), item =>
            item.UserId == employee.Id
        );
        Assert.True(originalMember.CanAdminister && originalMember.CanManageBusinessGrants);
        var originalAdmission = Assert.Single(await access.GetHistoryAsync(Token), item =>
            item.Details is MembershipCreatedV1 created && created.MemberUserId == employee.Id
        );
        await access.SuspendMembershipAsync(employee.Id, originalMember.Version, Token);
        var suspended = Assert.Single(await access.ListMembersAsync(Token), item =>
            item.UserId == employee.Id
        );
        var staleInvitation = await invites.CreateAsync(email, Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            wrongRecipient
                .GetRequiredService<IOrganizationInvitations>()
                .AcceptAsync(staleInvitation.Token, Token)
        );
        Assert.False(
            (await acceptance.AcceptAsync(originalInvitation.Token, Token)).HasActiveMembership
        );
        Assert.Equal(
            "invitation.member-suspended",
            (
                await Assert.ThrowsAsync<AccessValidationException>(() =>
                    acceptance.AcceptAsync(staleInvitation.Token, Token)
                )
            ).Code
        );
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            sameAddress
                .GetRequiredService<IOrganizationInvitations>()
                .AcceptAsync(staleInvitation.Token, Token)
        );

        var returning = await hires.RecordAsync(
            new(Guid.NewGuid(), profile, end.AddDays(60)),
            slug,
            Token
        );
        var onboarding = admin.GetRequiredService<IOnboarding>();
        var preset = await onboarding.CreatePresetAsync(
            new("Return", [new("Acknowledge induction", 0, ChecklistActivityKind.External)], 0),
            Token
        );
        var draft = (
            await onboarding.CreateDraftAsync(
                slug,
                new(returning.Id, preset.Id, preset.Version),
                Token,
                returning.Id
            )
        ).Case!;
        using var employeeClient = fixture.Client(employeeSubject);
        using var adminClient = fixture.Client(ownerSubject);
        await AddCsrfAsync(employeeClient);
        await AddCsrfAsync(adminClient);
        var organizationPath = $"/api/organizations/{organization.Slug}";
        var inboxPath = $"{organizationPath}/employee/inbox";
        using var before = await employeeClient.GetAsync(inboxPath, Token);
        Assert.Equal(HttpStatusCode.Forbidden, before.StatusCode);

        var readmissionPath = $"{organizationPath}/members/{employee.Id:D}/readmission";
        using var stale = await adminClient.PostAsJsonAsync(
            readmissionPath,
            new ReadmitMembership(originalMember.Version, "Stale request"),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        using var accepted = await adminClient.PostAsJsonAsync(
            readmissionPath,
            new ReadmitMembership(suspended.Version, " Confirmed return "),
            Token
        );
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        Assert.True(
            (await acceptance.AcceptAsync(originalInvitation.Token, Token)).HasActiveMembership
        );
        Assert.Equal(
            "invitation.superseded",
            (
                await Assert.ThrowsAsync<AccessValidationException>(() =>
                    acceptance.AcceptAsync(staleInvitation.Token, Token)
                )
            ).Code
        );
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            sameAddress
                .GetRequiredService<IOrganizationInvitations>()
                .AcceptAsync(staleInvitation.Token, Token)
        );

        Assert.Empty(await sameAddress.GetRequiredService<IOrganizationAccess>().ListAsync(Token));

        var readmitted = Assert.Single(await access.ListMembersAsync(Token), item =>
            item.UserId == employee.Id
        );
        Assert.True(readmitted.IsActive);
        Assert.False(readmitted.CanAdminister);
        Assert.False(readmitted.CanManageBusinessGrants);
        var history = await access.GetHistoryAsync(Token);
        Assert.Equal(
            originalAdmission,
            Assert.Single(history, item =>
                item.Details is MembershipCreatedV1 created && created.MemberUserId == employee.Id
            )
        );
        Assert.Contains(history, item =>
            item.Details is MembershipSuspendedV1 change && change.MemberUserId == employee.Id
        );
        var decision = Assert.Single(history, item => item.Details is MembershipReadmittedV1);
        Assert.Equal(owner.Id.ToString("D"), decision.ActorId);
        Assert.Equal(
            new MembershipReadmittedV1(
                readmitted.Version,
                employee.Id,
                "Confirmed return",
                null,
                true,
                true
            ),
            decision.Details
        );
        Assert.Contains(history, item =>
            item.Details is BusinessRoleMemberChangedV1 change
            && change.MemberUserId == employee.Id
            && change.RoleId == role.Id
            && !change.IsAssigned
        );
        Assert.Contains(history, item =>
            item.Details is BusinessPermissionChangedV1 change
            && change.MemberUserId == employee.Id
            && change.Permission == PersonnelPermissions.View
            && !change.IsGranted
        );
        Assert.Single(await profiles.HistoryAsync(slug, Token), item =>
            item.Details is PersonAccountLinkedV1 link && link.UserId == employee.Id
        );
        var periods = (await employment.GetAsync(slug, Token)).Periods;
        Assert.Equal(
            new PersonEmploymentPeriod(
                original.Id,
                original.StartOn,
                end,
                DepartureReason.Resignation
            ),
            periods[1]
        );
        Assert.Equal(returning.Id, periods[0].Id);
        Assert.Equal(end.AddDays(60), periods[0].StartOn);

        var admission = await globalEmployee
            .GetRequiredService<IOrganizationAccess>()
            .ListAsync(Token);
        Assert.Equal(2, admission.Count);
        Assert.Contains(admission, item => item.Id == independent.Id && item.CanAdminister);
        await using var localEmployee = fixture.Services(employee.Id, organization.Id);
        Assert.Empty(
            await localEmployee.GetRequiredService<IBusinessPermissions>().ListMineAsync(Token)
        );
        var readiness = admin.GetRequiredService<IBusinessResponsibilityReadiness>();
        Assert.False(await readiness.IsReadyAsync(employee.Id, PersonnelPermissions.View, Token));
        var directory = admin.GetRequiredService<IProjectTimeReportingDirectory>();
        Assert.Empty(await directory.ListReviewedProjectIdsAsync(person.Id, Token));
        Assert.Equal(
            new ProjectTimeReportReviewer(null),
            await directory.FindReviewersAsync(project.Id, Token)
        );
        Assert.Null(await directory.FindOvertimeApproverAsync(project.Id, Token));
        Assert.Equal(
            person.Id,
            (await projects.GetTimeReportReviewerAsync(project.Id, Token)).PersonId
        );
        Assert.Equal(
            person.Id,
            (await projects.GetOvertimeApproverAsync(project.Id, Token)).PersonId
        );

        var activity = Assert.Single(draft.Activities);
        var assigned = (
            await onboarding.ReviseDraftAsync(
                slug,
                new(
                    draft.Version,
                    [new(activity.Id, activity.Title, activity.Kind, employee.Id, activity.DueOn)]
                ),
                Token,
                returning.Id
            )
        ).Case!;
        await onboarding.StartAsync(slug, new(assigned.Version), Token, returning.Id);
        var personal = (
            await employeeClient.GetFromJsonAsync<PagedResult<InboxItem>>(inboxPath, Token)
        )!;
        Assert.Equal(activity.Id, Assert.Single(personal.Items).Onboarding!.ActivityId);
        using var finished = await employeeClient.PostAsync(
            $"{organizationPath}/personnel/onboarding/activities/{activity.Id:D}/complete",
            null,
            Token
        );
        Assert.Equal(HttpStatusCode.NoContent, finished.StatusCode);
        Assert.Empty(
            (await employeeClient.GetFromJsonAsync<PagedResult<InboxItem>>(inboxPath, Token))!.Items
        );
        await using var reopenedAdmin = fixture.Services(owner.Id, organization.Id);
        var completed = await reopenedAdmin
            .GetRequiredService<IOnboarding>()
            .GetAsync(slug, Token, returning.Id);
        Assert.NotNull(Assert.Single(completed.Case!.Activities).CompletedAt);

        await roles.UpdateAsync(
            role.Slug,
            new(role.Name, role.Permissions.ToArray(), true, inactiveRole.Version),
            Token
        );
        Assert.False(await readiness.IsReadyAsync(employee.Id, AbsencePermissions.Approve, Token));
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            grants.ChangeAsync(
                employee.Id,
                new(priorGrant.Permission, true, priorGrant.Version),
                Token
            )
        );
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            roles.ChangeMemberAsync(
                role.Slug,
                employee.Id,
                new(true, priorAssignment.Version),
                Token
            )
        );
        await grants.ChangeAsync(
            employee.Id,
            new(priorGrant.Permission, true, priorGrant.Version + 1),
            Token
        );
        await roles.ChangeMemberAsync(
            role.Slug,
            employee.Id,
            new(true, priorAssignment.Version + 1),
            Token
        );
        Assert.True(await readiness.IsReadyAsync(employee.Id, PersonnelPermissions.View, Token));
        Assert.True(await readiness.IsReadyAsync(employee.Id, AbsencePermissions.Approve, Token));

        var reviewer = await projects.GetTimeReportReviewerAsync(project.Id, Token);
        Assert.NotNull(reviewer.PrimaryAdmissionToApprove);
        await Assert.ThrowsAsync<ProjectReviewerConflictException>(() =>
            projects.ConfigureTimeReportReviewerAsync(
                project.Id,
                new(person.Id, person.Id, ConfirmPrimaryAdmissionId: Guid.NewGuid()),
                Token
            )
        );
        await projects.ConfigureTimeReportReviewerAsync(
            project.Id,
            new(person.Id, person.Id),
            Token
        );
        Assert.Empty(await directory.ListReviewedProjectIdsAsync(person.Id, Token));
        await projects.ConfigureTimeReportReviewerAsync(
            project.Id,
            new(
                person.Id,
                person.Id,
                ConfirmPrimaryAdmissionId: reviewer.PrimaryAdmissionToApprove
            ),
            Token
        );
        Assert.Equal(
            project.Id,
            Assert.Single(await directory.ListReviewedProjectIdsAsync(person.Id, Token))
        );
        Assert.Null(await directory.FindOvertimeApproverAsync(project.Id, Token));
        var overtime = await projects.GetOvertimeApproverAsync(project.Id, Token);
        Assert.NotNull(overtime.AdmissionToApprove);
        await projects.ConfigureOvertimeApproverAsync(
            project.Id,
            new(person.Id, person.Id, overtime.AdmissionToApprove),
            Token
        );
        Assert.Equal(person.Id, await directory.FindOvertimeApproverAsync(project.Id, Token));
    }

    [Fact]
    public async Task Readmission_EffectiveScheduledCutoff_RejectsUnauthorizedAndConcurrentDecisions()
    {
        var owner = await fixture.Account(Guid.NewGuid().ToString("D"));
        var employee = await fixture.Account(Guid.NewGuid().ToString("D"));
        var clock = new MutableClock(new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));
        await using var global = fixture.Services(owner.Id, null, clock: clock);
        var organizations = global.GetRequiredService<IOrganizationAccess>();
        var organization = await organizations.CreateAsync("Scheduled return", Token);
        var other = await organizations.CreateAsync("Unrelated tenant", Token);
        await using var admin = fixture.Services(owner.Id, organization.Id, clock: clock);
        await using var secondAdmin = fixture.Services(owner.Id, organization.Id, clock: clock);
        await using var foreign = fixture.Services(owner.Id, other.Id, clock: clock);
        var access = admin.GetRequiredService<IOrganizationAccess>();
        var invitation = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync("scheduled@example.test", Token);
        await using var recipient = fixture.Services(
            employee.Id,
            organization.Id,
            "scheduled@example.test",
            clock
        );
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invitation.Token, Token);
        var member = Assert.Single(await access.ListMembersAsync(Token), item =>
            item.UserId == employee.Id
        );
        var zone = (await access.GetWorkingCalendarAsync(Token)).TimeZoneId;
        await access.ScheduleMembershipSuspensionAsync(
            employee.Id,
            new(member.Version, new(2026, 11, 3), new(12, 0), zone),
            Token
        );
        var scheduled = Assert.Single(await access.ListMembersAsync(Token), item =>
            item.UserId == employee.Id
        );
        var request = new ReadmitMembership(scheduled.Version, "Approved return");
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            recipient
                .GetRequiredService<IOrganizationAccess>()
                .ReadmitMembershipAsync(employee.Id, request, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            foreign
                .GetRequiredService<IOrganizationAccess>()
                .ReadmitMembershipAsync(employee.Id, request, Token)
        );
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            access.ReadmitMembershipAsync(employee.Id, request, Token)
        );
        clock.Now = scheduled.SuspensionAt!.Value;
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            access.ReadmitMembershipAsync(employee.Id, request with { Reason = " " }, Token)
        );

        var competing = await Task.WhenAll(
            RecordAsync(access),
            RecordAsync(secondAdmin.GetRequiredService<IOrganizationAccess>())
        );
        Assert.Single(competing, outcome => outcome);
        var active = Assert.Single(await access.ListMembersAsync(Token), item =>
            item.UserId == employee.Id
        );
        Assert.True(active.IsActive);
        Assert.Null(active.SuspensionAt);
        Assert.Equal(scheduled.Version + 1, active.Version);
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            access.CancelMembershipSuspensionAsync(employee.Id, scheduled.Version, Token)
        );
        var history = await access.GetHistoryAsync(Token);
        var decision = Assert.Single(history, item => item.Details is MembershipReadmittedV1);
        Assert.Equal(
            scheduled.SuspensionAt,
            Assert.IsType<MembershipReadmittedV1>(decision.Details).PreviousScheduledCutoff
        );

        await access.SuspendMembershipAsync(employee.Id, active.Version, Token);
        var suspendedAgain = Assert.Single(await access.ListMembersAsync(Token), item =>
            item.UserId == employee.Id
        );
        await using var holder = new NpgsqlConnection(fixture.SetupConnectionString);
        await holder.OpenAsync(Token);
        await using var transaction = await holder.BeginTransactionAsync(Token);
        await using var change = new NpgsqlCommand(
            """
            UPDATE access.memberships
            SET "IsActive" = FALSE, "Version" = "Version" + 1
            WHERE "OrganizationId" = @organizationId AND "UserId" = @userId
            """,
            holder,
            transaction
        );
        change.Parameters.AddWithValue("organizationId", organization.Id);
        change.Parameters.AddWithValue("userId", owner.Id);
        Assert.Equal(1, await change.ExecuteNonQueryAsync(Token));

        var waiting = access.ReadmitMembershipAsync(
            employee.Id,
            request with
            {
                ExpectedVersion = suspendedAgain.Version,
            },
            Token
        );
        await WaitForBlockedAdministrationAsync(holder.ProcessID);
        await transaction.CommitAsync(Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() => waiting);

        async Task<bool> RecordAsync(IOrganizationAccess administrator)
        {
            try
            {
                await administrator.ReadmitMembershipAsync(employee.Id, request, Token);
                return true;
            }
            catch (AccessConflictException)
            {
                return false;
            }
        }
    }

    private async Task WaitForBlockedAdministrationAsync(int blocker)
    {
        await using var monitor = new NpgsqlConnection(fixture.SetupConnectionString);
        await monitor.OpenAsync(Token);
        await using var query = new NpgsqlCommand(
            """
            SELECT EXISTS (
                SELECT FROM pg_stat_activity
                WHERE @blocker = ANY(pg_blocking_pids(pid))
                    AND query LIKE '%FROM access.memberships%FOR UPDATE%'
            )
            """,
            monitor
        );
        query.Parameters.AddWithValue("blocker", blocker);
        var deadline = Stopwatch.StartNew();
        while (deadline.Elapsed < TimeSpan.FromSeconds(10))
        {
            if (await query.ExecuteScalarAsync(Token) is true)
                return;

            await Task.Delay(TimeSpan.FromMilliseconds(25), Token);
        }

        Assert.Fail("The readmission did not reach the acting membership lock.");
    }

    private static async Task AddCsrfAsync(HttpClient client)
    {
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
    }

    private async Task GiveExistingTechnicalAuthorityAsync(Guid organizationId, Guid employeeId)
    {
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var update = new NpgsqlCommand(
            """
            UPDATE access.memberships
            SET "CanAdminister" = TRUE, "CanManageBusinessGrants" = TRUE
            WHERE "OrganizationId" = @organizationId AND "UserId" = @employeeId
            """,
            connection
        );
        update.Parameters.AddWithValue("organizationId", organizationId);
        update.Parameters.AddWithValue("employeeId", employeeId);
        Assert.Equal(1, await update.ExecuteNonQueryAsync(Token));
    }

    private sealed record Session(string CsrfToken);

    private sealed record InboxItem(ChecklistInboxItem? Onboarding);

    private sealed class MutableClock(DateTimeOffset now) : TimeProvider
    {
        internal DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}

using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class MembershipSuspensionTests(FoundationFixture fixture)
{
    [Fact]
    public async Task ScheduledSuspension_AtCutoff_DeniesAdmissionAndRemovesEligibility()
    {
        var token = TestContext.Current.CancellationToken;
        var clock = new TestClock(new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));
        const string zone = "America/New_York";
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        var employee = await fixture.Account(Guid.NewGuid().ToString());
        await using var globalOwner = fixture.Services(owner.Id, null, clock: clock);
        var organization = await globalOwner
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Departure studio", token);
        await using var admin = fixture.Services(owner.Id, organization.Id, clock: clock);
        var access = admin.GetRequiredService<IOrganizationAccess>();
        var calendar = await access.GetWorkingCalendarAsync(token);
        await access.SaveWorkingCalendarAsync(
            new(zone, calendar.WorkingDays.ToArray(), [], calendar.Version),
            token
        );
        var invitation = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync("employee@example.test", token);
        await using var globalEmployee = fixture.Services(
            employee.Id,
            null,
            "employee@example.test",
            clock
        );
        var employeeAccess = globalEmployee.GetRequiredService<IOrganizationAccess>();
        var employeeInvitations = globalEmployee.GetRequiredService<IOrganizationInvitations>();
        await employeeInvitations.AcceptAsync(invitation.Token, token);
        var independent = await employeeAccess.CreateAsync("Independent studio", token);
        await using var localEmployee = fixture.Services(
            employee.Id,
            organization.Id,
            clock: clock
        );
        var localAccess = localEmployee.GetRequiredService<IOrganizationAccess>();

        var permissions = admin.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(employee.Id, new(PersonnelPermissions.View, true, 0), token);
        var readiness = admin.GetRequiredService<IBusinessResponsibilityReadiness>();
        var directory = admin.GetRequiredService<IOrganizationMemberDirectory>();
        var member = Assert.Single(
            await access.ListMembersAsync(token),
            item => item.UserId == employee.Id
        );
        var request = new ScheduleMembershipSuspension(
            member.Version,
            new(2026, 11, 20),
            new(18, 0),
            zone
        );
        var cutoff = new DateTimeOffset(2026, 11, 20, 23, 0, 0, TimeSpan.Zero);

        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            localAccess.ScheduleMembershipSuspensionAsync(employee.Id, request, token)
        );
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            access.ScheduleMembershipSuspensionAsync(
                employee.Id,
                request with
                {
                    TimeZoneId = "UTC",
                },
                token
            )
        );
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            access.ScheduleMembershipSuspensionAsync(
                employee.Id,
                request with
                {
                    Date = new(2026, 11, 1),
                    Time = new(1, 30),
                },
                token
            )
        );
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            access.ScheduleMembershipSuspensionAsync(
                employee.Id,
                request with
                {
                    Date = new(2027, 3, 14),
                    Time = new(2, 30),
                },
                token
            )
        );
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            access.ScheduleMembershipSuspensionAsync(
                employee.Id,
                request with
                {
                    Date = new(2026, 10, 30),
                },
                token
            )
        );

        await access.ScheduleMembershipSuspensionAsync(employee.Id, request, token);
        var scheduled = Assert.Single(
            await access.ListMembersAsync(token),
            item => item.UserId == employee.Id
        );
        Assert.True(scheduled.IsActive);
        Assert.Equal(cutoff, scheduled.SuspensionAt);
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            access.CancelMembershipSuspensionAsync(employee.Id, member.Version, token)
        );
        await access.CancelMembershipSuspensionAsync(employee.Id, scheduled.Version, token);
        var cancelled = Assert.Single(
            await access.ListMembersAsync(token),
            item => item.UserId == employee.Id
        );
        Assert.True(cancelled.IsActive);
        Assert.Null(cancelled.SuspensionAt);
        await access.ScheduleMembershipSuspensionAsync(
            employee.Id,
            request with
            {
                ExpectedVersion = cancelled.Version,
            },
            token
        );

        clock.Now = cutoff.AddSeconds(-1);
        Assert.NotNull(await employeeAccess.ResolveAdmissionAsync(organization.Slug, token));
        Assert.Equal(organization.Id, (await localAccess.GetAsync(token)).Id);
        Assert.True(await readiness.IsReadyAsync(employee.Id, PersonnelPermissions.View, token));

        clock.Now = cutoff;
        var effective = await directory.FindAccessAsync(employee.Id, token);
        Assert.Equal(new(false, cutoff, zone), effective);
        Assert.DoesNotContain(
            await directory.ListActiveAsync(token),
            item => item.UserId == employee.Id
        );
        Assert.False(await readiness.IsReadyAsync(employee.Id, PersonnelPermissions.View, token));
        Assert.Null(await employeeAccess.ResolveAdmissionAsync(organization.Slug, token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => localAccess.GetAsync(token));
        Assert.Equal(independent.Id, Assert.Single(await employeeAccess.ListAsync(token)).Id);
        Assert.False(
            (await employeeInvitations.AcceptAsync(invitation.Token, token)).HasActiveMembership
        );
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            access.CancelMembershipSuspensionAsync(employee.Id, cancelled.Version + 1, token)
        );

        var history = await access.GetHistoryAsync(token);
        Assert.Equal(
            2,
            history.Count(item =>
                item.Details is MembershipSuspensionScheduledV1 detail
                && detail.MemberUserId == employee.Id
                && detail.SuspensionAt == cutoff
                && detail.TimeZoneId == zone
            )
        );
        Assert.Single(
            history,
            item =>
                item.Details is MembershipSuspensionCancelledV1 detail
                && detail.MemberUserId == employee.Id
                && detail.SuspensionAt == cutoff
        );
    }

    private sealed class TestClock(DateTimeOffset now) : TimeProvider
    {
        internal DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}

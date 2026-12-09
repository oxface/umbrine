using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.IntegrationTests;

public sealed partial class WorkingCalendarAndAbsenceTests
{
    [Fact]
    public async Task Unit_LeaveNotifications_AreScopedAndTrackCoverageReassignmentAndDecisions()
    {
        var (owner, organization) = await CreateOrganizationAsync();
        var requester = await AdmitMemberAsync(owner, organization);
        var coverer = await AdmitMemberAsync(owner, organization);
        var replacement = await AdmitMemberAsync(owner, organization);
        var unrelated = await AdmitMemberAsync(owner, organization);
        var person = await LinkPersonAsync(owner, organization, requester);
        await using var approverScope = fixture.Services(owner, organization);
        await using var requesterScope = fixture.Services(requester, organization);
        await using var covererScope = fixture.Services(coverer, organization);
        await using var replacementScope = fixture.Services(replacement, organization);
        await using var unrelatedScope = fixture.Services(unrelated, organization);
        var grants = approverScope.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner, new(AbsencePermissions.Approve, true, 0), Token);

        var approverNotices = approverScope.GetRequiredService<IMyLeaveNotifications>();
        var requesterNotices = requesterScope.GetRequiredService<IMyLeaveNotifications>();
        var covererNotices = covererScope.GetRequiredService<IMyLeaveNotifications>();
        var replacementNotices = replacementScope.GetRequiredService<IMyLeaveNotifications>();
        var unrelatedNotices = unrelatedScope.GetRequiredService<IMyLeaveNotifications>();

        async Task<AbsenceDetail> ChangeAsync(
            Guid actor,
            Func<IPersonnelAbsences, Task<AbsenceDetail>> change
        )
        {
            await using var scope = fixture.Services(actor, organization);
            return await change(scope.GetRequiredService<IPersonnelAbsences>());
        }

        var request = new RequestLeave(
            new(new(2035, 2, 1), new(2035, 2, 2), null),
            true,
            [owner],
            coverer
        );
        var leave = await ChangeAsync(requester, absences =>
            absences.RequestLeaveAsync(person.Slug, request, Token)
        );
        var approval = await NoticeAsync(approverNotices, LeaveNotificationKind.ApprovalRequested);
        var coverage = await NoticeAsync(covererNotices, LeaveNotificationKind.CoverageRequested);
        var currentCoverage = Assert.Single(await covererNotices.ListCurrentAsync(Token));
        var activityAt = Assert.IsType<DateTimeOffset>(currentCoverage.ActivityAt);
        var target = new NotificationEmailTarget("leave-fixture@example.test", activityAt);
        Assert.Empty((await requesterNotices.ListAsync(new(), Token)).Items);
        Assert.Empty((await unrelatedNotices.ListAsync(new(), Token)).Items);
        await Assert.ThrowsAsync<AbsenceNotFoundException>(() =>
            unrelatedNotices.MarkReadAsync(approval.Key, Token)
        );
        await approverNotices.MarkReadAsync(approval.Key, Token);

        var delivery = covererScope.GetRequiredService<ILeaveNotificationEmailDelivery>();
        var sent = new Dictionary<string, LeaveNotificationKey>();
        Task<bool> Send(
            string messageId,
            LeaveNotification notice,
            CancellationToken cancellationToken
        )
        {
            if (!target.Covers(notice.ActivityAt))
                return Task.FromResult(false);

            sent.Add(messageId, notice.Key);
            return Task.FromResult(true);
        }

        await covererNotices.MarkReadAsync(coverage.Key, Token);
        await delivery.DeliverAsync(_ => true, Send, Token);
        await delivery.DeliverAsync(_ => true, Send, Token);
        Assert.Equal(coverage.Key, Assert.Single(sent).Value);

        leave = await ChangeAsync(coverer, absences =>
            absences.DecideCoverageAsync(
                leave.Id,
                new(AbsenceDecision.Declined, leave.Version),
                Token
            )
        );
        var decline = await NoticeAsync(requesterNotices, LeaveNotificationKind.CoverageDeclined);
        await requesterNotices.MarkReadAsync(decline.Key, Token);
        Assert.Empty((await covererNotices.ListAsync(new(), Token)).Items);

        leave = await ChangeAsync(requester, absences =>
            absences.ChangeLeaveCovererAsync(leave.Id, new(replacement, leave.Version), Token)
        );
        Assert.Empty((await requesterNotices.ListAsync(new(), Token)).Items);
        Assert.True(
            (await NoticeAsync(approverNotices, LeaveNotificationKind.ApprovalRequested)).IsRead
        );
        Assert.False(
            (await NoticeAsync(replacementNotices, LeaveNotificationKind.CoverageRequested)).IsRead
        );

        leave = await ChangeAsync(replacement, absences =>
            absences.DecideCoverageAsync(
                leave.Id,
                new(AbsenceDecision.Declined, leave.Version),
                Token
            )
        );
        var nextDecline = await NoticeAsync(
            requesterNotices,
            LeaveNotificationKind.CoverageDeclined
        );
        Assert.NotEqual(decline.Key, nextDecline.Key);
        Assert.False(nextDecline.IsRead);
        leave = await ChangeAsync(requester, absences =>
            absences.ChangeLeaveCovererAsync(leave.Id, new(coverer, leave.Version), Token)
        );
        var newCoverage = await NoticeAsync(
            covererNotices,
            LeaveNotificationKind.CoverageRequested
        );
        Assert.NotEqual(coverage.Key, newCoverage.Key);
        Assert.False(newCoverage.IsRead);
        await delivery.DeliverAsync(_ => true, Send, Token);
        Assert.Equal(2, sent.Count);

        leave = await ChangeAsync(owner, absences =>
            absences.DecideLeaveAsync(
                leave.Id,
                new(AbsenceDecision.Accepted, leave.Version, null),
                Token
            )
        );
        Assert.Empty((await approverNotices.ListAsync(new(), Token)).Items);
        Assert.Empty((await requesterNotices.ListAsync(new(), Token)).Items);
        leave = await ChangeAsync(coverer, absences =>
            absences.DecideCoverageAsync(
                leave.Id,
                new(AbsenceDecision.Accepted, leave.Version),
                Token
            )
        );
        Assert.Equal(
            leave.Id,
            (await NoticeAsync(requesterNotices, LeaveNotificationKind.LeaveConfirmed))
                .Key
                .AbsenceId
        );

        await ChangeAsync(requester, absences =>
            absences.CancelLeaveAsync(leave.Id, new(leave.Version), Token)
        );
        Assert.Empty((await requesterNotices.ListAsync(new(), Token)).Items);
        await NoticeAsync(approverNotices, LeaveNotificationKind.LeaveCancelled);
        await NoticeAsync(covererNotices, LeaveNotificationKind.LeaveCancelled);
        Assert.Empty((await replacementNotices.ListAsync(new(), Token)).Items);

        leave = await ChangeAsync(requester, absences =>
            absences.RequestLeaveAsync(person.Slug, request, Token)
        );
        await ChangeAsync(owner, absences =>
            absences.DecideLeaveAsync(
                leave.Id,
                new(AbsenceDecision.Declined, leave.Version, "Private reason"),
                Token
            )
        );
        Assert.Equal(
            leave.Id,
            (await NoticeAsync(requesterNotices, LeaveNotificationKind.LeaveRejected)).Key.AbsenceId
        );
        Assert.All((await covererNotices.ListAsync(new(), Token)).Items, item =>
            Assert.NotEqual(leave.Id, item.Key.AbsenceId)
        );

        await grants.ChangeAsync(owner, new(AbsencePermissions.Approve, false, 1), Token);
        Assert.Empty((await approverNotices.ListAsync(new(), Token)).Items);
    }

    [Fact]
    public async Task Unit_LeaveEmailDelivery_UncoveredNoticeClaimsNoReceiptLease()
    {
        var (owner, organization) = await CreateOrganizationAsync();
        var requester = await AdmitMemberAsync(owner, organization);
        var coverer = await AdmitMemberAsync(owner, organization);
        var person = await LinkPersonAsync(owner, organization, requester);
        var claims = new ReceiptLeaseClaims();
        await using var approverScope = fixture.Services(owner, organization);
        await using var requesterScope = fixture.Services(requester, organization);
        await using var covererScope = fixture.Services(
            coverer,
            organization,
            configureServices: services =>
                services.AddDbContext<PersonnelDbContext>(options =>
                    options.AddInterceptors(claims)
                )
        );
        await approverScope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(AbsencePermissions.Approve, true, 0), Token);
        await requesterScope
            .GetRequiredService<IPersonnelAbsences>()
            .RequestLeaveAsync(
                person.Slug,
                new(new(new(2035, 2, 1), new(2035, 2, 2), null), true, [owner], coverer),
                Token
            );

        var notice = Assert.Single(
            await covererScope.GetRequiredService<IMyLeaveNotifications>().ListCurrentAsync(Token)
        );
        var activityAt = Assert.IsType<DateTimeOffset>(notice.ActivityAt);
        var before = new NotificationEmailTarget(
            "leave-fixture@example.test",
            activityAt.AddMinutes(1)
        );
        var covering = new NotificationEmailTarget("leave-fixture@example.test", activityAt);
        var sent = new List<LeaveNotificationKey>();
        Task<bool> Send(
            NotificationEmailTarget target,
            LeaveNotification current,
            CancellationToken cancellationToken
        )
        {
            if (!target.Covers(current.ActivityAt))
                return Task.FromResult(false);

            sent.Add(current.Key);
            return Task.FromResult(true);
        }

        var delivery = covererScope.GetRequiredService<ILeaveNotificationEmailDelivery>();
        var setupLocks = claims.Locks;
        await delivery.DeliverAsync(
            before.Covers,
            (_, current, token) => Send(before, current, token),
            Token
        );
        Assert.Empty(sent);
        Assert.Equal(setupLocks, claims.Locks);

        await delivery.DeliverAsync(
            covering.Covers,
            (_, current, token) => Send(covering, current, token),
            Token
        );
        Assert.Equal(notice.Key, Assert.Single(sent));
        Assert.True(claims.Locks > setupLocks);
    }

    private static async Task<LeaveNotification> NoticeAsync(
        IMyLeaveNotifications notices,
        LeaveNotificationKind kind
    )
    {
        var notice = Assert.Single((await notices.ListAsync(new(), Token)).Items);
        Assert.Equal(kind, notice.Key.Kind);
        return notice;
    }
}

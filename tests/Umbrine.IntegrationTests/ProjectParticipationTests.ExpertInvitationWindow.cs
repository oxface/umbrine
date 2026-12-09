using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class ProjectParticipationTests
{
    [Fact]
    public async Task ExpertInvitation_PendingAfterWindowEnded_IsHiddenAndNotAnswerable()
    {
        var clock = new MutableClock(new(2035, 6, 15, 9, 0, 0, TimeSpan.Zero));
        var setup = await SetupRequesterAsync("Expert invitation window", clock);
        await using var manager = fixture.Services(setup.Account, setup.Organization, clock: clock);
        await manager
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(
                setup.Account,
                new(ProjectPermissions.ManageExpertRequests, true, 0),
                Token
            );
        var answering = await AddLinkedMemberAsync(manager, "Morgan Vale");
        var silent = await AddLinkedMemberAsync(manager, "Quinn Ash");
        var directory = manager.GetRequiredService<IPersonnelDirectory>();
        var experts = manager.GetRequiredService<IExpertRequests>();
        var request = await experts.SendAsync(
            new(
                "Pre-sales discovery call",
                "Join a bare-metal Kubernetes discovery call.",
                new(2035, 6, 20),
                new(2035, 6, 22),
                [
                    (await directory.FindByUserAsync(answering, Token))!.Id,
                    (await directory.FindByUserAsync(silent, Token))!.Id,
                ]
            ),
            Token
        );
        await using var answeringScope = fixture.Services(
            answering,
            setup.Organization,
            clock: clock
        );
        await using var silentScope = fixture.Services(silent, setup.Organization, clock: clock);
        var answeringInvitations = answeringScope.GetRequiredService<IExpertInvitations>();
        var silentInvitations = silentScope.GetRequiredService<IExpertInvitations>();

        // Each read uses a fresh scope so it sees the answers, not state tracked by the sender.
        async Task<ExpertRequestDetail> ReadRequestAsync()
        {
            await using var reader = fixture.Services(
                setup.Account,
                setup.Organization,
                clock: clock
            );
            return await reader
                .GetRequiredService<IExpertRequests>()
                .GetRequestAsync(request.Id, Token);
        }

        // The window's last day still lists and accepts the invitation.
        clock.Now = new(2035, 6, 22, 9, 0, 0, TimeSpan.Zero);
        var lastDay = Assert.Single(await silentInvitations.ListPendingAsync(Token));
        Assert.Single(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(silentScope, "expert.", Token)
        );
        var accepted = await answeringInvitations.AnswerAsync(
            Assert.Single(await answeringInvitations.ListPendingAsync(Token)).Id,
            new(ExpertInvitationDecision.Accept),
            Token
        );
        Assert.Equal(ExpertInvitationStatus.Accepted, accepted.Status);
        Assert.Equal(2, (await ReadRequestAsync()).Invitations.Count);

        // The next day the unanswered invitation disappears from every read and action.
        clock.Now = new(2035, 6, 23, 9, 0, 0, TimeSpan.Zero);
        Assert.Empty(await silentInvitations.ListPendingAsync(Token));
        Assert.Empty(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(silentScope, "expert.", Token)
        );
        await Assert.ThrowsAsync<ProjectNotFoundException>(() =>
            silentInvitations.GetInvitationAsync(lastDay.Id, Token)
        );
        await Assert.ThrowsAsync<ProjectNotFoundException>(() =>
            silentInvitations.AnswerAsync(lastDay.Id, new(ExpertInvitationDecision.Decline), Token)
        );
        var managed = await ReadRequestAsync();
        var visible = Assert.Single(managed.Invitations);
        Assert.Equal(ExpertInvitationStatus.Accepted, visible.Status);
        Assert.Equal(
            ExpertInvitationStatus.Accepted,
            (await answeringInvitations.GetInvitationAsync(accepted.Id, Token)).Status
        );

        // Nothing was deleted or answered: the invitation is hidden only by the date.
        clock.Now = new(2035, 6, 22, 9, 0, 0, TimeSpan.Zero);
        Assert.Equal(lastDay.Id, Assert.Single(await silentInvitations.ListPendingAsync(Token)).Id);
        Assert.Equal(2, (await ReadRequestAsync()).Invitations.Count);
    }
}

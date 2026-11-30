using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class WorkspaceAdministrationTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task WorkspaceAdministration_SoleFounder_RejectsSuspensionAndLossOfAuthority()
    {
        var owner = await NewUserAsync();
        var organization = await CreateOrganizationAsync(owner);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        var access = scope.GetRequiredService<IOrganizationAccess>();
        var founder = Assert.Single(await access.ListMembersAsync(Token));

        await ValidationAsync(
            "membership.last-technical-administrator",
            () => access.SuspendMembershipAsync(owner.Id, founder.Version, Token)
        );
        await ValidationAsync(
            "membership.last-technical-administrator",
            () =>
                access.ScheduleMembershipSuspensionAsync(owner.Id, Schedule(founder.Version), Token)
        );
        await ValidationAsync(
            "membership.last-technical-administrator",
            () =>
                access.ChangeTechnicalAdministrationAsync(
                    owner.Id,
                    new(founder.Version, false),
                    Token
                )
        );
        await ValidationAsync(
            "membership.last-business-grant-administrator",
            () =>
                access.ChangeBusinessGrantAuthorityAsync(
                    owner.Id,
                    new(founder.Version, false),
                    Token
                )
        );
        Assert.Equal(founder, Assert.Single(await access.ListMembersAsync(Token)));
        Assert.DoesNotContain(
            await access.GetHistoryAsync(Token),
            entry =>
                entry.Details
                    is MembershipSuspendedV1
                        or MembershipSuspensionScheduledV1
                        or TechnicalAdministrationChangedV1
                        or BusinessGrantAuthorityChangedV1
        );
    }

    [Fact]
    public async Task WorkspaceAdministration_IndependentDelegation_SeparatesActionsAndAuditsSuccession()
    {
        var owner = await NewUserAsync();
        var technical = await NewUserAsync();
        var grantManager = await NewUserAsync();
        var organization = await CreateOrganizationAsync(owner);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        await using var technicalScope = fixture.Services(technical.Id, organization.Id);
        await using var grantScope = fixture.Services(grantManager.Id, organization.Id);
        var founder = scope.GetRequiredService<IOrganizationAccess>();
        var technicalAccess = technicalScope.GetRequiredService<IOrganizationAccess>();
        var grantAccess = grantScope.GetRequiredService<IOrganizationAccess>();
        await AdmitAsync(scope, technical);
        await AdmitAsync(scope, grantManager);
        await founder.ChangeTechnicalAdministrationAsync(technical.Id, new(1, true), Token);
        await founder.ChangeBusinessGrantAuthorityAsync(grantManager.Id, new(1, true), Token);

        var members = await founder.ListMembersAsync(Token);
        var ownerVersion = members.Single(member => member.UserId == owner.Id).Version;
        var technicalVersion = members.Single(member => member.UserId == technical.Id).Version;
        var grantVersion = members.Single(member => member.UserId == grantManager.Id).Version;
        Assert.True((await technicalAccess.GetAsync(Token)).CanAdminister);
        Assert.False((await technicalAccess.GetAsync(Token)).CanManageBusinessGrants);
        Assert.True((await grantAccess.GetAsync(Token)).CanManageBusinessGrants);
        Assert.False((await grantAccess.GetAsync(Token)).CanAdminister);
        Assert.Equal(3, (await grantAccess.ListMembersAsync(Token)).Count);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            technicalAccess.ChangeBusinessGrantAuthorityAsync(
                technical.Id,
                new(technicalVersion, true),
                Token
            )
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            grantAccess.ChangeTechnicalAdministrationAsync(
                grantManager.Id,
                new(grantVersion, true),
                Token
            )
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            grantAccess.SuspendMembershipAsync(owner.Id, ownerVersion, Token)
        );
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            founder.ChangeBusinessGrantAuthorityAsync(technical.Id, new(1, true), Token)
        );

        await founder.ChangeBusinessGrantAuthorityAsync(owner.Id, new(ownerVersion, false), Token);
        Assert.True((await founder.GetAsync(Token)).CanAdminister);
        Assert.False((await founder.GetAsync(Token)).CanManageBusinessGrants);
        await ValidationAsync(
            "membership.last-business-grant-administrator",
            () => technicalAccess.SuspendMembershipAsync(grantManager.Id, grantVersion, Token)
        );
        await technicalAccess.SuspendMembershipAsync(owner.Id, ownerVersion + 1, Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() => founder.GetAsync(Token));

        var history = await technicalAccess.GetHistoryAsync(Token);
        Assert.Contains(
            history,
            entry =>
                entry.ActorId == owner.Id.ToString("D")
                && entry.Details is TechnicalAdministrationChangedV1 { IsGranted: true } change
                && change.MemberUserId == technical.Id
        );
        Assert.Contains(
            history,
            entry =>
                entry.ActorId == owner.Id.ToString("D")
                && entry.Details is BusinessGrantAuthorityChangedV1 { IsGranted: false } change
                && change.MemberUserId == owner.Id
        );
        Assert.Contains(
            history,
            entry =>
                entry.ActorId == technical.Id.ToString("D")
                && entry.Details is MembershipSuspendedV1 change
                && change.MemberUserId == owner.Id
        );
    }

    [Fact]
    public async Task WorkspaceAdministration_ConcurrentSelfCutoffs_LeavesOneUnscheduledHolder()
    {
        var owner = await NewUserAsync();
        var successor = await NewUserAsync();
        var organization = await CreateOrganizationAsync(owner);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        await using var successorScope = fixture.Services(successor.Id, organization.Id);
        var ownerAccess = scope.GetRequiredService<IOrganizationAccess>();
        var successorAccess = successorScope.GetRequiredService<IOrganizationAccess>();
        await AdmitAsync(scope, successor);
        await ownerAccess.ChangeTechnicalAdministrationAsync(successor.Id, new(1, true), Token);
        await ownerAccess.ChangeBusinessGrantAuthorityAsync(successor.Id, new(2, true), Token);

        var results = await Task.WhenAll(
            ScheduleOwnCutoffAsync(ownerAccess, owner.Id, 1),
            ScheduleOwnCutoffAsync(successorAccess, successor.Id, 3)
        );
        Assert.Single(results, result => result is null);
        Assert.Single(results, result => result == "membership.last-technical-administrator");
        var continuing = Assert.Single(
            await ownerAccess.ListMembersAsync(Token),
            member => member.SuspensionAt is null
        );
        Assert.True(continuing.CanAdminister && continuing.CanManageBusinessGrants);
        var scheduled = Assert.Single(
            await ownerAccess.ListMembersAsync(Token),
            member => member.SuspensionAt.HasValue
        );
        var remainingAccess = continuing.UserId == owner.Id ? ownerAccess : successorAccess;
        await ValidationAsync(
            "membership.last-technical-administrator",
            () =>
                remainingAccess.SuspendMembershipAsync(continuing.UserId, continuing.Version, Token)
        );
        await remainingAccess.CancelMembershipSuspensionAsync(
            scheduled.UserId,
            scheduled.Version,
            Token
        );
        await remainingAccess.SuspendMembershipAsync(continuing.UserId, continuing.Version, Token);
    }

    private static async Task<string?> ScheduleOwnCutoffAsync(
        IOrganizationAccess access,
        Guid userId,
        long version
    )
    {
        try
        {
            await access.ScheduleMembershipSuspensionAsync(userId, Schedule(version), Token);
            return null;
        }
        catch (AccessValidationException error)
        {
            return error.Code;
        }
    }

    private static ScheduleMembershipSuspension Schedule(long version) =>
        new(version, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2), new TimeOnly(18, 0), "UTC");

    private Task<ApplicationUser> NewUserAsync() => fixture.Account(Guid.NewGuid().ToString("D"));

    private async Task<OrganizationSummary> CreateOrganizationAsync(ApplicationUser owner)
    {
        await using var global = fixture.Services(owner.Id, null);
        return await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Administration continuity", Token);
    }

    private async Task AdmitAsync(IServiceProvider administration, ApplicationUser user)
    {
        var email = $"{user.Id:N}@example.test";
        var invitation = await administration
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using var invited = fixture.Services(user.Id, null, email);
        await invited
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invitation.Token, Token);
    }

    private static async Task ValidationAsync(string code, Func<Task> operation) =>
        Assert.Equal(code, (await Assert.ThrowsAsync<AccessValidationException>(operation)).Code);
}

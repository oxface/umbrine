using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class NotificationAudienceTests(FoundationFixture fixture)
{
    private static readonly DateTimeOffset Start = new(2026, 3, 2, 9, 0, 0, TimeSpan.Zero);
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task NotificationAudience_FoundingAdministrator_EmailCoversActivityFromAdmission()
    {
        var clock = new MutableClock(Start);
        var user = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(user.Id, null, clock: clock);
        var audience = global.GetRequiredService<INotificationAudience>();
        await audience.RecordVerifiedEmailAsync(user.Id, Address(user.Id), Token);
        clock.Advance(TimeSpan.FromMinutes(5));
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Notification admission", Token);
        var admittedAt = clock.GetUtcNow();
        clock.Advance(TimeSpan.FromMinutes(5));

        var target = await audience.FindEmailTargetAsync(organization.Id, user.Id, Token);

        Assert.NotNull(target);
        Assert.Equal(Address(user.Id), target.Address);
        Assert.Equal(admittedAt, target.EmailSince);
        Assert.False(target.Covers(admittedAt.AddSeconds(-1)));
        Assert.True(target.Covers(admittedAt));
        Assert.True(target.Covers(clock.GetUtcNow()));
        Assert.False(target.Covers(null));
    }

    [Fact]
    public async Task NotificationAudience_FirstVerifiedEmail_StartsCoverageUntilAddressIsCleared()
    {
        var clock = new MutableClock(Start);
        var user = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(user.Id, null, clock: clock);
        var audience = global.GetRequiredService<INotificationAudience>();
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Notification address", Token);
        Assert.Null(await audience.FindEmailTargetAsync(organization.Id, user.Id, Token));

        clock.Advance(TimeSpan.FromMinutes(5));
        var verifiedAt = clock.GetUtcNow();
        await audience.RecordVerifiedEmailAsync(user.Id, Address(user.Id), Token);
        Assert.Equal(
            verifiedAt,
            (await audience.FindEmailTargetAsync(organization.Id, user.Id, Token))!.EmailSince
        );

        clock.Advance(TimeSpan.FromMinutes(5));
        await audience.RecordVerifiedEmailAsync(user.Id, $"changed-{Address(user.Id)}", Token);
        var changed = await audience.FindEmailTargetAsync(organization.Id, user.Id, Token);
        Assert.Equal($"changed-{Address(user.Id)}", changed!.Address);
        Assert.Equal(verifiedAt, changed.EmailSince);

        clock.Advance(TimeSpan.FromMinutes(5));
        await audience.RecordVerifiedEmailAsync(user.Id, null, Token);
        Assert.Null(await audience.FindEmailTargetAsync(organization.Id, user.Id, Token));

        clock.Advance(TimeSpan.FromMinutes(5));
        var reverifiedAt = clock.GetUtcNow();
        await audience.RecordVerifiedEmailAsync(user.Id, Address(user.Id), Token);
        Assert.Equal(
            reverifiedAt,
            (await audience.FindEmailTargetAsync(organization.Id, user.Id, Token))!.EmailSince
        );
    }

    [Fact]
    public async Task NotificationAudience_InvitationAndReadmission_MoveCoverageToEachAdmission()
    {
        var clock = new MutableClock(Start);
        var (owner, organization) = await OrganizationAsync(clock);
        await using var administration = fixture.Services(owner, organization.Id, clock: clock);
        var member = await fixture.Account(Guid.NewGuid().ToString());
        var address = Address(member.Id);
        var audience = administration.GetRequiredService<INotificationAudience>();
        await audience.RecordVerifiedEmailAsync(member.Id, address, Token);
        var invitation = await administration
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(address, Token);

        clock.Advance(TimeSpan.FromMinutes(5));
        var admittedAt = clock.GetUtcNow();
        await using (var invited = fixture.Services(member.Id, null, address, clock))
            await invited
                .GetRequiredService<IOrganizationInvitations>()
                .AcceptAsync(invitation.Token, Token);

        Assert.Equal(
            admittedAt,
            (await audience.FindEmailTargetAsync(organization.Id, member.Id, Token))!.EmailSince
        );

        var access = administration.GetRequiredService<IOrganizationAccess>();
        clock.Advance(TimeSpan.FromMinutes(5));
        await access.SuspendMembershipAsync(member.Id, 1, Token);
        Assert.Null(await audience.FindEmailTargetAsync(organization.Id, member.Id, Token));

        clock.Advance(TimeSpan.FromMinutes(5));
        var readmittedAt = clock.GetUtcNow();
        await access.ReadmitMembershipAsync(member.Id, new(2, "Returned to the team"), Token);
        var target = await audience.FindEmailTargetAsync(organization.Id, member.Id, Token);
        Assert.Equal(readmittedAt, target!.EmailSince);
        Assert.False(target.Covers(admittedAt));
    }

    [Fact]
    public async Task NotificationAudience_EmailReenabled_StartsCoverageAtReenablement()
    {
        var clock = new MutableClock(Start);
        var (owner, organization) = await OrganizationAsync(clock);
        await using var scope = fixture.Services(owner, organization.Id, clock: clock);
        var audience = scope.GetRequiredService<INotificationAudience>();
        var preferences = scope.GetRequiredService<IWorkflowEmailPreferences>();
        await audience.RecordVerifiedEmailAsync(owner, Address(owner), Token);
        var initial = await audience.FindEmailTargetAsync(organization.Id, owner, Token);

        clock.Advance(TimeSpan.FromMinutes(5));
        await preferences.SaveAsync(new(true), Token);
        Assert.Equal(
            initial!.EmailSince,
            (await audience.FindEmailTargetAsync(organization.Id, owner, Token))!.EmailSince
        );

        clock.Advance(TimeSpan.FromMinutes(5));
        await preferences.SaveAsync(new(false), Token);
        Assert.Null(await audience.FindEmailTargetAsync(organization.Id, owner, Token));

        clock.Advance(TimeSpan.FromMinutes(5));
        var enabledAt = clock.GetUtcNow();
        await preferences.SaveAsync(new(true), Token);
        clock.Advance(TimeSpan.FromMinutes(5));
        await preferences.SaveAsync(new(true), Token);
        Assert.Equal(
            enabledAt,
            (await audience.FindEmailTargetAsync(organization.Id, owner, Token))!.EmailSince
        );
    }

    [Fact]
    public async Task NotificationAudience_OrganizationSuspended_HasNoEmailTarget()
    {
        var clock = new MutableClock(Start);
        var (owner, organization) = await OrganizationAsync(clock);
        await using var scope = fixture.Services(owner, organization.Id, clock: clock);
        var audience = scope.GetRequiredService<INotificationAudience>();
        await audience.RecordVerifiedEmailAsync(owner, Address(owner), Token);
        Assert.NotNull(await audience.FindEmailTargetAsync(organization.Id, owner, Token));

        await SetOrganizationActiveAsync(organization.Id, false);
        try
        {
            Assert.Null(await audience.FindEmailTargetAsync(organization.Id, owner, Token));
        }
        finally
        {
            await SetOrganizationActiveAsync(organization.Id, true);
        }
    }

    private async Task<(Guid Owner, OrganizationSummary Organization)> OrganizationAsync(
        TimeProvider clock
    )
    {
        var owner = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        await using var global = fixture.Services(owner, null, clock: clock);
        return (
            owner,
            await global
                .GetRequiredService<IOrganizationAccess>()
                .CreateAsync("Notification audience", Token)
        );
    }

    private async Task SetOrganizationActiveAsync(Guid organizationId, bool isActive)
    {
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(CancellationToken.None);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO access.organization_availability ("OrganizationId", "IsActive", "Version")
            VALUES (@id, @active, 1)
            ON CONFLICT ("OrganizationId") DO UPDATE
            SET "IsActive" = EXCLUDED."IsActive", "Version" = organization_availability."Version" + 1
            """,
            connection
        );
        command.Parameters.AddWithValue("id", organizationId);
        command.Parameters.AddWithValue("active", isActive);
        await command.ExecuteNonQueryAsync(CancellationToken.None);
    }

    private static string Address(Guid userId) => $"notices-{userId:N}@example.test";

    private sealed class MutableClock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset current = now;

        public override DateTimeOffset GetUtcNow() => current;

        public void Advance(TimeSpan duration) => current += duration;
    }
}

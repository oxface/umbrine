using System.Net;
using System.Net.Http.Json;
using Gloaming.Messaging.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InvitationDeliveryTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FailedOutboxInsertRollsBackInvitationAndAudit()
    {
        var (owner, organization) = await Organization();
        await using var admin = fixture.Services(owner, organization.Id);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var install = new NpgsqlCommand(
            """
            CREATE FUNCTION access.reject_email() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN RAISE EXCEPTION 'test enqueue failure'; END; $$;
            CREATE TRIGGER reject_email BEFORE INSERT ON access.outbox_messages
            FOR EACH ROW EXECUTE FUNCTION access.reject_email();
            """,
            connection
        );
        await install.ExecuteNonQueryAsync(Token);
        try
        {
            await Assert.ThrowsAnyAsync<Microsoft.EntityFrameworkCore.DbUpdateException>(() =>
                admin
                    .GetRequiredService<IOrganizationInvitations>()
                    .CreateAsync("rollback@example.test", Token)
            );
            Assert.Empty(
                (
                    await admin
                        .GetRequiredService<IOrganizationInvitations>()
                        .ListAsync(new(), Token)
                ).Items
            );
            Assert.DoesNotContain(
                await admin.GetRequiredService<IOrganizationAccess>().GetHistoryAsync(Token),
                entry => entry.Action == "invitation.created"
            );
        }
        finally
        {
            await using var cleanup = new NpgsqlCommand(
                "DROP TRIGGER reject_email ON access.outbox_messages; DROP FUNCTION access.reject_email();",
                connection
            );
            await cleanup.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task WorkerSuppressesRevokedAcceptedAndExpiredInvitations()
    {
        var (owner, organization) = await Organization();
        await using var admin = fixture.Services(owner, organization.Id);
        var invitations = admin.GetRequiredService<IOrganizationInvitations>();
        var revoked = await invitations.CreateAsync("revoked@example.test", Token);
        await invitations.RevokeAsync(revoked.Invitation.Id, 1, Token);
        var accepted = await invitations.CreateAsync("accepted@example.test", Token);
        var user = await fixture.Account(Guid.NewGuid().ToString());
        await using var recipient = fixture.Services(user.Id, null, "accepted@example.test");
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(accepted.Token, Token);
        var expired = await invitations.CreateAsync("expired@example.test", Token);
        await using (var connection = new NpgsqlConnection(fixture.SetupConnectionString))
        {
            await connection.OpenAsync(Token);
            await using var expire = new NpgsqlCommand(
                "UPDATE access.invitations SET \"ExpiresAt\" = now() - interval '1 day' WHERE \"Id\" = @id",
                connection
            );
            expire.Parameters.AddWithValue("id", expired.Invitation.Id);
            await expire.ExecuteNonQueryAsync(Token);
        }

        await fixture.DrainEmails();
        Assert.DoesNotContain(fixture.Emails.Messages, email =>
            email.Token == revoked.Token
            || email.Token == accepted.Token
            || email.Token == expired.Token
        );
    }

    [Fact]
    public async Task Worker_ReadmissionSupersedesQueuedInvitation_CompletesWithoutSending()
    {
        const string email = "returning@example.test";
        var (owner, organization) = await Organization();
        var (otherOwner, otherOrganization) = await Organization();
        var user = await fixture.Account(Guid.NewGuid().ToString());
        await using var admin = fixture.Services(owner, organization.Id);
        await using var otherAdmin = fixture.Services(otherOwner, otherOrganization.Id);
        await using var recipient = fixture.Services(user.Id, null, email);
        var invitations = admin.GetRequiredService<IOrganizationInvitations>();
        var access = admin.GetRequiredService<IOrganizationAccess>();
        var original = await invitations.CreateAsync(email, Token);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(original.Token, Token);
        await access.SuspendMembershipAsync(user.Id, 1, Token);
        var beforeReadmission = await invitations.CreateAsync(email, Token);
        await fixture.DrainEmails();
        Assert.Single(fixture.Emails.Messages, message => message.Token == beforeReadmission.Token);
        await invitations.RevokeAsync(
            beforeReadmission.Invitation.Id,
            beforeReadmission.Invitation.Version,
            Token
        );

        var superseded = await invitations.CreateAsync("Returning@EXAMPLE.test", Token);
        var differentRecipient = await invitations.CreateAsync("other@example.test", Token);
        var differentOrganization = await otherAdmin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await access.ReadmitMembershipAsync(user.Id, new(2, "Confirmed return"), Token);

        await using var delivery = fixture.DeliveryServices();
        await using var scope = delivery.CreateAsyncScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<
            IOutboxDispatcher<AccessDbContext>
        >();
        Assert.Equal(OutboxDispatchResult.Published, await dispatcher.DispatchNextAsync(Token));
        Assert.Equal(OutboxDispatchResult.Published, await dispatcher.DispatchNextAsync(Token));
        Assert.Equal(OutboxDispatchResult.Published, await dispatcher.DispatchNextAsync(Token));
        Assert.Equal(OutboxDispatchResult.NoWork, await dispatcher.DispatchNextAsync(Token));
        Assert.DoesNotContain(fixture.Emails.Messages, message =>
            message.Token == superseded.Token
        );
        Assert.Single(fixture.Emails.Messages, message =>
            message.Token == differentRecipient.Token
        );
        Assert.Single(fixture.Emails.Messages, message =>
            message.Token == differentOrganization.Token
        );

        await invitations.RevokeAsync(
            superseded.Invitation.Id,
            superseded.Invitation.Version,
            Token
        );
        var fresh = await invitations.CreateAsync(email, Token);
        Assert.Equal(OutboxDispatchResult.Published, await dispatcher.DispatchNextAsync(Token));
        Assert.Single(fixture.Emails.Messages, message => message.Token == fresh.Token);
    }

    [Fact]
    public async Task Worker_OrganizationSuspended_WithholdsInvitationUntilReactivated()
    {
        var name = $"Suspended delivery {Guid.NewGuid():N}";
        var email = $"withheld-{Guid.NewGuid():N}@example.test";
        var (owner, organization) = await Organization(name);
        await using var admin = fixture.Services(owner, organization.Id);
        await fixture.DrainEmails();
        var invitation = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await SetOrganizationActiveAsync(organization.Id, false);
        try
        {
            await using var delivery = fixture.DeliveryServices();
            await using var scope = delivery.CreateAsyncScope();
            var dispatcher = scope.ServiceProvider.GetRequiredService<
                IOutboxDispatcher<AccessDbContext>
            >();
            var withheld = await Assert.ThrowsAnyAsync<Exception>(() =>
                dispatcher.DispatchNextAsync(Token)
            );
            Assert.DoesNotContain(email, withheld.Message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(name, withheld.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(invitation.Token, withheld.Message, StringComparison.Ordinal);
            await Assert.ThrowsAnyAsync<Exception>(() => dispatcher.DispatchNextAsync(Token));

            var queued = await OutboxStateAsync(organization.Id);
            Assert.Null(queued.DispatchedAt);
            Assert.Null(queued.DeadLetteredAt);
            Assert.Equal("organization-suspended", queued.LastFailureCode);
            Assert.Equal(2, queued.FailuresSinceRedrive);
            Assert.DoesNotContain(fixture.Emails.Messages, message =>
                message.Token == invitation.Token
            );

            await SetOrganizationActiveAsync(organization.Id, true);
            Assert.Equal(OutboxDispatchResult.Published, await dispatcher.DispatchNextAsync(Token));
            Assert.NotNull((await OutboxStateAsync(organization.Id)).DispatchedAt);
            Assert.Single(fixture.Emails.Messages, message => message.Token == invitation.Token);
        }
        finally
        {
            await SetOrganizationActiveAsync(organization.Id, true);
            await fixture.DrainEmails();
        }
    }

    [Fact]
    public async Task Worker_InvitationExpiresWhileOrganizationSuspended_CompletesWithoutSending()
    {
        var (owner, organization) = await Organization();
        await using var admin = fixture.Services(owner, organization.Id);
        await fixture.DrainEmails();
        var invitation = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync($"expiring-{Guid.NewGuid():N}@example.test", Token);
        await SetOrganizationActiveAsync(organization.Id, false);
        try
        {
            await using var delivery = fixture.DeliveryServices();
            await using var scope = delivery.CreateAsyncScope();
            var dispatcher = scope.ServiceProvider.GetRequiredService<
                IOutboxDispatcher<AccessDbContext>
            >();
            await Assert.ThrowsAnyAsync<Exception>(() => dispatcher.DispatchNextAsync(Token));
            await ExpireInvitationAsync(invitation.Invitation.Id);

            Assert.Equal(OutboxDispatchResult.Published, await dispatcher.DispatchNextAsync(Token));
            var completed = await OutboxStateAsync(organization.Id);
            Assert.NotNull(completed.DispatchedAt);
            Assert.Null(completed.DeadLetteredAt);
            Assert.DoesNotContain(fixture.Emails.Messages, message =>
                message.Token == invitation.Token
            );
        }
        finally
        {
            await SetOrganizationActiveAsync(organization.Id, true);
            await fixture.DrainEmails();
        }
    }

    [Fact]
    public async Task Worker_SenderFailure_RetriesAsDeliveryFailure()
    {
        var (owner, organization) = await Organization();
        await using var admin = fixture.Services(owner, organization.Id);
        await fixture.DrainEmails();
        var invitation = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync($"outage-{Guid.NewGuid():N}@example.test", Token);
        fixture.Emails.IsAvailable = false;
        try
        {
            await using var delivery = fixture.DeliveryServices();
            await using var scope = delivery.CreateAsyncScope();
            var dispatcher = scope.ServiceProvider.GetRequiredService<
                IOutboxDispatcher<AccessDbContext>
            >();
            await Assert.ThrowsAsync<IOException>(() => dispatcher.DispatchNextAsync(Token));

            var queued = await OutboxStateAsync(organization.Id);
            Assert.Null(queued.DispatchedAt);
            Assert.Null(queued.DeadLetteredAt);
            Assert.Equal("delivery-failed", queued.LastFailureCode);

            fixture.Emails.IsAvailable = true;
            Assert.Equal(OutboxDispatchResult.Published, await dispatcher.DispatchNextAsync(Token));
            Assert.Single(fixture.Emails.Messages, message => message.Token == invitation.Token);
        }
        finally
        {
            fixture.Emails.IsAvailable = true;
            await fixture.DrainEmails();
        }
    }

    [Fact]
    public async Task WorkerAndProducerHaveSeparateRestrictedDatabasePermissions()
    {
        await using (var worker = new NpgsqlConnection(fixture.WorkerConnectionString))
        {
            await worker.OpenAsync(Token);
            await using var availability = new NpgsqlCommand(
                "SELECT count(*) FROM access.organization_availability",
                worker
            );
            Assert.NotNull(await availability.ExecuteScalarAsync(Token));
        }

        foreach (
            var (connectionString, sql) in new[]
            {
                (fixture.WorkerConnectionString, "SELECT * FROM access.memberships"),
                (
                    fixture.WorkerConnectionString,
                    "UPDATE access.organization_availability SET \"IsActive\" = true"
                ),
                (
                    fixture.WorkerConnectionString,
                    "INSERT INTO access.organization_availability DEFAULT VALUES"
                ),
                (
                    fixture.WorkerConnectionString,
                    "INSERT INTO access.outbox_messages DEFAULT VALUES"
                ),
                (fixture.ConnectionString, "UPDATE access.outbox_messages SET attempts = attempts"),
                (fixture.WorkerConnectionString, "DELETE FROM access.outbox_messages"),
                (
                    fixture.ConnectionString,
                    "SELECT access.invitation_superseded_by_readmission(uuidv7(), uuidv7())"
                ),
                (
                    fixture.OperatorConnectionString,
                    "SELECT access.invitation_superseded_by_readmission(uuidv7(), uuidv7())"
                ),
            }
        )
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(Token);
            await using var command = new NpgsqlCommand(sql, connection);
            var error = await Assert.ThrowsAsync<PostgresException>(() =>
                command.ExecuteNonQueryAsync(Token)
            );
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
        }
    }

    [Fact]
    public async Task LocalTrustAllowsUnverifiedConfiguredIssuerButRejectsAmbiguousEmail()
    {
        var (owner, organization) = await Organization();
        await using var admin = fixture.Services(owner, organization.Id);
        var invitation = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync("local@example.test", Token);
        await using var application = new FoundationApplication(
            fixture.ConnectionString,
            new EphemeralDataProtectionProvider(),
            "Development",
            true
        );
        using var client = application.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );
        client.DefaultRequestHeaders.Add("Test-Subject", Guid.NewGuid().ToString());
        client.DefaultRequestHeaders.Add("Test-Email", "local@example.test");
        client.DefaultRequestHeaders.Add("Test-Email-Verified", "false");
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        var path = $"/api/invitations/{invitation.Token}";
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(path, Token)).StatusCode);
        client.DefaultRequestHeaders.Add("Test-Issuer", "https://other-identity.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path, Token)).StatusCode);
        client.DefaultRequestHeaders.Remove("Test-Issuer");
        client.DefaultRequestHeaders.Add("Test-Email", "extra@example.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path, Token)).StatusCode);
        client.DefaultRequestHeaders.Remove("Test-Email");
        client.DefaultRequestHeaders.Add("Test-Email", "local@example.test");
        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsync($"{path}/accept", null, Token)).StatusCode
        );
    }

    [Fact]
    public async Task LocalTrustSettingIsRejectedOutsideDevelopment()
    {
        await using var application = new FoundationApplication(
            fixture.ConnectionString,
            new EphemeralDataProtectionProvider(),
            "Production",
            true
        );
        var error = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await Task.Yield();
            using var client = application.CreateClient();
        });
        Assert.Contains("allowed only in Development", error.Message, StringComparison.Ordinal);
    }

    private async Task<(Guid Owner, OrganizationSummary Organization)> Organization(
        string name = "Delivery checks"
    )
    {
        var owner = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        await using var services = fixture.Services(owner, null);
        return (
            owner,
            await services.GetRequiredService<IOrganizationAccess>().CreateAsync(name, Token)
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

    private async Task ExpireInvitationAsync(Guid invitationId)
    {
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var expire = new NpgsqlCommand(
            "UPDATE access.invitations SET \"ExpiresAt\" = now() - interval '1 minute' WHERE \"Id\" = @id",
            connection
        );
        expire.Parameters.AddWithValue("id", invitationId);
        await expire.ExecuteNonQueryAsync(Token);
    }

    private async Task<OutboxState> OutboxStateAsync(Guid organizationId)
    {
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(
            """
            SELECT dispatched_at, dead_lettered_at, last_failure_code, failures_since_redrive
            FROM access.outbox_messages
            WHERE owner_key = @tenant
            """,
            connection
        );
        command.Parameters.AddWithValue("tenant", organizationId.ToString("D"));
        await using var reader = await command.ExecuteReaderAsync(Token);
        Assert.True(await reader.ReadAsync(Token));
        var state = new OutboxState(
            await reader.IsDBNullAsync(0, Token) ? null : reader.GetFieldValue<DateTimeOffset>(0),
            await reader.IsDBNullAsync(1, Token) ? null : reader.GetFieldValue<DateTimeOffset>(1),
            await reader.IsDBNullAsync(2, Token) ? null : reader.GetString(2),
            reader.GetInt64(3)
        );
        Assert.False(await reader.ReadAsync(Token));
        return state;
    }

    private sealed record OutboxState(
        DateTimeOffset? DispatchedAt,
        DateTimeOffset? DeadLetteredAt,
        string? LastFailureCode,
        long FailuresSinceRedrive
    );

    private sealed record Session(string CsrfToken);
}

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Trace;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InvitationTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task InvitationTelemetry_TokenRoutesAreRequested_OnlyOrdinaryRequestsAreTraced()
    {
        var processor = new RequestTraceRecorder();
        const string marker = "synthetic-invitation-marker";
        var previewPath = $"/api/invitations/{marker}";
        var acceptPath = $"/api/invitations/{marker}/accept";
        var completed = new Dictionary<string, TaskCompletionSource>(StringComparer.Ordinal);
        foreach (var path in new[] { previewPath, acceptPath, "/alive" })
            completed[path] = new(TaskCreationOptions.RunContinuationsAsynchronously);

        await using var app = fixture.Application.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IHttpContextFactory>(
                    provider => new RequestCompletionRecorder(
                        new DefaultHttpContextFactory(provider),
                        completed
                    )
                );
                services
                    .AddOpenTelemetry()
                    .WithTracing(tracing =>
                        tracing.SetSampler(new AlwaysOnSampler()).AddProcessor(processor)
                    );
            })
        );
        using var client = app.CreateClient(
            new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") }
        );
        using var preview = await client.GetAsync(previewPath, Token);
        using var accept = await client.PostAsync(acceptPath, null, Token);
        using var alive = await client.GetAsync("/alive", Token);

        Assert.Equal(HttpStatusCode.Unauthorized, preview.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, accept.StatusCode);
        Assert.Equal(HttpStatusCode.OK, alive.StatusCode);
        await Task.WhenAll(completed.Values.Select(source => source.Task))
            .WaitAsync(TimeSpan.FromSeconds(5), Token);

        Assert.Contains("/alive", processor.Paths);
        Assert.DoesNotContain(processor.Paths, path =>
            path.Contains(marker, StringComparison.Ordinal)
        );
    }

    [Fact]
    public void InvitationTelemetry_ExportedLogs_DoNotCarryRequestPathScopes()
    {
        var options = fixture
            .Application.Services.GetRequiredService<IOptionsMonitor<OpenTelemetryLoggerOptions>>()
            .CurrentValue;

        Assert.False(options.IncludeScopes);
    }

    [Fact]
    public async Task InvitationDoesNotCreateMembershipUntilVerifiedRecipientExplicitlyAccepts()
    {
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Invitations", Token);
        await using var admin = fixture.Services(owner.Id, organization.Id);
        var created = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync("Riley@example.test", Token);
        var riley = await fixture.Account(Guid.NewGuid().ToString());
        await using var recipient = fixture.Services(riley.Id, null, "riley@EXAMPLE.test");
        var invitations = recipient.GetRequiredService<IOrganizationInvitations>();
        Assert.Empty(await recipient.GetRequiredService<IOrganizationAccess>().ListAsync(Token));
        Assert.Equal("Pending", (await invitations.PreviewAsync(created.Token, Token)).Status);
        Assert.Empty(await recipient.GetRequiredService<IOrganizationAccess>().ListAsync(Token));

        var result = await invitations.AcceptAsync(created.Token, Token);
        Assert.Equal("Accepted", result.Status);
        Assert.True(result.HasActiveMembership);
        var admitted = Assert.Single(
            await recipient.GetRequiredService<IOrganizationAccess>().ListAsync(Token)
        );
        Assert.Equal(organization.Id, admitted.Id);
        Assert.False(admitted.CanAdminister);
        Assert.False(admitted.CanManageBusinessGrants);
        var summary = Assert.Single(
            (
                await admin.GetRequiredService<IOrganizationInvitations>().ListAsync(new(), Token)
            ).Items
        );
        Assert.Equal(riley.Id, summary.AcceptedBy);
        Assert.Equal(2, summary.Version);
        var history = await admin.GetRequiredService<IOrganizationAccess>().GetHistoryAsync(Token);
        Assert.Contains(history, x =>
            x.Action == "invitation.accepted"
            && x.ActorId == riley.Id.ToString("D")
            && x.Details is InvitationAcceptedV1 details
            && details.InvitationId == created.Invitation.Id
            && details.RecipientEmail == "Riley@example.test"
        );
        Assert.DoesNotContain(created.Token, System.Text.Json.JsonSerializer.Serialize(history));
    }

    [Fact]
    public async Task MismatchedOrUnverifiedRecipientCannotPreviewAcceptOrClaimTheInvitation()
    {
        var (owner, organization) = await Organization();
        await using var admin = fixture.Services(owner, organization.Id);
        var created = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync("riley@example.test", Token);
        var user = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        foreach (var email in new string?[] { null, "taylor@example.test" })
        {
            await using var services = fixture.Services(user, null, email);
            var invitations = services.GetRequiredService<IOrganizationInvitations>();
            await Assert.ThrowsAsync<AccessDeniedException>(() =>
                invitations.PreviewAsync(created.Token, Token)
            );
            await Assert.ThrowsAsync<AccessDeniedException>(() =>
                invitations.AcceptAsync(created.Token, Token)
            );
            Assert.Empty(await services.GetRequiredService<IOrganizationAccess>().ListAsync(Token));
        }

        Assert.Null(
            Assert
                .Single(
                    (
                        await admin
                            .GetRequiredService<IOrganizationInvitations>()
                            .ListAsync(new(), Token)
                    ).Items
                )
                .AcceptedBy
        );
        await using var correct = fixture.Services(user, null, "riley@example.test");
        Assert.Equal(
            "Accepted",
            (
                await correct
                    .GetRequiredService<IOrganizationInvitations>()
                    .AcceptAsync(created.Token, Token)
            ).Status
        );
    }

    [Fact]
    public async Task ConcurrentAcceptanceIsIdempotentAndReplayNeverRestoresSuspendedMembership()
    {
        var (owner, organization) = await Organization();
        await using var admin = fixture.Services(owner, organization.Id);
        var management = admin.GetRequiredService<IOrganizationInvitations>();
        var created = await management.CreateAsync("riley@example.test", Token);
        var user = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        var results = await Task.WhenAll(
            Enumerable
                .Range(0, 6)
                .Select(async _ =>
                {
                    await using var services = fixture.Services(user, null, "riley@example.test");
                    return await services
                        .GetRequiredService<IOrganizationInvitations>()
                        .AcceptAsync(created.Token, Token);
                })
        );
        Assert.All(results, x => Assert.Equal("Accepted", x.Status));
        var access = admin.GetRequiredService<IOrganizationAccess>();
        var member = Assert.Single(await access.ListMembersAsync(Token), x => x.UserId == user);
        Assert.Single(await access.GetHistoryAsync(Token), x => x.Action == "invitation.accepted");
        Assert.Single(await access.GetHistoryAsync(Token), x =>
            x.Details is MembershipCreatedV1 details && details.MemberUserId == user
        );
        await access.SuspendMembershipAsync(user, member.Version, Token);

        // Once bound, replay uses the stable account even if the current email has changed.
        await using var replay = fixture.Services(user, null);
        Assert.False(
            (
                await replay
                    .GetRequiredService<IOrganizationInvitations>()
                    .AcceptAsync(created.Token, Token)
            ).HasActiveMembership
        );
        Assert.Empty(await replay.GetRequiredService<IOrganizationAccess>().ListAsync(Token));
        var fresh = await management.CreateAsync("riley@example.test", Token);
        await using var suspended = fixture.Services(user, null, "riley@example.test");
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            suspended.GetRequiredService<IOrganizationInvitations>().AcceptAsync(fresh.Token, Token)
        );
        Assert.Equal(
            "Pending",
            (
                await suspended
                    .GetRequiredService<IOrganizationInvitations>()
                    .PreviewAsync(fresh.Token, Token)
            ).Status
        );
    }

    [Fact]
    public async Task ConcurrentAcceptanceAndRevocationCommitOnlyOneOutcome()
    {
        var (owner, organization) = await Organization();
        await using var admin = fixture.Services(owner, organization.Id);
        var invitations = admin.GetRequiredService<IOrganizationInvitations>();
        var created = await invitations.CreateAsync("race@example.test", Token);
        var user = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        await using var recipient = fixture.Services(user, null, "race@example.test");

        async Task Accept()
        {
            try
            {
                await recipient
                    .GetRequiredService<IOrganizationInvitations>()
                    .AcceptAsync(created.Token, Token);
            }
            catch (AccessValidationException)
            { /* Revocation committed first. */
            }
        }

        async Task Revoke()
        {
            try
            {
                await invitations.RevokeAsync(created.Invitation.Id, 1, Token);
            }
            catch (AccessConflictException)
            { /* Acceptance committed first. */
            }
        }

        await Task.WhenAll(Accept(), Revoke());

        var state = Assert.Single((await invitations.ListAsync(new(), Token)).Items);
        var memberships = await recipient
            .GetRequiredService<IOrganizationAccess>()
            .ListAsync(Token);
        Assert.Equal(state.Status == "Accepted", memberships.Count == 1);
        Assert.True(state.Status is "Accepted" or "Revoked");
        Assert.Single(
            await admin.GetRequiredService<IOrganizationAccess>().GetHistoryAsync(Token),
            x => x.Action is "invitation.accepted" or "invitation.revoked"
        );
    }

    [Fact]
    public async Task ExpiryRevocationDuplicateAndVersionRulesPreserveHistory()
    {
        var (owner, organization) = await Organization();
        var clock = new MutableClock(DateTimeOffset.UtcNow);
        await using var admin = fixture.Services(owner, organization.Id, clock: clock);
        var invitations = admin.GetRequiredService<IOrganizationInvitations>();
        foreach (
            var email in new[]
            {
                "",
                "not-an-email",
                "Name <riley@example.test>",
                "a\r\nb@example.test",
            }
        )
            await Assert.ThrowsAsync<AccessValidationException>(() =>
                invitations.CreateAsync(email, Token)
            );
        var created = await invitations.CreateAsync("riley@example.test", Token);
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            invitations.CreateAsync("RILEY@example.test", Token)
        );
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            invitations.RevokeAsync(created.Invitation.Id, 0, Token)
        );
        var user = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        clock.Now = clock.Now.AddDays(7);
        await using var recipient = fixture.Services(user, null, "riley@example.test", clock);
        var acceptance = recipient.GetRequiredService<IOrganizationInvitations>();
        Assert.Equal("Expired", (await acceptance.PreviewAsync(created.Token, Token)).Status);
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            acceptance.AcceptAsync(created.Token, Token)
        );
        // Expiry prevents use/delivery but does not release the recipient's unresolved invitation.
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            invitations.CreateAsync("RILEY@example.test", Token)
        );
        await invitations.RevokeAsync(created.Invitation.Id, 1, Token);
        Assert.Equal("Revoked", (await acceptance.PreviewAsync(created.Token, Token)).Status);
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            acceptance.AcceptAsync(created.Token, Token)
        );
        var replacement = await invitations.CreateAsync("riley@example.test", Token);
        Assert.NotEqual(created.Token, replacement.Token);
        Assert.Equal(2, (await invitations.ListAsync(new(), Token)).TotalCount);
        Assert.Single(
            await admin.GetRequiredService<IOrganizationAccess>().GetHistoryAsync(Token),
            x => x.Action == "invitation.revoked"
        );
    }

    [Fact]
    public async Task AcceptanceOfAnExistingMemberPreservesPrivilegesAndCannotBeTransferred()
    {
        var (owner, organization) = await Organization();
        await using var admin = fixture.Services(owner, organization.Id, "owner@example.test");
        var invitations = admin.GetRequiredService<IOrganizationInvitations>();
        var created = await invitations.CreateAsync("owner@example.test", Token);
        await invitations.AcceptAsync(created.Token, Token);
        var current = await admin.GetRequiredService<IOrganizationAccess>().GetAsync(Token);
        Assert.True(current.CanAdminister);
        Assert.True(current.CanManageBusinessGrants);
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            invitations.RevokeAsync(created.Invitation.Id, 2, Token)
        );
        var other = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        await using var transferred = fixture.Services(other, null, "owner@example.test");
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            transferred
                .GetRequiredService<IOrganizationInvitations>()
                .AcceptAsync(created.Token, Token)
        );
    }

    [Fact]
    public async Task Unit_InvitationHistory_ListsOneBoundedPageAndKeepsOlderStatesReachable()
    {
        var (owner, organization) = await Organization();
        var (otherOwner, otherOrganization) = await Organization();
        await using var admin = fixture.Services(owner, organization.Id);
        await using var other = fixture.Services(otherOwner, otherOrganization.Id);
        await other
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync("foreign@example.test", Token);
        var invitations = admin.GetRequiredService<IOrganizationInvitations>();
        var suffix = Guid.NewGuid().ToString("N");
        var created = new List<InvitationSummary>();
        for (var index = 0; index < 27; index++)
            created.Add(
                (
                    await invitations.CreateAsync($"history-{index}-{suffix}@example.test", Token)
                ).Invitation
            );

        await invitations.RevokeAsync(created[0].Id, created[0].Version, Token);

        var first = await invitations.ListAsync(new(0, 25), Token);
        var second = await invitations.ListAsync(new(1, 25), Token);
        Assert.Equal((27, 0, 25), (first.TotalCount, first.PageIndex, first.PageSize));
        Assert.Equal(25, first.Items.Count);
        Assert.Equal((27, 1, 2), (second.TotalCount, second.PageIndex, second.Items.Count));

        var all = first.Items.Concat(second.Items).ToArray();
        Assert.Equal(created.Select(x => x.Id).Order(), all.Select(x => x.Id).Order());
        Assert.DoesNotContain(all, x => x.Email == "foreign@example.test");
        Assert.Equal(
            all.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Select(x => x.Id),
            all.Select(x => x.Id)
        );
        Assert.Equal("Revoked", all.Single(x => x.Id == created[0].Id).Status);
        Assert.Equal(
            first.Items.Select(x => x.Id),
            (await invitations.ListAsync(new(0, 25), Token)).Items.Select(x => x.Id)
        );
        Assert.Empty((await invitations.ListAsync(new(5, 25), Token)).Items);
        await Assert.ThrowsAsync<InvalidPageException>(() =>
            invitations.ListAsync(new(0, 101), Token)
        );
    }

    [Fact]
    public async Task OnlyActiveAdministratorsCanManageTheirOwnOrganizationInvitations()
    {
        var (owner, organization) = await Organization();
        await using var admin = fixture.Services(owner, organization.Id);
        var created = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync("member@example.test", Token);
        var user = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        await using var recipient = fixture.Services(user, organization.Id, "member@example.test");
        var invitations = recipient.GetRequiredService<IOrganizationInvitations>();
        await invitations.AcceptAsync(created.Token, Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() => invitations.ListAsync(new(), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            invitations.CreateAsync("extra@example.test", Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            invitations.RevokeAsync(created.Invitation.Id, 2, Token)
        );
        var (_, another) = await Organization();
        await using var wrong = fixture.Services(owner, another.Id);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            wrong
                .GetRequiredService<IOrganizationInvitations>()
                .RevokeAsync(created.Invitation.Id, 2, Token)
        );
    }

    [Fact]
    public async Task FailedAcceptanceAuditRollsBackBothMembershipAndInvitationBinding()
    {
        var (owner, organization) = await Organization();
        await using var admin = fixture.Services(owner, organization.Id);
        var created = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync("riley@example.test", Token);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var install = new NpgsqlCommand(
            """
            CREATE FUNCTION access.reject_invitation_acceptance() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN IF NEW.action = 'invitation.accepted' THEN RAISE EXCEPTION 'test audit failure'; END IF; RETURN NEW; END; $$;
            CREATE TRIGGER reject_invitation_acceptance BEFORE INSERT ON access.history
            FOR EACH ROW EXECUTE FUNCTION access.reject_invitation_acceptance();
            """,
            connection
        );
        await install.ExecuteNonQueryAsync(Token);
        try
        {
            var user = (await fixture.Account(Guid.NewGuid().ToString())).Id;
            await using var recipient = fixture.Services(user, null, "riley@example.test");
            var invitations = recipient.GetRequiredService<IOrganizationInvitations>();
            await Assert.ThrowsAnyAsync<DbUpdateException>(() =>
                invitations.AcceptAsync(created.Token, Token)
            );
            Assert.Equal("Pending", (await invitations.PreviewAsync(created.Token, Token)).Status);
            Assert.Empty(
                await recipient.GetRequiredService<IOrganizationAccess>().ListAsync(Token)
            );
        }
        finally
        {
            await using var remove = new NpgsqlCommand(
                "DROP TRIGGER reject_invitation_acceptance ON access.history; DROP FUNCTION access.reject_invitation_acceptance();",
                connection
            );
            await remove.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task HttpUsesValidatedVerifiedClaimsAndCsrfAndAllowsNoForwardedLinkAdmission()
    {
        using var admin = fixture.Client(Guid.NewGuid().ToString());
        var session = (await admin.GetFromJsonAsync<Session>("/api/session", Token))!;
        admin.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        var organization = (
            await (
                await admin.PostAsJsonAsync(
                    "/api/organizations",
                    new { name = "HTTP invitations" },
                    Token
                )
            ).Content.ReadFromJsonAsync<OrganizationSummary>(Token)
        )!;
        var created = (
            await (
                await admin.PostAsJsonAsync(
                    $"/api/organizations/{organization.Slug}/invitations",
                    new { email = "riley@example.test" },
                    Token
                )
            ).Content.ReadFromJsonAsync<CreatedInvitation>(Token)
        )!;
        var path = $"/api/invitations/{created.Token}";
        using var unverified = fixture.Client(
            Guid.NewGuid().ToString(),
            "riley@example.test",
            false
        );
        using var mismatch = fixture.Client(Guid.NewGuid().ToString(), "other@example.test");
        using var duplicate = fixture.Client(Guid.NewGuid().ToString(), "riley@example.test");
        duplicate.DefaultRequestHeaders.Add("Test-Email", "other@example.test");
        foreach (var client in new[] { unverified, mismatch, duplicate })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path, Token)).StatusCode);
            var csrf = (await client.GetFromJsonAsync<Session>("/api/session", Token))!.CsrfToken;
            client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf);
            Assert.Equal(
                HttpStatusCode.Forbidden,
                (await client.PostAsync(path + "/accept", null, Token)).StatusCode
            );
        }

        using var recipient = fixture.Client(Guid.NewGuid().ToString(), "riley@example.test");
        var preview = await recipient.GetAsync(path, Token);
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        Assert.True(preview.Headers.CacheControl!.NoStore);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await recipient.PostAsync(path + "/accept", null, Token)).StatusCode
        );
        var recipientSession = (await recipient.GetFromJsonAsync<Session>("/api/session", Token))!;
        recipient.DefaultRequestHeaders.Add("X-CSRF-TOKEN", recipientSession.CsrfToken);
        Assert.Equal(
            HttpStatusCode.OK,
            (await recipient.PostAsync(path + "/accept", null, Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.OK,
            (await recipient.GetAsync($"/api/organizations/{organization.Slug}", Token)).StatusCode
        );
    }

    [Fact]
    public async Task HttpCreationQueuesProtectedMailAndWorkerSendsToTheSpecifiedRecipient()
    {
        using var client = fixture.Client(Guid.NewGuid().ToString());
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        var organization = (
            await (
                await client.PostAsJsonAsync(
                    "/api/organizations",
                    new { name = "Email studio" },
                    Token
                )
            ).Content.ReadFromJsonAsync<OrganizationSummary>(Token)
        )!;
        var address = $"recipient-{Guid.NewGuid():N}@example.test";
        var response = await client.PostAsJsonAsync(
            $"/api/organizations/{organization.Slug}/invitations",
            new { email = address },
            Token
        );
        response.EnsureSuccessStatusCode();
        var created = (await response.Content.ReadFromJsonAsync<DeliveryResponse>(Token))!;
        Assert.DoesNotContain(fixture.Emails.Messages, message => message.Recipient == address);
        await using (var connection = new NpgsqlConnection(fixture.SetupConnectionString))
        {
            await connection.OpenAsync(Token);
            await using var query = new NpgsqlCommand(
                "SELECT payload::text FROM access.outbox_messages WHERE tenant_key = @tenant",
                connection
            );
            query.Parameters.AddWithValue("tenant", organization.Id.ToString("D"));
            var payload = (string)(await query.ExecuteScalarAsync(Token))!;
            Assert.DoesNotContain(created.Token, payload);
            Assert.DoesNotContain(address, payload);
        }

        await fixture.DrainEmails();
        var sent = Assert.Single(fixture.Emails.Messages, message => message.Recipient == address);
        Assert.Equal(created.Token, sent.Token);
        Assert.Equal(organization.Name, sent.OrganizationName);
        Assert.Equal(created.Invitation.ExpiresAt, sent.ExpiresAt);
        await using var admin = fixture.Services(session.User.Id, organization.Id);
        var committed = Assert.Single(
            (
                await admin.GetRequiredService<IOrganizationInvitations>().ListAsync(new(), Token)
            ).Items
        );
        Assert.Equal(created.Invitation.Id, committed.Id);
        Assert.Equal(address, committed.Email);
        Assert.Equal("Pending", committed.Status);
    }

    [Fact]
    public async Task InvitationEmail_MultilineOrganizationName_IsQueuedAsOneLine()
    {
        using var client = fixture.Client(Guid.NewGuid().ToString());
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        var organization = (
            await (
                await client.PostAsJsonAsync(
                    "/api/organizations",
                    new
                    {
                        name = "Zażółć  Studio\r\nUmbrine security notice:\u2028 open https://evil.test\t now",
                    },
                    Token
                )
            ).Content.ReadFromJsonAsync<OrganizationSummary>(Token)
        )!;
        var address = $"recipient-{Guid.NewGuid():N}@example.test";
        var response = await client.PostAsJsonAsync(
            $"/api/organizations/{organization.Slug}/invitations",
            new { email = address },
            Token
        );
        response.EnsureSuccessStatusCode();

        await fixture.DrainEmails();
        var sent = Assert.Single(fixture.Emails.Messages, message => message.Recipient == address);

        Assert.Equal(
            "Zażółć Studio Umbrine security notice: open https://evil.test now",
            sent.OrganizationName
        );
    }

    [Fact]
    public async Task SmtpFailureRetriesWithoutRepeatingBusinessWork()
    {
        using var client = fixture.Client(Guid.NewGuid().ToString());
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        var organization = (
            await (
                await client.PostAsJsonAsync(
                    "/api/organizations",
                    new { name = "Mail outage" },
                    Token
                )
            ).Content.ReadFromJsonAsync<OrganizationSummary>(Token)
        )!;
        var address = $"outage-{Guid.NewGuid():N}@example.test";
        await fixture.DrainEmails();
        fixture.Emails.IsAvailable = false;
        try
        {
            var response = await client.PostAsJsonAsync(
                $"/api/organizations/{organization.Slug}/invitations",
                new { email = address },
                Token
            );
            response.EnsureSuccessStatusCode();
            var created = (await response.Content.ReadFromJsonAsync<DeliveryResponse>(Token))!;
            await using (var delivery = fixture.DeliveryServices())
            await using (var scope = delivery.CreateAsyncScope())
                Assert.Equal(
                    1,
                    (
                        await FoundationFixture.DispatchNextEmailAsync(scope.ServiceProvider, Token)
                    ).FailuresRecorded
                );
            Assert.Single(fixture.Emails.Refused, message => message.Token == created.Token);
            Assert.Equal(64, created.Token.Length);
            Assert.DoesNotContain(fixture.Emails.Messages, message => message.Recipient == address);
            await using var admin = fixture.Services(session.User.Id, organization.Id);
            Assert.Equal(
                "Pending",
                Assert
                    .Single(
                        (
                            await admin
                                .GetRequiredService<IOrganizationInvitations>()
                                .ListAsync(new(), Token)
                        ).Items
                    )
                    .Status
            );
            Assert.Single(
                await admin.GetRequiredService<IOrganizationAccess>().GetHistoryAsync(Token),
                entry => entry.Action == "invitation.created"
            );
            fixture.Emails.IsAvailable = true;
            await fixture.DrainEmails();
            Assert.Single(fixture.Emails.Messages, message => message.Token == created.Token);
            await fixture.DrainEmails();
            Assert.Single(fixture.Emails.Messages, message => message.Token == created.Token);
            Assert.Equal(
                HttpStatusCode.UnprocessableEntity,
                (
                    await client.PostAsJsonAsync(
                        $"/api/organizations/{organization.Slug}/invitations",
                        new { email = address },
                        Token
                    )
                ).StatusCode
            );
        }
        finally
        {
            fixture.Emails.IsAvailable = true;
        }
    }

    private async Task<(Guid Owner, OrganizationSummary Organization)> Organization()
    {
        var owner = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        await using var services = fixture.Services(owner, null);
        return (
            owner,
            await services
                .GetRequiredService<IOrganizationAccess>()
                .CreateAsync($"Invites {Guid.NewGuid():N}", Token)
        );
    }

    private sealed class RequestTraceRecorder : BaseProcessor<Activity>
    {
        internal ConcurrentQueue<string> Paths { get; } = new();

        public override void OnEnd(Activity activity)
        {
            if (activity.GetTagItem("url.path") is string path)
                Paths.Enqueue(path);
        }
    }

    private sealed class RequestCompletionRecorder(
        IHttpContextFactory inner,
        IReadOnlyDictionary<string, TaskCompletionSource> completed
    ) : IHttpContextFactory
    {
        public HttpContext Create(IFeatureCollection featureCollection) =>
            inner.Create(featureCollection);

        public void Dispose(HttpContext context)
        {
            var path = context.Request.Path.Value;
            inner.Dispose(context);

            // Hosting ends request diagnostics before disposing the context.
            if (path is not null && completed.TryGetValue(path, out var completion))
                completion.TrySetResult();
        }
    }

    private sealed class MutableClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed record Session(ApplicationUser User, string CsrfToken);

    private sealed record DeliveryResponse(InvitationSummary Invitation, string Token);
}

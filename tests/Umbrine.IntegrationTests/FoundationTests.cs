using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class FoundationTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AnAccountExistsWithoutOrganizationAndMappingUsesIssuerAndSubject()
    {
        var subject = Guid.NewGuid().ToString();
        var first = await fixture.Account(subject);
        var repeat = await fixture.Account(subject);
        Assert.Equal(first.Id, repeat.Id);
        await using var provider = fixture.Services(first.Id, null);
        var different = await provider
            .GetRequiredService<IAccountDirectory>()
            .FindOrRegisterAsync(
                new ExternalIdentity("https://other-issuer.test", subject),
                first.DisplayName,
                Token
            );
        Assert.NotEqual(first.Id, different.Id);
        Assert.Empty(await provider.GetRequiredService<IOrganizationAccess>().ListAsync(Token));
    }

    [Fact]
    public async Task ConcurrentRegistrationCreatesOneAccountAndOneAuditEntry()
    {
        var subject = Guid.NewGuid().ToString();
        var accounts = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => fixture.Account(subject))
        );
        Assert.Single(accounts.Select(x => x.Id).Distinct());
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(Token);
        await using var count = new NpgsqlCommand(
            "SELECT count(*) FROM access.history WHERE actor_key = @actor",
            connection
        );
        count.Parameters.AddWithValue("actor", accounts[0].Id.ToString("D"));
        Assert.Equal(1L, await count.ExecuteScalarAsync(Token));
    }

    [Fact]
    public async Task CreatorGetsDistinctAuthoritiesAndHistoryAndOtherAccountsCannotEnter()
    {
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        var outsider = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("  Aster Studio  ", Token);
        Assert.Equal("Aster Studio", organization.Name);
        Assert.True(organization.CanAdminister);
        Assert.True(organization.CanManageBusinessGrants);
        await using var selected = fixture.Services(owner.Id, organization.Id);
        var access = selected.GetRequiredService<IOrganizationAccess>();
        Assert.Single(await access.ListMembersAsync(Token));
        var history = await access.GetHistoryAsync(Token);
        Assert.Equal(2, history.Count);
        Assert.All(
            history,
            entry =>
            {
                Assert.Equal(owner.Id.ToString("D"), entry.ActorId);
                Assert.True(entry.OccurredAt > DateTimeOffset.UtcNow.AddMinutes(-5));
            }
        );
        await using var foreign = fixture.Services(outsider.Id, organization.Id);
        var denied = foreign.GetRequiredService<IOrganizationAccess>();
        Assert.Empty(await denied.ListAsync(Token));
        Assert.Null(await denied.ResolveAdmissionAsync(organization.Slug, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => denied.GetAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            denied.RenameAsync("Intruder", 1, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() => denied.ListMembersAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => denied.GetHistoryAsync(Token));
    }

    [Fact]
    public async Task RenameRejectsStaleWritesAndDoesNotAppendRejectedAudit()
    {
        var user = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(user.Id, null);
        var created = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Original", Token);
        await using var selected = fixture.Services(user.Id, created.Id);
        var access = selected.GetRequiredService<IOrganizationAccess>();
        var updated = await access.RenameAsync("Revised", 1, Token);
        Assert.Equal(2, updated.Version);
        Assert.Equal(created.Slug, updated.Slug);
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            access.RenameAsync("Stale", 1, Token)
        );
        Assert.Equal("Revised", (await access.GetAsync(Token)).Name);
        Assert.Single(await access.GetHistoryAsync(Token), x => x.Action == "organization.renamed");
    }

    [Fact]
    public async Task AuditFailureRollsBackTheEntireOrganizationCreation()
    {
        var user = await fixture.Account(Guid.NewGuid().ToString());
        await using var provider = fixture.Services(user.Id, null);
        var access = provider.GetRequiredService<IOrganizationAccess>();
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        // A user-specific fault leaves parallel tests unaffected and proves business + audit atomicity.
        await using var install = new NpgsqlCommand(
            $"ALTER TABLE access.history ADD CONSTRAINT reject_test_{user.Id:N} CHECK (actor_key <> '{user.Id:D}' OR action <> 'organization.created')",
            connection
        );
        await install.ExecuteNonQueryAsync(Token);
        await Assert.ThrowsAnyAsync<Exception>(() => access.CreateAsync("Must roll back", Token));
        Assert.Empty(await access.ListAsync(Token));
        await using var count = new NpgsqlCommand(
            "SELECT count(*) FROM access.history WHERE actor_key = @actor AND tenant_key IS NOT NULL",
            connection
        );
        count.Parameters.AddWithValue("actor", user.Id.ToString("D"));
        Assert.Equal(0L, await count.ExecuteScalarAsync(Token));
    }

    [Fact]
    public async Task HttpRequiresAuthenticationCsrfAndAdmittedMembership()
    {
        using var anonymous = fixture.Client();
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync("/api/session", cancellationToken: Token)).StatusCode
        );
        using var owner = fixture.Client(Guid.NewGuid().ToString());
        var session = await owner.GetFromJsonAsync<TestSession>(
            "/api/session",
            cancellationToken: Token
        );
        Assert.NotNull(session);
        Assert.Empty(
            (
                await owner.GetFromJsonAsync<OrganizationSummary[]>(
                    "/api/organizations",
                    cancellationToken: Token
                )
            )!
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await owner.PostAsJsonAsync(
                    "/api/organizations",
                    new { name = "No token" },
                    cancellationToken: Token
                )
            ).StatusCode
        );
        owner.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        var createdResponse = await owner.PostAsJsonAsync(
            "/api/organizations",
            new { name = "HTTP organization" },
            cancellationToken: Token
        );
        Assert.Equal(HttpStatusCode.OK, createdResponse.StatusCode);
        var organization = (
            await createdResponse.Content.ReadFromJsonAsync<OrganizationSummary>(Token)
        )!;
        using var foreign = fixture.Client(Guid.NewGuid().ToString());
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await foreign.GetAsync(
                    $"/api/organizations/{organization.Slug}",
                    cancellationToken: Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await owner.GetAsync(
                    $"/api/organizations/{Guid.NewGuid()}",
                    cancellationToken: Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await owner.PutAsJsonAsync(
                    $"/api/organizations/{organization.Slug}",
                    new { name = "Stale", expectedVersion = 0 },
                    cancellationToken: Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (
                await owner.PutAsJsonAsync(
                    $"/api/organizations/{organization.Slug}",
                    new { name = " ", expectedVersion = 1 },
                    cancellationToken: Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await owner.GetAsync("/api/unknown", cancellationToken: Token)).StatusCode
        );
    }

    [Fact]
    public async Task SuspensionRevokesNextRequestButPreservesGlobalAccountAndOtherOrganization()
    {
        using var client = fixture.Client(Guid.NewGuid().ToString());
        var session = (
            await client.GetFromJsonAsync<TestSession>("/api/session", cancellationToken: Token)
        )!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        var first = (
            await (
                await client.PostAsJsonAsync(
                    "/api/organizations",
                    new { name = "First" },
                    cancellationToken: Token
                )
            ).Content.ReadFromJsonAsync<OrganizationSummary>(Token)
        )!;
        var second = (
            await (
                await client.PostAsJsonAsync(
                    "/api/organizations",
                    new { name = "Second" },
                    cancellationToken: Token
                )
            ).Content.ReadFromJsonAsync<OrganizationSummary>(Token)
        )!;
        await fixture.AdmitAdministratorSuccessorAsync(session.User.Id, first.Id, Token);
        Assert.Equal(
            HttpStatusCode.NoContent,
            (
                await client.PostAsJsonAsync(
                    $"/api/organizations/{first.Slug}/members/{session.User.Id}/suspend",
                    new { expectedVersion = 1 },
                    cancellationToken: Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await client.GetAsync($"/api/organizations/{first.Slug}", cancellationToken: Token)
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.OK,
            (
                await client.GetAsync($"/api/organizations/{second.Slug}", cancellationToken: Token)
            ).StatusCode
        );
        Assert.Equal(
            session.User.Id,
            (await client.GetFromJsonAsync<TestSession>("/api/session", cancellationToken: Token))!
                .User
                .Id
        );
        Assert.Equal(
            second.Id,
            Assert
                .Single(
                    (
                        await client.GetFromJsonAsync<OrganizationSummary[]>(
                            "/api/organizations",
                            cancellationToken: Token
                        )
                    )!
                )
                .Id
        );
        await using var direct = fixture.Services(session.User.Id, first.Id);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            direct.GetRequiredService<IOrganizationAccess>().GetAsync(Token)
        );
    }

    [Fact]
    public async Task HealthEndpoints_AnonymousWithoutTenant_ReturnHealthy()
    {
        using var client = fixture.Client();
        Assert.Equal(
            HttpStatusCode.OK,
            (await client.GetAsync("/health", cancellationToken: Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.OK,
            (await client.GetAsync("/alive", cancellationToken: Token)).StatusCode
        );
    }

    [Fact]
    public async Task ApiHostDoesNotServeFrontendRoutes()
    {
        using var client = fixture.Client();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/", Token)).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync($"/organizations/{Guid.NewGuid()}", Token)).StatusCode
        );
    }

    [Fact]
    public async Task RuntimeRoleCannotAlterSchemaOrRewriteOrDeleteAudit()
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(Token);
        foreach (
            var statement in new[]
            {
                "CREATE TABLE access.forbidden (id int)",
                "UPDATE access.history SET action = 'forged'",
                "DELETE FROM access.history",
                "UPDATE access.organization_addresses SET \"Slug\" = 'forged'",
                "DELETE FROM access.organization_addresses",
            }
        )
        {
            await using var command = new NpgsqlCommand(statement, connection);
            var error = await Assert.ThrowsAsync<PostgresException>(async () =>
                await command.ExecuteNonQueryAsync(Token)
            );
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
        }

        await using var privileges = new NpgsqlCommand(
            "SELECT rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls FROM pg_roles WHERE rolname = current_user",
            connection
        );
        Assert.Equal(false, await privileges.ExecuteScalarAsync(Token));
    }

    private sealed record TestSession(ApplicationUser User, string CsrfToken);
}

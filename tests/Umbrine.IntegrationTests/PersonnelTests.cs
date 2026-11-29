using System.Net;
using System.Net.Http.Json;
using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Persistence.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Npgsql;
using Umbrine.Access;
using Umbrine.Access.Contracts;
using Umbrine.Personnel;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class PersonnelTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("personnel.people.view")]
    [InlineData("")]
    [InlineData(" ")]
    public async Task InvalidModulePermissionDefinitionsFailAtHostStartup(string key)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddAccessModule(fixture.ConnectionString);
        builder.Services.AddPersonnelModule(fixture.ConnectionString);
        builder.Services.AddSingleton(new BusinessPermissionDefinition(key));
        using var host = builder.Build();
        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(Token));
    }

    [Fact]
    public async Task CreatorHasGrantAuthorityButNeedsExplicitPersonnelAccessAndRevocationAppliesToExistingScope()
    {
        var (owner, organization) = await Organization(false);
        await using var scope = fixture.Services(owner, organization.Id);
        var people = scope.GetRequiredService<IPeople>();
        await Assert.ThrowsAsync<AccessDeniedException>(() => people.ListAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            people.CreateAsync(new PersonProfile("Riley", null), Token)
        );
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        var grant = await permissions.ChangeAsync(
            owner,
            new(PersonnelPermissions.Manage, true, 0),
            Token
        );
        var person = await people.CreateAsync(new PersonProfile("Riley", null), Token);
        Assert.Null(person.Recorded);
        Assert.Single(await people.ListAsync(Token));
        await permissions.ChangeAsync(
            owner,
            new(PersonnelPermissions.Manage, false, grant.Version),
            Token
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() => people.GetAsync(person.Slug, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            people.HistoryAsync(person.Slug, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            people.SaveDraftAsync(person.Slug, new(new("Changed", null), person.Version), Token)
        );
        var audit = await scope.GetRequiredService<IOrganizationAccess>().GetHistoryAsync(Token);
        Assert.Equal(2, audit.Count(x => x.Details is BusinessPermissionChangedV1));
        Assert.DoesNotContain(audit, x => x.Action.StartsWith("person.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ViewPermissionDoesNotPermitEditingOrGrantAdministrationAndSuspensionOverridesGrants()
    {
        var (owner, organization) = await Organization();
        var user = await Member(owner, organization.Id);
        await using var ownerScope = fixture.Services(owner, organization.Id);
        var person = await ownerScope
            .GetRequiredService<IPeople>()
            .CreateAsync(new("Riley", null), Token);
        await ownerScope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(user, new(PersonnelPermissions.View, true, 0), Token);
        await using var viewer = fixture.Services(user, organization.Id);
        Assert.Equal(
            person.Id,
            (await viewer.GetRequiredService<IPeople>().GetAsync(person.Slug, Token)).Id
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            viewer.GetRequiredService<IPeople>().ApplyAsync(person.Slug, person.Version, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            viewer.GetRequiredService<IBusinessPermissions>().GetAdministrationAsync(Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            viewer
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(user, new(PersonnelPermissions.Manage, true, 0), Token)
        );
        var access = ownerScope.GetRequiredService<IOrganizationAccess>();
        var member = Assert.Single(await access.ListMembersAsync(Token), x => x.UserId == user);
        await access.SuspendMembershipAsync(user, member.Version, Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            viewer.GetRequiredService<IPeople>().ListAsync(Token)
        );
    }

    [Fact]
    public async Task DraftsKeepIncompleteInputAndApplyingValidatesWithoutCreatingMembershipOrLinkingAnAccount()
    {
        var (owner, organization) = await Organization();
        await using var scope = fixture.Services(owner, organization.Id);
        var people = scope.GetRequiredService<IPeople>();
        var draft = await people.CreateAsync(new("", "not an email yet"), Token);
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            people.ApplyAsync(draft.Slug, draft.Version, Token)
        );
        draft = await people.SaveDraftAsync(
            draft.Slug,
            new(new("Riley", "invalid"), draft.Version),
            Token
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            people.ApplyAsync(draft.Slug, draft.Version, Token)
        );
        draft = await people.SaveDraftAsync(
            draft.Slug,
            new(new(" Riley ", "riley@example.test"), draft.Version),
            Token
        );
        var recorded = await people.ApplyAsync(draft.Slug, draft.Version, Token);
        Assert.Equal(new PersonProfile("Riley", "riley@example.test"), recorded.Recorded);
        var edited = await people.SaveDraftAsync(
            draft.Slug,
            new(new("", "partial"), recorded.Version),
            Token
        );
        Assert.Equal(recorded.Recorded, edited.Recorded);
        Assert.Equal("", edited.Draft.DisplayName);
        Assert.Single(
            await scope.GetRequiredService<IOrganizationAccess>().ListMembersAsync(Token)
        );
        var history = await people.HistoryAsync(draft.Slug, Token);
        Assert.Single(
            history,
            x => x.Details is PersonProfileAppliedV1 { Profile.DisplayName: "Riley" }
        );
        Assert.Contains(
            history,
            x => x.Details is PersonDraftSavedV1 { Draft.ContactEmail: "partial" }
        );
    }

    [Fact]
    public async Task TenantFilterAndHistoryRemainIsolatedEvenWithEqualPersonIds()
    {
        var (owner, first) = await Organization();
        var (_, second) = await Organization();
        await using var firstScope = fixture.Services(owner, first.Id);
        var person = await firstScope
            .GetRequiredService<IPeople>()
            .CreateAsync(new("First tenant", null), Token);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO personnel.people ("OrganizationId", "Id", "Slug", "DraftName", "Version", "ResponsibleHrUserIds")
            VALUES (@tenant, @id, @slug, 'Other tenant', 1, ARRAY[]::uuid[])
            """,
            connection
        );
        insert.Parameters.AddWithValue("tenant", second.Id);
        insert.Parameters.AddWithValue("id", person.Id);
        insert.Parameters.AddWithValue("slug", person.Slug);
        await insert.ExecuteNonQueryAsync(Token);
        var secondOwner = await OwnerOf(second.Id);
        await using var secondScope = fixture.Services(secondOwner, second.Id);
        Assert.Equal(
            "Other tenant",
            (await secondScope.GetRequiredService<IPeople>().GetAsync(person.Slug, Token))
                .Draft
                .DisplayName
        );
        Assert.Empty(
            await secondScope.GetRequiredService<IPeople>().HistoryAsync(person.Slug, Token)
        );
        Assert.Equal(
            "First tenant",
            Assert
                .Single(await firstScope.GetRequiredService<IPeople>().ListAsync(Token))
                .DisplayName
        );
        await using var foreign = fixture.Services(owner, second.Id);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            foreign.GetRequiredService<IPeople>().ListAsync(Token)
        );
    }

    [Fact]
    public async Task StaleDraftAndGrantWritesCannotOverwriteAcceptedChanges()
    {
        var (owner, organization) = await Organization();
        await using var first = fixture.Services(owner, organization.Id);
        var person = await first
            .GetRequiredService<IPeople>()
            .CreateAsync(new("Original", null), Token);
        await using var second = fixture.Services(owner, organization.Id);
        await second
            .GetRequiredService<IPeople>()
            .SaveDraftAsync(person.Slug, new(new("Accepted", null), person.Version), Token);
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            first
                .GetRequiredService<IPeople>()
                .SaveDraftAsync(person.Slug, new(new("Stale", null), person.Version), Token)
        );
        var permissions = first.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(owner, new(PersonnelPermissions.View, true, 0), Token);
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            permissions.ChangeAsync(owner, new(PersonnelPermissions.View, false, 0), Token)
        );
        await using var fresh = fixture.Services(owner, organization.Id);
        Assert.Equal(
            "Accepted",
            (await fresh.GetRequiredService<IPeople>().GetAsync(person.Slug, Token))
                .Draft
                .DisplayName
        );
        Assert.Equal(
            2,
            (await fresh.GetRequiredService<IPeople>().HistoryAsync(person.Slug, Token)).Count
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BothNativeSavePathsRejectForeignOwnership(bool asynchronous)
    {
        var (owner, organization) = await Organization();
        await using var scope = fixture.Services(owner, organization.Id);
        var db = scope.GetRequiredService<PersonnelDbContext>();
        var type = db.Model.GetEntityTypes().Single(x => x.ClrType.Name == "PersonRow").ClrType;
        var row = Activator.CreateInstance(type, nonPublic: true)!;
        var entry = db.Add(row);
        entry.Property("OrganizationId").CurrentValue = Guid.NewGuid();
        entry.Property("Id").CurrentValue = Guid.NewGuid();
        entry.Property("Slug").CurrentValue = "foreign";
        entry.ComplexProperty("DraftProfile").CurrentValue = new PersonProfile("Foreign", null);
        if (asynchronous)
            await Assert.ThrowsAsync<TenantOwnershipException>(() => db.SaveChangesAsync(Token));
        else
            Assert.Throws<TenantOwnershipException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task PersonnelAuditFailureRollsBackProfileChange()
    {
        var (owner, organization) = await Organization();
        await using var scope = fixture.Services(owner, organization.Id);
        var person = await scope
            .GetRequiredService<IPeople>()
            .CreateAsync(new("Original", null), Token);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var install = new NpgsqlCommand(
            """
            CREATE FUNCTION personnel.reject_history() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN RAISE EXCEPTION 'test history failure'; END; $$;
            CREATE TRIGGER reject_history BEFORE INSERT ON personnel.history FOR EACH ROW EXECUTE FUNCTION personnel.reject_history();
            """,
            connection
        );
        await install.ExecuteNonQueryAsync(Token);
        try
        {
            await Assert.ThrowsAnyAsync<DbUpdateException>(() =>
                scope
                    .GetRequiredService<IPeople>()
                    .SaveDraftAsync(person.Slug, new(new("Rollback", null), person.Version), Token)
            );
            await using var fresh = fixture.Services(owner, organization.Id);
            Assert.Equal(
                "Original",
                (await fresh.GetRequiredService<IPeople>().GetAsync(person.Slug, Token))
                    .Draft
                    .DisplayName
            );
            Assert.Single(
                await fresh.GetRequiredService<IPeople>().HistoryAsync(person.Slug, Token)
            );
        }
        finally
        {
            await using var remove = new NpgsqlCommand(
                "DROP TRIGGER reject_history ON personnel.history; DROP FUNCTION personnel.reject_history();",
                connection
            );
            await remove.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task CustomerCredentialSpansSelectedModulesButCannotRewriteHistoryOrDeletePeople()
    {
        await using var customer = new NpgsqlConnection(fixture.ConnectionString);
        await customer.OpenAsync(Token);
        await using var selectedSchemas = new NpgsqlCommand(
            "SELECT count(*) FROM access.memberships; SELECT count(*) FROM personnel.people;",
            customer
        );
        await selectedSchemas.ExecuteNonQueryAsync(Token);

        foreach (
            var (connectionString, sql) in new[]
            {
                (fixture.WorkerConnectionString, "SELECT * FROM personnel.people"),
                (fixture.ConnectionString, "UPDATE personnel.history SET outcome = outcome"),
                (fixture.ConnectionString, "DELETE FROM personnel.people"),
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
    public async Task HttpEnforcesCsrfPermissionAndCanonicalAddressForPersonnel()
    {
        var subject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(subject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("HTTP Personnel", Token);
        using var client = fixture.Client(subject);
        var path = $"/api/organizations/{organization.Slug}/personnel/people";
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path, Token)).StatusCode);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner.Id, new(PersonnelPermissions.Manage, true, 0), Token);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync(path, new PersonProfile("Riley", null), Token)).StatusCode
        );
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        var response = await client.PostAsJsonAsync(path, new PersonProfile("Riley", null), Token);
        response.EnsureSuccessStatusCode();
        var person = (await response.Content.ReadFromJsonAsync<PersonDetail>(Token))!;
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await client.PostAsJsonAsync(
                    path,
                    new { displayName = (string?)null, contactEmail = (string?)null },
                    Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync($"{path}/{person.Id:D}", Token)).StatusCode
        );
        var draftChange = new SavePersonDraft(
            new PersonProfile("Riley", "incomplete"),
            person.Version
        );
        var draftResponse = await client.PutAsJsonAsync(
            $"{path}/{person.Slug}/draft",
            draftChange,
            Token
        );
        draftResponse.EnsureSuccessStatusCode();
        var draft = (await draftResponse.Content.ReadFromJsonAsync<PersonDetail>(Token))!;
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await client.PutAsJsonAsync($"{path}/{person.Slug}/draft", draftChange, Token)
            ).StatusCode
        );
        var invalidApplication = await client.PostAsJsonAsync(
            $"{path}/{person.Slug}/apply",
            new ApplyPersonProfile(draft.Version),
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalidApplication.StatusCode);
        var problem = (
            await invalidApplication.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>(
                Token
            )
        )!;
        Assert.Equal("urn:umbrine:problem:personnel.profile.email-invalid", problem.Type);
        Assert.Equal("personnel.profile.email-invalid", problem.Title);

        var changed = await scope
            .GetRequiredService<IOrganizationAccess>()
            .ChangeSlugAsync("personnel-" + Guid.NewGuid().ToString("N"), 1, Token);
        var redirect = await client.GetAsync(path, Token);
        Assert.Equal(HttpStatusCode.TemporaryRedirect, redirect.StatusCode);
        Assert.Equal(
            $"/api/organizations/{changed.Slug}/personnel/people",
            redirect.Headers.Location!.OriginalString
        );
        Assert.True(redirect.Headers.CacheControl!.NoStore);
    }

    [Fact]
    public async Task FailedGrantAuditRollsBackThePermissionChange()
    {
        var (owner, organization) = await Organization(false);
        await using var scope = fixture.Services(owner, organization.Id);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var install = new NpgsqlCommand(
            """
            CREATE FUNCTION access.reject_grant_history() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN IF NEW.action = 'business-permission.changed' THEN RAISE EXCEPTION 'test grant audit failure'; END IF; RETURN NEW; END; $$;
            CREATE TRIGGER reject_grant_history BEFORE INSERT ON access.history FOR EACH ROW EXECUTE FUNCTION access.reject_grant_history();
            """,
            connection
        );
        await install.ExecuteNonQueryAsync(Token);
        try
        {
            await Assert.ThrowsAnyAsync<DbUpdateException>(() =>
                scope
                    .GetRequiredService<IBusinessPermissions>()
                    .ChangeAsync(owner, new(PersonnelPermissions.Manage, true, 0), Token)
            );
            Assert.False(
                await scope
                    .GetRequiredService<IBusinessPermissions>()
                    .IsAllowedAsync(PersonnelPermissions.Manage, Token)
            );
            Assert.DoesNotContain(
                await scope.GetRequiredService<IOrganizationAccess>().GetHistoryAsync(Token),
                entry => entry.Action == "business-permission.changed"
            );
        }
        finally
        {
            await using var remove = new NpgsqlCommand(
                "DROP TRIGGER reject_grant_history ON access.history; DROP FUNCTION access.reject_grant_history();",
                connection
            );
            await remove.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    private async Task<(Guid Owner, OrganizationSummary Organization)> Organization(
        bool grant = true
    )
    {
        var owner = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Personnel scope", Token);
        if (grant)
        {
            await using var selected = fixture.Services(owner, organization.Id);
            await selected
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(owner, new(PersonnelPermissions.Manage, true, 0), Token);
        }

        return (owner, organization);
    }

    private async Task<Guid> Member(Guid owner, Guid organization)
    {
        var user = await fixture.Account(Guid.NewGuid().ToString());
        var email = $"{Guid.NewGuid():N}@example.test";
        await using var admin = fixture.Services(owner, organization);
        var invite = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using var recipient = fixture.Services(user.Id, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invite.Token, Token);
        return user.Id;
    }

    private async Task<Guid> OwnerOf(Guid organization)
    {
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(
            "SELECT \"UserId\" FROM access.memberships WHERE \"OrganizationId\" = @id AND \"CanManageBusinessGrants\"",
            connection
        );
        command.Parameters.AddWithValue("id", organization);
        return (Guid)(await command.ExecuteScalarAsync(Token))!;
    }

    private sealed record Session(string CsrfToken);
}

using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class RolesAndResponsibleHrTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RolesCombineWithOtherRolesAndDirectGrantsAndChangesApplyWithoutNewSession()
    {
        var (owner, org) = await Organization();
        var user = await Member(owner, org.Id);
        await using var admin = fixture.Services(owner, org.Id);
        var roles = admin.GetRequiredService<IBusinessRoles>();
        var first = await roles.CreateAsync(
            new("HR Coordinator", [PersonnelPermissions.View]),
            Token
        );
        var second = await roles.CreateAsync(
            new("Recruiter", [PersonnelPermissions.View, PersonnelPermissions.LinkAccounts]),
            Token
        );
        await roles.ChangeMemberAsync(first.Slug, user, new(true, 0), Token);
        await roles.ChangeMemberAsync(second.Slug, user, new(true, 0), Token);
        await using var recipient = fixture.Services(user, org.Id);
        var permissions = recipient.GetRequiredService<IBusinessPermissions>();
        Assert.Equal(
            new[] { PersonnelPermissions.LinkAccounts, PersonnelPermissions.View },
            await permissions.ListMineAsync(Token)
        );
        Assert.Empty(await recipient.GetRequiredService<IPeople>().ListAsync(Token));
        await roles.ChangeMemberAsync(first.Slug, user, new(false, 1), Token);
        Assert.True(await permissions.IsAllowedAsync(PersonnelPermissions.View, Token));
        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(user, new(PersonnelPermissions.View, true, 0), Token);
        second = await roles.UpdateAsync(
            second.Slug,
            new(second.Name, [PersonnelPermissions.Manage], true, second.Version),
            Token
        );
        Assert.False(await permissions.IsAllowedAsync(PersonnelPermissions.LinkAccounts, Token));
        Assert.True(await permissions.IsAllowedAsync(PersonnelPermissions.Manage, Token));
        await grants.ChangeAsync(user, new(PersonnelPermissions.View, false, 1), Token);
        Assert.False(await permissions.IsAllowedAsync(PersonnelPermissions.View, Token));
        // Manage includes view in Personnel, rather than manufacturing a second grant.
        Assert.Empty(await recipient.GetRequiredService<IPeople>().ListAsync(Token));
        await roles.UpdateAsync(
            second.Slug,
            new(second.Name, second.Permissions.ToArray(), false, second.Version),
            Token
        );
        Assert.Empty(await permissions.ListMineAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            recipient.GetRequiredService<IPeople>().ListAsync(Token)
        );
    }

    [Fact]
    public async Task OnlyGrantAuthorityCanAdministerRolesAndRoleNamesDoNotConferAuthority()
    {
        var (owner, org) = await Organization();
        var member = await Member(owner, org.Id);
        await using var admin = fixture.Services(owner, org.Id);
        var roles = admin.GetRequiredService<IBusinessRoles>();
        var role = await roles.CreateAsync(
            new("Administrator", [PersonnelPermissions.Manage, PersonnelPermissions.AssignHr]),
            Token
        );
        await roles.ChangeMemberAsync(role.Slug, member, new(true, 0), Token);
        await using var target = fixture.Services(member, org.Id);
        Assert.True(
            await target
                .GetRequiredService<IBusinessPermissions>()
                .IsAllowedAsync(PersonnelPermissions.AssignHr, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            target.GetRequiredService<IBusinessPermissions>().GetAdministrationAsync(Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            target.GetRequiredService<IBusinessRoles>().CreateAsync(new("Escalation", []), Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            target
                .GetRequiredService<IBusinessRoles>()
                .UpdateAsync(role.Slug, new("Escalation", [], true, role.Version), Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            target
                .GetRequiredService<IBusinessRoles>()
                .ChangeMemberAsync(role.Slug, owner, new(true, 0), Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            target.GetRequiredService<IOrganizationAccess>().ListMembersAsync(Token)
        );
        // Creator's separate grant authority does not itself allow reading Personnel.
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            admin.GetRequiredService<IPeople>().ListAsync(Token)
        );
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            roles.CreateAsync(new("Technical admin", ["access.administer"]), Token)
        );
    }

    [Fact]
    public async Task RolesAreScopedVersionedValidatedAndAudited()
    {
        var (owner, org) = await Organization();
        var (foreignOwner, other) = await Organization();
        var user = await Member(owner, org.Id);
        await using var admin = fixture.Services(owner, org.Id);
        var roles = admin.GetRequiredService<IBusinessRoles>();
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            roles.CreateAsync(new(" ", []), Token)
        );
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            roles.CreateAsync(new("Unknown", ["unknown.permission"]), Token)
        );
        var role = await roles.CreateAsync(
            new(" HR Coordinator ", [PersonnelPermissions.View, PersonnelPermissions.View]),
            Token
        );
        Assert.Equal("HR Coordinator", role.Name);
        Assert.Single(role.Permissions);
        await using (var duplicate = fixture.Services(owner, org.Id))
            await Assert.ThrowsAsync<AccessConflictException>(() =>
                duplicate
                    .GetRequiredService<IBusinessRoles>()
                    .CreateAsync(new("hr coordinator", []), Token)
            );
        var renamed = await roles.UpdateAsync(
            role.Slug,
            new("People coordinator", [PersonnelPermissions.Manage], true, role.Version),
            Token
        );
        Assert.Equal(role.Slug, renamed.Slug);
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            roles.UpdateAsync(role.Slug, new("Stale", [], true, role.Version), Token)
        );
        await roles.ChangeMemberAsync(role.Slug, user, new(true, 0), Token);
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            roles.ChangeMemberAsync(role.Slug, user, new(false, 0), Token)
        );
        await roles.ChangeMemberAsync(role.Slug, user, new(true, 1), Token); // No-op.
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            roles.ChangeMemberAsync(role.Slug, foreignOwner, new(true, 0), Token)
        );
        await using var foreign = fixture.Services(foreignOwner, other.Id);
        Assert.Empty(
            (
                await foreign
                    .GetRequiredService<IBusinessPermissions>()
                    .GetAdministrationAsync(Token)
            ).Roles
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            foreign
                .GetRequiredService<IBusinessRoles>()
                .UpdateAsync(role.Slug, new("Foreign", [], true, renamed.Version), Token)
        );
        var history = await admin.GetRequiredService<IOrganizationAccess>().GetHistoryAsync(Token);
        Assert.Single(history, x => x.Details is BusinessRoleCreatedV1);
        Assert.Single(history, x => x.Details is BusinessRoleChangedV1);
        Assert.Single(history, x => x.Details is BusinessRoleMemberChangedV1);
    }

    [Fact]
    public async Task SuspensionAndInactiveRolesBlockNewAssignmentsAndKeepHistoricalMemberships()
    {
        var (owner, org) = await Organization();
        var user = await Member(owner, org.Id);
        await using var admin = fixture.Services(owner, org.Id);
        var roles = admin.GetRequiredService<IBusinessRoles>();
        var role = await roles.CreateAsync(new("Reader", [PersonnelPermissions.View]), Token);
        await roles.ChangeMemberAsync(role.Slug, user, new(true, 0), Token);
        var access = admin.GetRequiredService<IOrganizationAccess>();
        var member = Assert.Single(await access.ListMembersAsync(Token), x => x.UserId == user);
        await access.SuspendMembershipAsync(user, member.Version, Token);
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            roles.ChangeMemberAsync(role.Slug, user, new(true, 1), Token)
        );
        await using var suspended = fixture.Services(user, org.Id);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            suspended.GetRequiredService<IBusinessPermissions>().ListMineAsync(Token)
        );
        var state = await admin
            .GetRequiredService<IBusinessPermissions>()
            .GetAdministrationAsync(Token);
        Assert.True(Assert.Single(state.RoleMemberships).IsAssigned);
        await roles.ChangeMemberAsync(role.Slug, user, new(false, 1), Token);
        await roles.UpdateAsync(
            role.Slug,
            new(role.Name, role.Permissions.ToArray(), false, role.Version),
            Token
        );
        await Assert.ThrowsAsync<AccessValidationException>(() =>
            roles.ChangeMemberAsync(role.Slug, owner, new(true, 0), Token)
        );
    }

    [Fact]
    public async Task ConcurrentRoleAndMembershipUpdatesHaveOneWinner()
    {
        var (owner, org) = await Organization();
        await using var setup = fixture.Services(owner, org.Id);
        var role = await setup
            .GetRequiredService<IBusinessRoles>()
            .CreateAsync(new("Concurrent", []), Token);
        async Task<bool> Edit(string name)
        {
            await using var scope = fixture.Services(owner, org.Id);
            try
            {
                await scope
                    .GetRequiredService<IBusinessRoles>()
                    .UpdateAsync(
                        role.Slug,
                        new(name, [PersonnelPermissions.View], true, role.Version),
                        Token
                    );
                return true;
            }
            catch (AccessConflictException)
            {
                return false;
            }
        }

        Assert.Single(await Task.WhenAll(Edit("First"), Edit("Second")), x => x);
        async Task<bool> Assign()
        {
            await using var scope = fixture.Services(owner, org.Id);
            try
            {
                await scope
                    .GetRequiredService<IBusinessRoles>()
                    .ChangeMemberAsync(role.Slug, owner, new(true, 0), Token);
                return true;
            }
            catch (AccessConflictException)
            {
                return false;
            }
        }

        Assert.Single(await Task.WhenAll(Assign(), Assign()), x => x);
        var history = await setup.GetRequiredService<IOrganizationAccess>().GetHistoryAsync(Token);
        Assert.Single(history, x => x.Details is BusinessRoleChangedV1);
        Assert.Single(history, x => x.Details is BusinessRoleMemberChangedV1);
    }

    [Fact]
    public async Task HrResponsibilitySupportsSeveralMembersWithoutAccountsOnPersonnelOrAutomaticGrants()
    {
        var (owner, org) = await Organization(true);
        var first = await Member(owner, org.Id);
        var second = await Member(owner, org.Id);
        await using var admin = fixture.Services(owner, org.Id);
        var people = admin.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Pre-account draft", null), Token);
        person = await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(first, true, person.Version),
            Token
        );
        person = await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(second, true, person.Version),
            Token
        );
        Assert.Equal(2, person.ResponsibleHr.Count);
        Assert.All(person.ResponsibleHr, x => Assert.True(x.IsActive));
        Assert.Null(person.LinkedAccount);
        Assert.Null(person.Recorded);
        var noOp = await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(first, true, person.Version),
            Token
        );
        Assert.Equal(person.Version, noOp.Version);
        Assert.Equal(
            2,
            (await people.HistoryAsync(person.Slug, Token)).Count(x =>
                x.Details is PersonResponsibleHrChangedV1
            )
        );
        await using var assigned = fixture.Services(first, org.Id);
        Assert.Empty(
            await assigned.GetRequiredService<IBusinessPermissions>().ListMineAsync(Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            assigned.GetRequiredService<IPeople>().GetAsync(person.Slug, Token)
        );
        var removed = await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(first, false, person.Version),
            Token
        );
        Assert.Equal(second, Assert.Single(removed.ResponsibleHr).UserId);
        Assert.Contains(
            await people.HistoryAsync(person.Slug, Token),
            x =>
                x.Details is PersonResponsibleHrChangedV1 { IsAssigned: false } change
                && change.UserId == first
        );
    }

    [Fact]
    public async Task HrAssignmentRequiresItsOwnPermissionPlusReadAndCanBeSuppliedByAnArbitrarilyNamedRole()
    {
        var (owner, org) = await Organization(true);
        var user = await Member(owner, org.Id);
        await using var admin = fixture.Services(owner, org.Id);
        var person = await admin
            .GetRequiredService<IPeople>()
            .CreateAsync(new("Riley", null), Token);
        var roles = admin.GetRequiredService<IBusinessRoles>();
        var role = await roles.CreateAsync(
            new("Operations coordinator", [PersonnelPermissions.AssignHr]),
            Token
        );
        await roles.ChangeMemberAsync(role.Slug, user, new(true, 0), Token);
        await using var target = fixture.Services(user, org.Id);
        var people = target.GetRequiredService<IPeople>();
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            people.ResponsibleHrCandidatesAsync(Token)
        );
        role = await roles.UpdateAsync(
            role.Slug,
            new(
                role.Name,
                [PersonnelPermissions.View, PersonnelPermissions.AssignHr],
                true,
                role.Version
            ),
            Token
        );
        Assert.Contains(await people.ResponsibleHrCandidatesAsync(Token), x => x.UserId == user);
        var changed = await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(user, true, person.Version),
            Token
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            people.SaveDraftAsync(person.Slug, new(new("No edit", null), changed.Version), Token)
        );
        await roles.ChangeMemberAsync(role.Slug, user, new(false, 1), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            people.ChangeResponsibleHrAsync(person.Slug, new(user, false, changed.Version), Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            people.ResponsibleHrCandidatesAsync(Token)
        );
    }

    [Fact]
    public async Task HrAssignmentsRetainSuspendedMembersAndRejectForeignTargetsAndStaleProfileChanges()
    {
        var (owner, org) = await Organization(true);
        var (foreignOwner, other) = await Organization(true);
        var user = await Member(owner, org.Id);
        await using var admin = fixture.Services(owner, org.Id);
        var people = admin.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Original", null), Token);
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            people.ChangeResponsibleHrAsync(
                person.Slug,
                new(foreignOwner, true, person.Version),
                Token
            )
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            people.ChangeResponsibleHrAsync(
                person.Slug,
                new(Guid.NewGuid(), true, person.Version),
                Token
            )
        );
        await using var otherTab = fixture.Services(owner, org.Id);
        await otherTab.GetRequiredService<IPeople>().GetAsync(person.Slug, Token);
        person = await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(user, true, person.Version),
            Token
        );
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            otherTab
                .GetRequiredService<IPeople>()
                .SaveDraftAsync(person.Slug, new(new("Stale", null), person.Version - 1), Token)
        );
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            people.ChangeResponsibleHrAsync(
                person.Slug,
                new(user, false, person.Version - 1),
                Token
            )
        );
        var access = admin.GetRequiredService<IOrganizationAccess>();
        var member = Assert.Single(await access.ListMembersAsync(Token), x => x.UserId == user);
        await access.SuspendMembershipAsync(user, member.Version, Token);
        Assert.False(
            Assert.Single((await people.GetAsync(person.Slug, Token)).ResponsibleHr).IsActive
        );
        Assert.DoesNotContain(
            await people.ResponsibleHrCandidatesAsync(Token),
            x => x.UserId == user
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            people.ChangeResponsibleHrAsync(person.Slug, new(user, true, person.Version), Token)
        );
        Assert.Empty(
            (
                await people.ChangeResponsibleHrAsync(
                    person.Slug,
                    new(user, false, person.Version),
                    Token
                )
            ).ResponsibleHr
        );
        await using var foreign = fixture.Services(foreignOwner, other.Id);
        await Assert.ThrowsAsync<PersonNotFoundException>(() =>
            foreign
                .GetRequiredService<IPeople>()
                .ChangeResponsibleHrAsync(
                    person.Slug,
                    new(foreignOwner, true, person.Version),
                    Token
                )
        );
    }

    [Fact]
    public async Task RoleAndHrChangesRollBackWhenAuditFails()
    {
        var (owner, org) = await Organization(true);
        await using var admin = fixture.Services(owner, org.Id);
        var people = admin.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Audit", null), Token);
        var role = await admin
            .GetRequiredService<IBusinessRoles>()
            .CreateAsync(new("Before", []), Token);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var install = new NpgsqlCommand(
            """
            CREATE FUNCTION access.reject_role_history() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN IF NEW.action LIKE 'business-role.%' THEN RAISE EXCEPTION 'test audit failure'; END IF; RETURN NEW; END; $$;
            CREATE TRIGGER reject_role_history BEFORE INSERT ON access.history FOR EACH ROW EXECUTE FUNCTION access.reject_role_history();
            CREATE FUNCTION personnel.reject_hr_history() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN IF NEW.action = 'person.responsible-hr-changed' THEN RAISE EXCEPTION 'test audit failure'; END IF; RETURN NEW; END; $$;
            CREATE TRIGGER reject_hr_history BEFORE INSERT ON personnel.history FOR EACH ROW EXECUTE FUNCTION personnel.reject_hr_history();
            """,
            connection
        );
        await install.ExecuteNonQueryAsync(Token);
        try
        {
            await Assert.ThrowsAnyAsync<DbUpdateException>(() =>
                admin.GetRequiredService<IBusinessRoles>().CreateAsync(new("Rejected", []), Token)
            );
            await Assert.ThrowsAnyAsync<DbUpdateException>(() =>
                admin
                    .GetRequiredService<IBusinessRoles>()
                    .UpdateAsync(
                        role.Slug,
                        new("Rejected edit", [PersonnelPermissions.View], true, role.Version),
                        Token
                    )
            );
            await Assert.ThrowsAnyAsync<DbUpdateException>(() =>
                admin
                    .GetRequiredService<IBusinessRoles>()
                    .ChangeMemberAsync(role.Slug, owner, new(true, 0), Token)
            );
            await Assert.ThrowsAnyAsync<DbUpdateException>(() =>
                people.ChangeResponsibleHrAsync(
                    person.Slug,
                    new(owner, true, person.Version),
                    Token
                )
            );
            await using var fresh = fixture.Services(owner, org.Id);
            var state = await fresh
                .GetRequiredService<IBusinessPermissions>()
                .GetAdministrationAsync(Token);
            Assert.Equal("Before", Assert.Single(state.Roles).Name);
            Assert.Empty(state.RoleMemberships);
            var unchanged = await fresh.GetRequiredService<IPeople>().GetAsync(person.Slug, Token);
            Assert.Empty(unchanged.ResponsibleHr);
            Assert.Equal(person.Version, unchanged.Version);
        }
        finally
        {
            await using var remove = new NpgsqlCommand(
                """
                DROP TRIGGER reject_role_history ON access.history; DROP FUNCTION access.reject_role_history();
                DROP TRIGGER reject_hr_history ON personnel.history; DROP FUNCTION personnel.reject_hr_history();
                """,
                connection
            );
            await remove.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task HttpRolesAndHrRequireCsrfAndVersionsAndAcceptOnlyOrganizationScopedActors()
    {
        var subject = Guid.NewGuid().ToString();
        var account = await fixture.Account(subject);
        await using var global = fixture.Services(account.Id, null);
        var org = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("HTTP roles", Token);
        using var client = fixture.Client(subject);
        var root = $"/api/organizations/{org.Slug}";
        var create = new CreateBusinessRole(
            "Coordinator",
            [PersonnelPermissions.Manage, PersonnelPermissions.AssignHr]
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync($"{root}/business-roles", create, Token)).StatusCode
        );
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        var response = await client.PostAsJsonAsync($"{root}/business-roles", create, Token);
        response.EnsureSuccessStatusCode();
        var role = (await response.Content.ReadFromJsonAsync<BusinessRole>(Token))!;
        var memberPath = $"{root}/business-roles/{role.Slug}/members/{account.Id}";
        (
            await client.PutAsJsonAsync(
                memberPath,
                new ChangeBusinessRoleMembership(true, 0),
                Token
            )
        ).EnsureSuccessStatusCode();
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await client.PutAsJsonAsync(
                    memberPath,
                    new ChangeBusinessRoleMembership(false, 0),
                    Token
                )
            ).StatusCode
        );
        var personResponse = await client.PostAsJsonAsync(
            $"{root}/personnel/people",
            new PersonProfile("HTTP person", null),
            Token
        );
        personResponse.EnsureSuccessStatusCode();
        var person = (await personResponse.Content.ReadFromJsonAsync<PersonDetail>(Token))!;
        var hrPath = $"{root}/personnel/people/{person.Slug}/responsible-hr";
        using var withoutCsrf = fixture.Client(subject);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await withoutCsrf.PutAsJsonAsync(
                    hrPath,
                    new ChangeResponsibleHr(account.Id, true, person.Version),
                    Token
                )
            ).StatusCode
        );
        var changed = await client.PutAsJsonAsync(
            hrPath,
            new ChangeResponsibleHr(account.Id, true, person.Version),
            Token
        );
        changed.EnsureSuccessStatusCode();
        Assert.Single(
            (await changed.Content.ReadFromJsonAsync<PersonDetail>(Token))!.ResponsibleHr
        );
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await client.PutAsJsonAsync(
                    hrPath,
                    new ChangeResponsibleHr(account.Id, false, person.Version),
                    Token
                )
            ).StatusCode
        );
    }

    [Fact]
    public async Task RetiredPermissionKeysInRetainedRolesConferNoAuthority()
    {
        var (owner, org) = await Organization();
        await using var admin = fixture.Services(owner, org.Id);
        var roles = admin.GetRequiredService<IBusinessRoles>();
        var role = await roles.CreateAsync(
            new("Retained role", [PersonnelPermissions.View]),
            Token
        );
        await roles.ChangeMemberAsync(role.Slug, owner, new(true, 0), Token);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var retire = new NpgsqlCommand(
            "UPDATE access.business_roles SET \"Permissions\" = ARRAY['retired.permission'] WHERE \"OrganizationId\" = @org AND \"Id\" = @role",
            connection
        );
        retire.Parameters.AddWithValue("org", org.Id);
        retire.Parameters.AddWithValue("role", role.Id);
        await retire.ExecuteNonQueryAsync(Token);
        var permissions = admin.GetRequiredService<IBusinessPermissions>();
        Assert.Empty(await permissions.ListMineAsync(Token));
        Assert.False(await permissions.IsAllowedAsync("retired.permission", Token));
        Assert.False(await permissions.IsAllowedAsync(PersonnelPermissions.View, Token));
    }

    [Fact]
    public async Task TechnicalAdministrationCannotReplaceRemovedBusinessGrantAuthority()
    {
        var (owner, org) = await Organization();
        await using var admin = fixture.Services(owner, org.Id);
        var roles = admin.GetRequiredService<IBusinessRoles>();
        var role = await roles.CreateAsync(new("Existing", []), Token);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var remove = new NpgsqlCommand(
            "UPDATE access.memberships SET \"CanManageBusinessGrants\" = false WHERE \"OrganizationId\" = @org AND \"UserId\" = @user",
            connection
        );
        remove.Parameters.AddWithValue("org", org.Id);
        remove.Parameters.AddWithValue("user", owner);
        await remove.ExecuteNonQueryAsync(Token);
        Assert.NotEmpty(
            await admin.GetRequiredService<IOrganizationAccess>().ListMembersAsync(Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            roles.CreateAsync(new("Denied", []), Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            roles.UpdateAsync(role.Slug, new("Denied", [], true, role.Version), Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            roles.ChangeMemberAsync(role.Slug, owner, new(true, 0), Token)
        );
    }

    [Fact]
    public async Task CandidatesDescribeRealRelationshipsAndRolesWithoutInferringAuthorityOrIdentity()
    {
        var (owner, org) = await Organization(true);
        var hr = await Member(owner, org.Id);
        var employee = await Member(owner, org.Id);
        await using var admin = fixture.Services(owner, org.Id);
        await admin
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(PersonnelPermissions.LinkAccounts, true, 0), Token);
        var roles = admin.GetRequiredService<IBusinessRoles>();
        var role = await roles.CreateAsync(new("People support", []), Token);
        await roles.ChangeMemberAsync(role.Slug, hr, new(true, 0), Token);
        var people = admin.GetRequiredService<IPeople>();
        var own = await people.CreateAsync(new("Coordinator's own record", null), Token);
        own = await people.LinkAccountAsync(own.Slug, new(owner, own.Version), Token);
        await people.ChangeResponsibleHrAsync(own.Slug, new(hr, true, own.Version), Token);
        var supported = await people.CreateAsync(new("Supported colleague", null), Token);
        supported = await people.LinkAccountAsync(
            supported.Slug,
            new(employee, supported.Version),
            Token
        );
        supported = await people.ChangeResponsibleHrAsync(
            supported.Slug,
            new(owner, true, supported.Version),
            Token
        );
        await people.ChangeResponsibleHrAsync(
            supported.Slug,
            new(hr, true, supported.Version),
            Token
        );

        var candidates = await people.ResponsibleHrCandidatesAsync(Token);
        var contact = Assert.Single(candidates, x => x.UserId == hr);
        Assert.Equal(
            new[]
            {
                PersonCandidateRelationship.YourResponsibleHr,
                PersonCandidateRelationship.SharedHrResponsibility,
            },
            contact.Relationships
        );
        Assert.True(contact.IsSuggested);
        Assert.Equal("People support", Assert.Single(contact.Roles).Name);
        Assert.Equal(hr, candidates[0].UserId);
        var colleague = Assert.Single(candidates, x => x.UserId == employee);
        Assert.Equal(
            PersonCandidateRelationship.YouSupportAsHr,
            Assert.Single(colleague.Relationships)
        );
        Assert.False(colleague.IsSuggested);
        Assert.Empty(Assert.Single(candidates, x => x.UserId == owner).Relationships);
        var unlinked = await people.AccountCandidatesAsync(Token);
        var association = Assert.Single(unlinked, x => x.UserId == hr);
        Assert.False(association.IsSuggested);
        Assert.Equal(contact.Relationships, association.Relationships);
        Assert.DoesNotContain(unlinked, x => x.UserId == employee || x.UserId == owner);
        await using var recipient = fixture.Services(hr, org.Id);
        Assert.Empty(
            await recipient.GetRequiredService<IBusinessPermissions>().ListMineAsync(Token)
        );
    }

    [Fact]
    public async Task CandidateRoleLabelsAreLiveScopedAndExcludeInactiveContributions()
    {
        var (owner, org) = await Organization(true);
        var (foreignOwner, other) = await Organization(true);
        var user = await Member(owner, org.Id);
        await using var admin = fixture.Services(owner, org.Id);
        var people = admin.GetRequiredService<IPeople>();
        var roles = admin.GetRequiredService<IBusinessRoles>();
        var role = await roles.CreateAsync(new("Local role", []), Token);
        await roles.ChangeMemberAsync(role.Slug, user, new(true, 0), Token);
        await using var foreign = fixture.Services(foreignOwner, other.Id);
        var foreignRole = await foreign
            .GetRequiredService<IBusinessRoles>()
            .CreateAsync(new("Foreign role", []), Token);
        await foreign
            .GetRequiredService<IBusinessRoles>()
            .ChangeMemberAsync(foreignRole.Slug, foreignOwner, new(true, 0), Token);
        var candidates = await people.ResponsibleHrCandidatesAsync(Token);
        Assert.DoesNotContain(candidates, x => x.UserId == foreignOwner);
        Assert.DoesNotContain(candidates.SelectMany(x => x.Roles), x => x.Name == "Foreign role");
        role = await roles.UpdateAsync(
            role.Slug,
            new("Renamed role", [], true, role.Version),
            Token
        );
        Assert.Equal(
            "Renamed role",
            Assert
                .Single(
                    Assert
                        .Single(
                            await people.ResponsibleHrCandidatesAsync(Token),
                            x => x.UserId == user
                        )
                        .Roles
                )
                .Name
        );
        role = await roles.UpdateAsync(role.Slug, new(role.Name, [], false, role.Version), Token);
        Assert.Empty(
            Assert
                .Single(await people.ResponsibleHrCandidatesAsync(Token), x => x.UserId == user)
                .Roles
        );
        await roles.UpdateAsync(role.Slug, new(role.Name, [], true, role.Version), Token);
        await roles.ChangeMemberAsync(role.Slug, user, new(false, 1), Token);
        Assert.Empty(
            Assert
                .Single(await people.ResponsibleHrCandidatesAsync(Token), x => x.UserId == user)
                .Roles
        );
        var access = admin.GetRequiredService<IOrganizationAccess>();
        var member = Assert.Single(await access.ListMembersAsync(Token), x => x.UserId == user);
        await access.SuspendMembershipAsync(user, member.Version, Token);
        Assert.DoesNotContain(
            await people.ResponsibleHrCandidatesAsync(Token),
            x => x.UserId == user
        );
        await using var suspended = fixture.Services(user, org.Id);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            suspended
                .GetRequiredService<IOrganizationMemberDirectory>()
                .ListActiveWithRolesAsync(Token)
        );
    }

    [Fact]
    public async Task RelationshipsDisappearAfterExplicitRemovalAndRemainWithinTheirOrganization()
    {
        var (owner, org) = await Organization(true);
        var hr = await Member(owner, org.Id);
        await using var admin = fixture.Services(owner, org.Id);
        var people = admin.GetRequiredService<IPeople>();
        await admin
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(PersonnelPermissions.LinkAccounts, true, 0), Token);
        var own = await people.CreateAsync(new("Own", null), Token);
        own = await people.LinkAccountAsync(own.Slug, new(owner, own.Version), Token);
        own = await people.ChangeResponsibleHrAsync(own.Slug, new(hr, true, own.Version), Token);
        Assert.True(
            Assert
                .Single(await people.ResponsibleHrCandidatesAsync(Token), x => x.UserId == hr)
                .IsSuggested
        );
        own = await people.ChangeResponsibleHrAsync(own.Slug, new(hr, false, own.Version), Token);
        var removed = Assert.Single(
            await people.ResponsibleHrCandidatesAsync(Token),
            x => x.UserId == hr
        );
        Assert.Empty(removed.Relationships);
        Assert.False(removed.IsSuggested);
        await people.ChangeResponsibleHrAsync(own.Slug, new(hr, true, own.Version), Token);
        await using var global = fixture.Services(owner, null);
        var other = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Other scope", Token);
        await using var otherAdmin = fixture.Services(owner, other.Id);
        var grant = otherAdmin.GetRequiredService<IBusinessPermissions>();
        await grant.ChangeAsync(owner, new(PersonnelPermissions.View, true, 0), Token);
        await grant.ChangeAsync(owner, new(PersonnelPermissions.AssignHr, true, 0), Token);
        var scoped = await otherAdmin
            .GetRequiredService<IPeople>()
            .ResponsibleHrCandidatesAsync(Token);
        Assert.Empty(Assert.Single(scoped).Relationships);
        Assert.False(Assert.Single(scoped).IsSuggested);
    }

    private async Task<(Guid Owner, OrganizationSummary Organization)> Organization(
        bool personnel = false
    )
    {
        var user = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        await using var global = fixture.Services(user, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Roles and responsibility", Token);
        if (personnel)
        {
            await using var selected = fixture.Services(user, organization.Id);
            var grants = selected.GetRequiredService<IBusinessPermissions>();
            await grants.ChangeAsync(user, new(PersonnelPermissions.Manage, true, 0), Token);
            await grants.ChangeAsync(user, new(PersonnelPermissions.AssignHr, true, 0), Token);
        }

        return (user, organization);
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

    private sealed record Session(string CsrfToken);
}

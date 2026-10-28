using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class PersonAccountTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LinkingRequiresSeparatePermissionAndReadAccessButNotTechnicalAdministration()
    {
        var (owner, organization) = await Organization();
        var coordinator = await Member(owner, organization.Id);
        await using var admin = fixture.Services(owner, organization.Id);
        var people = admin.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Riley", null), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() => people.AccountCandidatesAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            people.LinkAccountAsync(person.Slug, new(coordinator, person.Version), Token)
        );

        var grants = admin.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            coordinator,
            new(PersonnelPermissions.LinkAccounts, true, 0),
            Token
        );
        await using var business = fixture.Services(coordinator, organization.Id);
        var permitted = business.GetRequiredService<IPeople>();
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            permitted.AccountCandidatesAsync(Token)
        );
        await grants.ChangeAsync(coordinator, new(PersonnelPermissions.View, true, 0), Token);
        Assert.Contains(
            await permitted.AccountCandidatesAsync(Token),
            x => x.UserId == coordinator
        );
        var result = await permitted.LinkAccountAsync(
            person.Slug,
            new(coordinator, person.Version),
            Token
        );
        Assert.Equal(coordinator, result.LinkedAccount!.UserId);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            permitted.SaveDraftAsync(
                person.Slug,
                new(new("No profile edit", null), result.Version),
                Token
            )
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            business.GetRequiredService<IOrganizationAccess>().ListMembersAsync(Token)
        );
        await grants.ChangeAsync(
            coordinator,
            new(PersonnelPermissions.LinkAccounts, false, 1),
            Token
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            permitted.UnlinkAccountAsync(person.Slug, new("Correction", result.Version), Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            permitted.AccountCandidatesAsync(Token)
        );
    }

    [Fact]
    public async Task ExplicitLinkingDoesNotUseEmailOrChangeMembershipAndUnlinkRetainsHistory()
    {
        var (owner, organization) = await Organization(true);
        var user = await Member(owner, organization.Id);
        await using var scope = fixture.Services(owner, organization.Id);
        var people = scope.GetRequiredService<IPeople>();
        var draft = await people.CreateAsync(new("Same name", "matching@example.test"), Token);
        Assert.Null(draft.LinkedAccount);
        var before = await scope.GetRequiredService<IOrganizationAccess>().ListMembersAsync(Token);
        var linked = await people.LinkAccountAsync(draft.Slug, new(user, draft.Version), Token);
        Assert.Equal(user, linked.LinkedAccount!.UserId);
        Assert.True(linked.LinkedAccount.IsActive);
        Assert.Null(linked.Recorded);
        Assert.Equal(draft.Draft, linked.Draft);
        Assert.DoesNotContain(await people.AccountCandidatesAsync(Token), x => x.UserId == user);
        var noOp = await people.LinkAccountAsync(draft.Slug, new(user, linked.Version), Token);
        Assert.Equal(linked.Version, noOp.Version);
        Assert.Single(
            await people.HistoryAsync(draft.Slug, Token),
            x => x.Details is PersonAccountLinkedV1
        );
        await Assert.ThrowsAsync<PersonAccountConflictException>(() =>
            people.LinkAccountAsync(draft.Slug, new(owner, linked.Version), Token)
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            people.UnlinkAccountAsync(draft.Slug, new(" ", linked.Version), Token)
        );
        var unlinked = await people.UnlinkAccountAsync(
            draft.Slug,
            new(" Wrong member selected ", linked.Version),
            Token
        );
        Assert.Null(unlinked.LinkedAccount);
        Assert.Contains(await people.AccountCandidatesAsync(Token), x => x.UserId == user);
        var history = await people.HistoryAsync(draft.Slug, Token);
        Assert.Contains(
            history,
            x => x.Details is PersonAccountLinkedV1 link && link.UserId == user
        );
        Assert.Contains(
            history,
            x =>
                x.Details is PersonAccountUnlinkedV1 { Reason: "Wrong member selected" } unlink
                && unlink.UserId == user
        );
        Assert.Equal(
            before,
            await scope.GetRequiredService<IOrganizationAccess>().ListMembersAsync(Token)
        );
        var relinked = await people.LinkAccountAsync(
            draft.Slug,
            new(owner, unlinked.Version),
            Token
        );
        Assert.Equal(owner, relinked.LinkedAccount!.UserId);
        Assert.Equal(
            2,
            (await people.HistoryAsync(draft.Slug, Token)).Count(x =>
                x.Details is PersonAccountLinkedV1
            )
        );
        await using var recipient = fixture.Services(user, organization.Id);
        Assert.Empty(
            await recipient.GetRequiredService<IBusinessPermissions>().ListMineAsync(Token)
        );
    }

    [Fact]
    public async Task StaleLinkAndProfileWritesDoNotOverwriteEachOther()
    {
        var (owner, organization) = await Organization(true);
        await using var first = fixture.Services(owner, organization.Id);
        var person = await first
            .GetRequiredService<IPeople>()
            .CreateAsync(new("Original", null), Token);
        await using var second = fixture.Services(owner, organization.Id);
        await second
            .GetRequiredService<IPeople>()
            .LinkAccountAsync(person.Slug, new(owner, person.Version), Token);
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            first
                .GetRequiredService<IPeople>()
                .SaveDraftAsync(person.Slug, new(new("Stale draft", null), person.Version), Token)
        );
        await using var third = fixture.Services(owner, organization.Id);
        var current = await third.GetRequiredService<IPeople>().GetAsync(person.Slug, Token);
        Assert.Equal("Original", current.Draft.DisplayName);
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            third
                .GetRequiredService<IPeople>()
                .UnlinkAccountAsync(person.Slug, new("Old version", person.Version), Token)
        );
        Assert.Equal(
            owner,
            (await third.GetRequiredService<IPeople>().GetAsync(person.Slug, Token))
                .LinkedAccount!
                .UserId
        );
    }

    [Fact]
    public async Task ConcurrentClaimsAllowOnlyOnePersonnelRecordPerAccountWithinAnOrganization()
    {
        var (owner, organization) = await Organization(true);
        await using var setup = fixture.Services(owner, organization.Id);
        var people = setup.GetRequiredService<IPeople>();
        var first = await people.CreateAsync(new("First", null), Token);
        var second = await people.CreateAsync(new("Second", null), Token);
        async Task<bool> Claim(PersonDetail person)
        {
            await using var scope = fixture.Services(owner, organization.Id);
            try
            {
                await scope
                    .GetRequiredService<IPeople>()
                    .LinkAccountAsync(person.Slug, new(owner, person.Version), Token);
                return true;
            }
            catch (PersonAccountConflictException conflict)
            {
                Assert.Equal("personnel.account.already-linked", conflict.Code);
                return false;
            }
        }

        var results = await Task.WhenAll(Claim(first), Claim(second));
        Assert.Single(results, x => x);
        await using var read = fixture.Services(owner, organization.Id);
        var service = read.GetRequiredService<IPeople>();
        var all = await service.ListAsync(Token);
        var details = await Task.WhenAll(
            all.Select(async person =>
            {
                await using var scope = fixture.Services(owner, organization.Id);
                return await scope.GetRequiredService<IPeople>().GetAsync(person.Slug, Token);
            })
        );
        Assert.Single(details, x => x.LinkedAccount is not null);
        Assert.Equal(
            1,
            (await service.HistoryAsync(first.Slug, Token))
                .Concat(await service.HistoryAsync(second.Slug, Token))
                .Count(x => x.Details is PersonAccountLinkedV1)
        );
    }

    [Fact]
    public async Task ForeignOrSuspendedAccountsCannotBeLinkedAndExistingLinksSurviveSuspension()
    {
        var (owner, organization) = await Organization(true);
        var (otherOwner, other) = await Organization(true);
        var target = await Member(owner, organization.Id);
        await using var scope = fixture.Services(owner, organization.Id);
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Riley", null), Token);
        Assert.DoesNotContain(
            await people.AccountCandidatesAsync(Token),
            x => x.UserId == otherOwner
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            people.LinkAccountAsync(person.Slug, new(otherOwner, person.Version), Token)
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            people.LinkAccountAsync(person.Slug, new(Guid.NewGuid(), person.Version), Token)
        );
        var linked = await people.LinkAccountAsync(person.Slug, new(target, person.Version), Token);
        var access = scope.GetRequiredService<IOrganizationAccess>();
        var member = Assert.Single(await access.ListMembersAsync(Token), x => x.UserId == target);
        await access.SuspendMembershipAsync(target, member.Version, Token);
        var retained = await people.GetAsync(person.Slug, Token);
        Assert.Equal(target, retained.LinkedAccount!.UserId);
        Assert.False(retained.LinkedAccount.IsActive);
        Assert.Equal(linked.Version, retained.Version);
        await people.UnlinkAccountAsync(
            person.Slug,
            new("Correct association", retained.Version),
            Token
        );
        await using var fresh = fixture.Services(owner, organization.Id);
        var current = await fresh.GetRequiredService<IPeople>().GetAsync(person.Slug, Token);
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            fresh
                .GetRequiredService<IPeople>()
                .LinkAccountAsync(person.Slug, new(target, current.Version), Token)
        );
        await using var foreign = fixture.Services(otherOwner, other.Id);
        await Assert.ThrowsAsync<PersonNotFoundException>(() =>
            foreign.GetRequiredService<IPeople>().GetAsync(person.Slug, Token)
        );
        await using var suspended = fixture.Services(target, organization.Id);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            suspended.GetRequiredService<IOrganizationMemberDirectory>().ListActiveAsync(Token)
        );
    }

    [Fact]
    public async Task TheSameGlobalAccountCanHaveDifferentPersonnelRecordsInDifferentOrganizations()
    {
        var (owner, first) = await Organization(true);
        await using var global = fixture.Services(owner, null);
        var second = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Second organization", Token);
        foreach (var organization in new[] { first, second })
        {
            await using var scope = fixture.Services(owner, organization.Id);
            var grants = scope.GetRequiredService<IBusinessPermissions>();
            if (organization.Id == second.Id)
            {
                await grants.ChangeAsync(owner, new(PersonnelPermissions.Manage, true, 0), Token);
                await grants.ChangeAsync(
                    owner,
                    new(PersonnelPermissions.LinkAccounts, true, 0),
                    Token
                );
            }

            var people = scope.GetRequiredService<IPeople>();
            var person = await people.CreateAsync(new(organization.Name, null), Token);
            Assert.Equal(
                owner,
                (await people.LinkAccountAsync(person.Slug, new(owner, person.Version), Token))
                    .LinkedAccount!
                    .UserId
            );
        }
    }

    [Fact]
    public async Task LinkAndUnlinkRollBackIfTheirAuditCannotBeRecorded()
    {
        var (owner, organization) = await Organization(true);
        await using var scope = fixture.Services(owner, organization.Id);
        var person = await scope
            .GetRequiredService<IPeople>()
            .CreateAsync(new("Riley", null), Token);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var install = new NpgsqlCommand(
            """
            CREATE FUNCTION personnel.reject_account_history() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN IF NEW.action IN ('person.account-linked', 'person.account-unlinked') THEN RAISE EXCEPTION 'test account audit failure'; END IF; RETURN NEW; END; $$;
            CREATE TRIGGER reject_account_history BEFORE INSERT ON personnel.history FOR EACH ROW EXECUTE FUNCTION personnel.reject_account_history();
            """,
            connection
        );
        await install.ExecuteNonQueryAsync(Token);
        try
        {
            await Assert.ThrowsAnyAsync<DbUpdateException>(() =>
                scope
                    .GetRequiredService<IPeople>()
                    .LinkAccountAsync(person.Slug, new(owner, person.Version), Token)
            );
            await using var fresh = fixture.Services(owner, organization.Id);
            var unchanged = await fresh.GetRequiredService<IPeople>().GetAsync(person.Slug, Token);
            Assert.Null(unchanged.LinkedAccount);
            Assert.Equal(person.Version, unchanged.Version);
            Assert.DoesNotContain(
                await fresh.GetRequiredService<IPeople>().HistoryAsync(person.Slug, Token),
                x => x.Details is PersonAccountLinkedV1
            );
        }
        finally
        {
            await Remove();
        }

        await using var linkScope = fixture.Services(owner, organization.Id);
        var linked = await linkScope
            .GetRequiredService<IPeople>()
            .LinkAccountAsync(person.Slug, new(owner, person.Version), Token);
        await install.ExecuteNonQueryAsync(Token);
        try
        {
            await Assert.ThrowsAnyAsync<DbUpdateException>(() =>
                linkScope
                    .GetRequiredService<IPeople>()
                    .UnlinkAccountAsync(person.Slug, new("Correction", linked.Version), Token)
            );
            await using var fresh = fixture.Services(owner, organization.Id);
            Assert.Equal(
                owner,
                (await fresh.GetRequiredService<IPeople>().GetAsync(person.Slug, Token))
                    .LinkedAccount!
                    .UserId
            );
            Assert.DoesNotContain(
                await fresh.GetRequiredService<IPeople>().HistoryAsync(person.Slug, Token),
                x => x.Details is PersonAccountUnlinkedV1
            );
        }
        finally
        {
            await Remove();
        }

        async Task Remove()
        {
            await using var command = new NpgsqlCommand(
                "DROP TRIGGER reject_account_history ON personnel.history; DROP FUNCTION personnel.reject_account_history();",
                connection
            );
            await command.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task HttpLinkWritesRequireCsrfVersionAndBusinessPermission()
    {
        var subject = Guid.NewGuid().ToString();
        var account = await fixture.Account(subject);
        await using var global = fixture.Services(account.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("HTTP linking", Token);
        await using var scope = fixture.Services(account.Id, organization.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(account.Id, new(PersonnelPermissions.Manage, true, 0), Token);
        var person = await scope
            .GetRequiredService<IPeople>()
            .CreateAsync(new("HTTP Riley", null), Token);
        using var client = fixture.Client(subject);
        var root = $"/api/organizations/{organization.Slug}/personnel/people";
        var path = $"{root}/{person.Slug}/account";
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.GetAsync($"{root}/account-link-candidates", Token)).StatusCode
        );
        await grants.ChangeAsync(
            account.Id,
            new(PersonnelPermissions.LinkAccounts, true, 0),
            Token
        );
        var request = new LinkPersonAccount(account.Id, person.Version);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PutAsJsonAsync(path, request, Token)).StatusCode
        );
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        Assert.Equal(
            HttpStatusCode.OK,
            (await client.GetAsync($"{root}/account-link-candidates", Token)).StatusCode
        );
        var linked = await client.PutAsJsonAsync(path, request, Token);
        linked.EnsureSuccessStatusCode();
        var detail = (await linked.Content.ReadFromJsonAsync<PersonDetail>(Token))!;
        Assert.Equal(account.Id, detail.LinkedAccount!.UserId);
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PutAsJsonAsync(path, request, Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await client.PostAsync(
                    $"{path}/unlink",
                    JsonContent.Create(
                        new { expectedVersion = detail.Version, reason = (string?)null }
                    ),
                    Token
                )
            ).StatusCode
        );
        var unlinked = await client.PostAsJsonAsync(
            $"{path}/unlink",
            new UnlinkPersonAccount("Correct member", detail.Version),
            Token
        );
        unlinked.EnsureSuccessStatusCode();
        Assert.Null((await unlinked.Content.ReadFromJsonAsync<PersonDetail>(Token))!.LinkedAccount);
        await grants.ChangeAsync(
            account.Id,
            new(PersonnelPermissions.LinkAccounts, false, 1),
            Token
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.PutAsJsonAsync(path, request, Token)).StatusCode
        );
    }

    private async Task<(Guid Owner, OrganizationSummary Organization)> Organization(
        bool link = false
    )
    {
        var owner = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Account link scope", Token);
        await using var selected = fixture.Services(owner, organization.Id);
        var grants = selected.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner, new(PersonnelPermissions.Manage, true, 0), Token);
        if (link)
            await grants.ChangeAsync(owner, new(PersonnelPermissions.LinkAccounts, true, 0), Token);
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

    private sealed record Session(string CsrfToken);
}

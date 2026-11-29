using System.Text.Json;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class TechnologyExperienceHistoryTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Unit_TechnologyExperienceChanges_RetainAttributableSnapshotsAfterRemoval()
    {
        var (owner, organization, person) = await CreateProfileAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var service = scope.GetRequiredService<IMyTechnologyExperience>();
        var original = await service.CreateAsync(
            new(
                ["Kubernetes"],
                "Production",
                "Azure",
                "Operate the cluster",
                new(2026, 1, 1),
                null
            ),
            Token
        );
        var updated = await service.UpdateAsync(
            original.Id,
            new(
                ["PostgreSQL"],
                "Staging",
                null,
                "Maintain the database",
                new(2026, 2, 1),
                original.Version
            ),
            Token
        );

        await using (var stale = fixture.Services(owner, organization.Id))
            await Assert.ThrowsAsync<PersonnelConflictException>(() =>
                stale
                    .GetRequiredService<IMyTechnologyExperience>()
                    .UpdateAsync(
                        original.Id,
                        new(
                            ["Redis"],
                            null,
                            null,
                            "Stale claim",
                            new(2026, 1, 1),
                            original.Version
                        ),
                        Token
                    )
            );

        await service.RemoveAsync(updated.Id, updated.Version, Token);

        await using var fresh = fixture.Services(owner, organization.Id);
        Assert.Empty(await fresh.GetRequiredService<IMyTechnologyExperience>().ListAsync(Token));
        var rows = await HistoryAsync(fresh.GetRequiredService<PersonnelDbContext>(), original.Id);
        Assert.Equal(3, rows.Length);
        Assert.All(
            rows,
            row =>
            {
                Assert.Equal(owner.ToString("D"), row.ActorKey);
                Assert.Equal(organization.Id.ToString("D"), row.TenantKey);
                Assert.Equal(2, row.SchemaVersion);
                Assert.NotEqual(default, row.OccurredAt);
                Assert.Equal(person.Id, row.Details.GetProperty("PersonId").GetGuid());
            }
        );
        Assert.Equal("technology-experience.recorded", rows[0].Action);
        Assert.Equal("technology-experience.updated", rows[1].Action);
        Assert.Equal("technology-experience.removed", rows[2].Action);
        AssertSnapshot(original, rows[0]);
        AssertSnapshot(updated, rows[1]);
        AssertSnapshot(updated with { Version = updated.Version + 1 }, rows[2]);
        Assert.False(rows[0].Details.GetProperty("IsRemoved").GetBoolean());
        Assert.False(rows[1].Details.GetProperty("IsRemoved").GetBoolean());
        Assert.True(rows[2].Details.GetProperty("IsRemoved").GetBoolean());
        Assert.DoesNotContain(
            await fresh.GetRequiredService<IPeople>().HistoryAsync(person.Slug, Token),
            row => row.Action.StartsWith("technology-experience.", StringComparison.Ordinal)
        );

        var (otherOwner, otherOrganization, _) = await CreateProfileAsync();
        await using var foreign = fixture.Services(otherOwner, otherOrganization.Id);
        Assert.Empty(
            await HistoryAsync(foreign.GetRequiredService<PersonnelDbContext>(), original.Id)
        );
        await Assert.ThrowsAsync<PersonNotFoundException>(() =>
            foreign
                .GetRequiredService<IMyTechnologyExperience>()
                .RemoveAsync(original.Id, updated.Version + 1, Token)
        );
    }

    [Fact]
    public async Task Unit_TechnologyExperienceAuditFailure_RollsBackTheBusinessChange()
    {
        var (owner, organization, _) = await CreateProfileAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var service = scope.GetRequiredService<IMyTechnologyExperience>();
        var original = await service.CreateAsync(
            new(["Kubernetes"], null, null, "Original evidence", new(2026, 1, 1), null),
            Token
        );
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var install = new NpgsqlCommand(
            """
            CREATE FUNCTION personnel.reject_technology_history() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN IF NEW.action = 'technology-experience.updated' THEN RAISE EXCEPTION 'test technology audit failure'; END IF; RETURN NEW; END; $$;
            CREATE TRIGGER reject_technology_history BEFORE INSERT ON personnel.history FOR EACH ROW EXECUTE FUNCTION personnel.reject_technology_history();
            """,
            connection
        );
        await install.ExecuteNonQueryAsync(Token);
        try
        {
            await Assert.ThrowsAnyAsync<DbUpdateException>(() =>
                service.UpdateAsync(
                    original.Id,
                    new(
                        ["Redis"],
                        null,
                        null,
                        "Uncommitted evidence",
                        new(2026, 2, 1),
                        original.Version
                    ),
                    Token
                )
            );
            await using var fresh = fixture.Services(owner, organization.Id);
            AssertSnapshot(
                Assert.Single(
                    await fresh.GetRequiredService<IMyTechnologyExperience>().ListAsync(Token)
                ),
                Assert.Single(
                    await HistoryAsync(fresh.GetRequiredService<PersonnelDbContext>(), original.Id)
                )
            );
            Assert.Equal(
                "Original evidence",
                Assert
                    .Single(
                        await fresh.GetRequiredService<IMyTechnologyExperience>().ListAsync(Token)
                    )
                    .Activity
            );
        }
        finally
        {
            await using var remove = new NpgsqlCommand(
                "DROP TRIGGER reject_technology_history ON personnel.history; DROP FUNCTION personnel.reject_technology_history();",
                connection
            );
            await remove.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    private static Task<AuditRecord[]> HistoryAsync(PersonnelDbContext db, Guid id) =>
        db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(row =>
                row.SubjectType == "technology-experience" && row.SubjectKey == id.ToString("D")
            )
            .OrderBy(row => row.OccurredAt)
            .ThenBy(row => row.Id)
            .ToArrayAsync(Token);

    private static void AssertSnapshot(TechnologyExperience expected, AuditRecord row)
    {
        var actual = row.Details.GetProperty("Experience").Deserialize<TechnologyExperience>()!;
        Assert.Equal(expected.Technologies, actual.Technologies);
        Assert.Equal(expected with { Technologies = actual.Technologies }, actual);
        Assert.Equal(expected.Version, row.Details.GetProperty("Version").GetInt64());
    }

    private async Task<(
        Guid Owner,
        OrganizationSummary Organization,
        PersonDetail Person
    )> CreateProfileAsync()
    {
        var owner = (await fixture.Account(Guid.NewGuid().ToString())).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Technology history", Token);
        await using var selected = fixture.Services(owner, organization.Id);
        var permissions = selected.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(owner, new(PersonnelPermissions.Manage, true, 0), Token);
        await permissions.ChangeAsync(
            owner,
            new(PersonnelPermissions.LinkAccounts, true, 0),
            Token
        );
        var people = selected.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Riley", null), Token);
        person = await people.ApplyAsync(person.Slug, person.Version, Token);
        person = await people.LinkAccountAsync(person.Slug, new(owner, person.Version), Token);
        return (owner, organization, person);
    }
}

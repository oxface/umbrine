using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class AccessHistoryTests(FoundationFixture fixture)
{
    [Fact]
    public async Task HistoryReadsLegacyPayloadsAndSafelyRepresentsUnknownVersionsWithoutRewritingThem()
    {
        var token = TestContext.Current.CancellationToken;
        var subject = Guid.NewGuid().ToString();
        var user = await fixture.Account(subject);
        await using var global = fixture.Services(user.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("History", token);
        await using var services = fixture.Services(user.Id, organization.Id);
        await using var db = await services
            .GetRequiredService<IDbContextFactory<AccessDbContext>>()
            .CreateDbContextAsync(token);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var audit = new EfAudit<AccessDbContext>(db);
        var actor = new ActorContext(Actor.Human(new ActorId(user.Id.ToString("D"))));
        var legacyId = Guid.CreateVersion7();
        var unknownId = Guid.CreateVersion7();
        audit.Stage(
            new AuditEntry(
                legacyId,
                DateTimeOffset.UtcNow,
                actor,
                "access",
                "organization.created",
                "organization",
                organization.Id.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(
                    new
                    {
                        Version = 1,
                        Name = "Before slugs",
                        MemberUserId = (Guid?)null,
                        IsActive = (bool?)null,
                    }
                ),
                tenantKey: organization.Id.ToString("D")
            )
        );
        audit.Stage(
            new AuditEntry(
                unknownId,
                DateTimeOffset.UtcNow,
                actor,
                "access",
                "organization.created",
                "organization",
                organization.Id.ToString("D"),
                "accepted",
                99,
                JsonSerializer.SerializeToElement(
                    new { UnrecognizedPrivateField = "Do not render arbitrary JSON" }
                ),
                tenantKey: organization.Id.ToString("D")
            )
        );
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);

        var history = await services
            .GetRequiredService<IOrganizationAccess>()
            .GetHistoryAsync(token);
        var legacy = Assert.IsType<OrganizationCreatedV1>(
            Assert.Single(history, x => x.Id == legacyId).Details
        );
        Assert.Equal("Before slugs", legacy.Name);
        Assert.Null(legacy.Slug);
        var unknown = Assert.Single(history, x => x.Id == unknownId);
        Assert.Equal(99, unknown.SchemaVersion);
        Assert.IsType<UnknownHistoryDetails>(unknown.Details);
        Assert.Contains(
            "UnrecognizedPrivateField",
            (
                await db.Set<AuditRecord>()
                    .AsNoTracking()
                    .SingleAsync(x => x.Id == unknownId, token)
            ).Details.GetRawText(),
            StringComparison.Ordinal
        );

        using var client = fixture.Client(subject);
        var wire = await client.GetStringAsync(
            $"/api/organizations/{organization.Slug}/history",
            token
        );
        Assert.Contains("organization.created.v1", wire, StringComparison.Ordinal);
        Assert.Contains("unknown", wire, StringComparison.Ordinal);
        Assert.DoesNotContain("UnrecognizedPrivateField", wire, StringComparison.Ordinal);
        var roundTrip = JsonSerializer.Deserialize<OrganizationHistoryEntry[]>(
            wire,
            JsonSerializerOptions.Web
        )!;
        Assert.IsType<OrganizationCreatedV1>(
            Assert.Single(roundTrip, x => x.Id == legacyId).Details
        );
    }
}

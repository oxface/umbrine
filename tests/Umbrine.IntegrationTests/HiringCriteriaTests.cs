using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class HiringCriteriaTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static CriterionDraft Complete(string name = "HTTP APIs") =>
        new(
            name,
            "Design HTTP APIs.",
            CriterionRatingScales
                .Proficiency.Select(x => new RubricLevelDraft(
                    x.Key,
                    x.Label,
                    "Observable " + x.Label + " behavior."
                ))
                .ToArray()
        );

    [Fact]
    public async Task CriteriaService_DraftPublicationAndRevision_PreservesImmutablePublishedContent()
    {
        var (owner, organization) = await Organization();
        await using var scope = fixture.Services(owner, organization);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var created = await criteria.CreateAsync(Token);
        Assert.NotNull(created.Draft);
        Assert.Null(created.Published);
        Assert.Equal(
            Assert
                .Single((await criteria.GetHistoryAsync(created.Slug, new(), Token)).Items)
                .OccurredAt,
            created.DraftUpdatedAt
        );
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            criteria.PublishAsync(created.Slug, created.Version, Token)
        );
        var saved = await criteria.SaveDraftAsync(
            created.Slug,
            new(Complete(), "Original notes", created.Version),
            Token
        );
        Assert.Equal(
            (await criteria.GetHistoryAsync(saved.Slug, new(), Token)).Items[0].OccurredAt,
            saved.DraftUpdatedAt
        );
        var published = await criteria.PublishAsync(saved.Slug, saved.Version, Token);
        Assert.Null(published.Draft);
        Assert.Null(published.DraftUpdatedAt);
        Assert.Equal(1, published.Published!.Number);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            criteria.SaveDraftAsync(
                published.Slug,
                new(Complete("Changed"), "Other notes", published.Version),
                Token
            )
        );
        var draft = await criteria.ReviseAsync(published.Slug, published.Version, Token);
        Assert.Equal(2, draft.Draft!.Number);
        Assert.Equal(
            (await criteria.GetHistoryAsync(draft.Slug, new(), Token)).Items[0].OccurredAt,
            draft.DraftUpdatedAt
        );
        var revised = await criteria.SaveDraftAsync(
            draft.Slug,
            new(Complete("Revised APIs"), "Revised context", draft.Version),
            Token
        );
        var second = await criteria.PublishAsync(revised.Slug, revised.Version, Token);
        Assert.Collection(
            second.PublishedRevisions,
            revision => Assert.Equal(2, revision.Number),
            revision => Assert.Equal(1, revision.Number)
        );
        var first = await criteria.GetRevisionAsync(created.Slug, 1, Token);
        Assert.Equal("HTTP APIs", first.Content.Name);
        Assert.Equal("Original notes", first.Context);
        var history = await criteria.GetHistoryAsync(created.Slug, new(0, 100), Token);
        Assert.Equal(6, history.TotalCount);
        Assert.Equal(2, history.Items.Count(x => x.Action == "criterion.published"));
        Assert.Equal("Revised APIs", second.PublishedRevisions[0].Name);
        Assert.Equal("HTTP APIs", second.PublishedRevisions[1].Name);
        foreach (var revision in second.PublishedRevisions)
        {
            var publication = Assert.Single(history.Items, item =>
                item.Action == "criterion.published"
                && item.Details.GetProperty("Revision").GetProperty("Number").GetInt32()
                    == revision.Number
            );
            Assert.Equal(publication.OccurredAt, revision.PublishedAt);
        }
    }

    [Fact]
    public async Task CriteriaService_ServerFilteringSortingAndPaging_CountsOnlyAuthorizedMatches()
    {
        var (owner, organization) = await Organization();
        await using var scope = fixture.Services(owner, organization);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        for (var i = 0; i < 27; i++)
        {
            var created = await criteria.CreateAsync(Token);
            await criteria.SaveDraftAsync(
                created.Slug,
                new(Complete($"API {i:D2}"), "", created.Version),
                Token
            );
        }

        var first = await criteria.ListAsync(new(0, 10), "API", "draft", "name", false, Token);
        var second = await criteria.ListAsync(new(1, 10), "API", "draft", "name", false, Token);
        Assert.Equal(27, first.TotalCount);
        Assert.Equal("API 00", first.Items[0].Name);
        Assert.Equal("API 10", second.Items[0].Name);
        Assert.Empty(first.Items.Select(x => x.Slug).Intersect(second.Items.Select(x => x.Slug)));
        Assert.Equal(
            "API 26",
            (await criteria.ListAsync(new(0, 10), "API", null, "name", true, Token)).Items[0].Name
        );
        Assert.Empty((await criteria.ListAsync(new(0, 10), "%", null, "name", false, Token)).Items);
        Assert.Empty(
            (await criteria.ListAsync(new(0, 10), null, "published", null, false, Token)).Items
        );
        await Assert.ThrowsAsync<InvalidPageException>(() =>
            criteria.ListAsync(new(-1, 10), null, null, null, false, Token)
        );
        await Assert.ThrowsAsync<InvalidPageException>(() =>
            criteria.ListAsync(new(0, 101), null, null, null, false, Token)
        );
        var (_, another) = await Organization();
        await using var foreign = fixture.Services(owner, another);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            foreign.GetRequiredService<ICriteriaService>().GetAsync(first.Items[0].Slug, Token)
        );
    }

    [Fact]
    public async Task CriteriaService_StaleDraftWrite_IsRejectedWithoutAcceptedHistory()
    {
        var (owner, organization) = await Organization();
        await using var originalScope = fixture.Services(owner, organization);
        var criteria = originalScope.GetRequiredService<ICriteriaService>();
        var original = await criteria.CreateAsync(Token);
        var saved = await criteria.SaveDraftAsync(
            original.Slug,
            new(Complete(), "Current", original.Version),
            Token
        );
        await using var staleScope = fixture.Services(owner, organization);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            staleScope
                .GetRequiredService<ICriteriaService>()
                .SaveDraftAsync(
                    original.Slug,
                    new(Complete("Stale"), "stale", original.Version),
                    Token
                )
        );
        Assert.Equal("Current", (await criteria.GetAsync(saved.Slug, Token)).Draft!.Context);
        Assert.Equal(2, (await criteria.GetHistoryAsync(saved.Slug, new(), Token)).TotalCount);
    }

    [Fact]
    public async Task CriteriaService_ViewGrant_DoesNotPermitMaintenanceOrConversationAccess()
    {
        var (owner, organization) = await Organization(maintain: false);
        await using var scope = fixture.Services(owner, organization);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            criteria.ListAsync(new(), null, null, null, false, Token)
        );
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(HiringPermissions.View, true, 0), Token);
        Assert.Empty((await criteria.ListAsync(new(), null, null, null, false, Token)).Items);
        await Assert.ThrowsAsync<AccessDeniedException>(() => criteria.CreateAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            scope.GetRequiredService<ICriterionConversations>().GetAssistanceStatusAsync(Token)
        );
    }

    [Fact]
    public async Task CriteriaService_HistoryPaging_ReturnsStableDistinctEntries()
    {
        var (owner, organization) = await Organization();
        await using var scope = fixture.Services(owner, organization);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var record = await criteria.CreateAsync(Token);
        for (var i = 0; i < 4; i++)
            record = await criteria.SaveDraftAsync(
                record.Slug,
                new(Complete("Name " + i), "", record.Version),
                Token
            );
        var first = await criteria.GetHistoryAsync(record.Slug, new(0, 2), Token);
        var second = await criteria.GetHistoryAsync(record.Slug, new(1, 2), Token);
        Assert.Equal(5, first.TotalCount);
        Assert.Equal(2, second.Items.Count);
        Assert.Empty(first.Items.Select(x => x.Id).Intersect(second.Items.Select(x => x.Id)));
    }

    [Fact]
    public async Task CriteriaService_RuntimeGrantsAndTenantIsolation_ProtectHistoryAndOtherOrganizations()
    {
        var (owner, organization) = await Organization();
        var (otherOwner, other) = await Organization();
        await using var scope = fixture.Services(owner, organization);
        var created = await scope.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        // Even a human with explicit grants in both tenants cannot read the other tenant's record.
        await using var otherScope = fixture.Services(otherOwner, other);
        await Assert.ThrowsAsync<CriterionNotFoundException>(() =>
            otherScope.GetRequiredService<ICriteriaService>().GetAsync(created.Slug, Token)
        );
        Assert.False(scope.GetRequiredService<HiringDbContext>().Database.HasPendingModelChanges());
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(Token);
        foreach (
            var sql in new[]
            {
                "DELETE FROM hiring.history",
                "UPDATE hiring.history SET action = 'rewritten'",
                "DELETE FROM hiring.agent_checkpoints",
                "UPDATE hiring.agent_history SET messages = '[]'",
                "DELETE FROM hiring.conversation_entries",
                "ALTER TABLE hiring.criteria ADD COLUMN forbidden text",
                "SELECT * FROM hiring.__migrations",
            }
        )
        {
            var error = await Assert.ThrowsAsync<PostgresException>(async () =>
            {
                await using var command = new NpgsqlCommand(sql, connection);
                await command.ExecuteNonQueryAsync(Token);
            });
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
        }

        Assert.NotNull(created);
    }

    [Fact]
    public async Task HiringEndpoints_InvalidPageAndMissingCsrf_RejectRequests()
    {
        var subject = "hiring-http-" + Guid.NewGuid();
        var user = await fixture.Account(subject);
        await using var setup = fixture.Services(user.Id, null);
        var organization = await setup
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Hiring HTTP", Token);
        await using var grants = fixture.Services(user.Id, organization.Id);
        await grants
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(user.Id, new(HiringPermissions.Maintain, true, 0), Token);
        using var client = fixture.Client(subject);
        var prefix = $"/api/organizations/{organization.Slug}/hiring/criteria";
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (await client.GetAsync(prefix + "?pageSize=101", Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync(prefix, null, Token)).StatusCode
        );
        var page = await client.GetFromJsonAsync<PagedResult<CriterionSummary>>(prefix, Token);
        Assert.NotNull(page);
        Assert.Empty(page.Items);
    }

    [Fact]
    public async Task CriteriaService_AuditFailure_RollsBackDraftMutation()
    {
        var (owner, organization) = await Organization();
        await using var scope = fixture.Services(owner, organization);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var criterion = await criteria.CreateAsync(Token);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var install = new NpgsqlCommand(
            """
            CREATE FUNCTION hiring.reject_history() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN RAISE EXCEPTION 'fixture history failure'; END; $$;
            CREATE TRIGGER reject_history BEFORE INSERT ON hiring.history FOR EACH ROW EXECUTE FUNCTION hiring.reject_history();
            """,
            connection
        );
        await install.ExecuteNonQueryAsync(Token);
        try
        {
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                criteria.SaveDraftAsync(
                    criterion.Slug,
                    new(Complete("Should roll back"), "", criterion.Version),
                    Token
                )
            );
            await using var fresh = fixture.Services(owner, organization);
            var unchanged = await fresh
                .GetRequiredService<ICriteriaService>()
                .GetAsync(criterion.Slug, Token);
            Assert.Equal(criterion.Version, unchanged.Version);
            Assert.Equal("", unchanged.Draft!.Content.Name);
            Assert.Equal(
                1,
                (
                    await fresh
                        .GetRequiredService<ICriteriaService>()
                        .GetHistoryAsync(criterion.Slug, new(), Token)
                ).TotalCount
            );
        }
        finally
        {
            await using var remove = new NpgsqlCommand(
                "DROP TRIGGER reject_history ON hiring.history; DROP FUNCTION hiring.reject_history();",
                connection
            );
            await remove.ExecuteNonQueryAsync(Token);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringDbContext_ForeignTenantWrites_AreRejected(bool asynchronous)
    {
        var (owner, organization) = await Organization();
        await using var scope = fixture.Services(owner, organization);
        var db = scope.GetRequiredService<HiringDbContext>();
        var type = db
            .Model.GetEntityTypes()
            .Single(x => x.ClrType.Name == "AssessmentCriterion")
            .ClrType;
        var row = Activator.CreateInstance(type, nonPublic: true)!;
        var entry = db.Add(row);
        entry.Property("OrganizationId").CurrentValue = Guid.NewGuid();
        entry.Property("Id").CurrentValue = Guid.NewGuid();
        entry.Property("Slug").CurrentValue = "foreign";
        if (asynchronous)
            await Assert.ThrowsAsync<Gloaming.Tenancy.EntityFrameworkCore.TenantOwnershipException>(
                () =>
                    db.SaveChangesAsync(Token)
            );
        else
            Assert.Throws<Gloaming.Tenancy.EntityFrameworkCore.TenantOwnershipException>(() =>
                db.SaveChanges()
            );
    }

    [Fact]
    public async Task HiringDbContext_PublishedRevisionMutation_IsRejectedBySaveGuard()
    {
        var (owner, organization) = await Organization();
        await using var scope = fixture.Services(owner, organization);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var criterion = await criteria.CreateAsync(Token);
        criterion = await criteria.SaveDraftAsync(
            criterion.Slug,
            new(Complete(), "", criterion.Version),
            Token
        );
        await criteria.PublishAsync(criterion.Slug, criterion.Version, Token);
        var db = scope.GetRequiredService<HiringDbContext>();
        var revision = db
            .ChangeTracker.Entries()
            .Single(x => x.Metadata.ClrType.Name == "CriterionRevisionRow");
        revision.Property("Name").CurrentValue = "Illegal published edit";
        await using var transaction = await db.Database.BeginTransactionAsync(Token);
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(Token));
    }

    internal async Task<(Guid Owner, Guid Organization)> Organization(bool maintain = true)
    {
        var owner = (await fixture.Account("hiring-" + Guid.NewGuid())).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Hiring definitions", Token);
        if (maintain)
        {
            await using var scope = fixture.Services(owner, organization.Id);
            await scope
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(owner, new(HiringPermissions.Maintain, true, 0), Token);
        }

        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 1000, 100000000);
        return (owner, organization.Id);
    }
}

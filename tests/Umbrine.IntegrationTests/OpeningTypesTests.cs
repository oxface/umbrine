using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OpeningTypesTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static CriterionDraft Rubric(string name) =>
        new(
            name,
            "Observable behavior",
            CriterionRatingScales
                .Proficiency.Select(x => new RubricLevelDraft(
                    x.Key,
                    x.Label,
                    "Evidence for " + x.Label
                ))
                .ToArray()
        );

    private static OpeningTypeDraft Content(
        string name,
        params OpeningTypeCriterionReference[] references
    ) => new(name, "Reusable assessment scope", "Saved intent", references);

    [Fact]
    public async Task OpeningTypes_DraftDependenciesAndExplicitRevisionAdoption_PreservePublishedScopes()
    {
        var (owner, organization, _) = await Organization();
        await using var scope = fixture.Services(owner, organization);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var types = scope.GetRequiredService<IOpeningTypesService>();
        var criterion = await criteria.CreateAsync(Token);
        criterion = await criteria.SaveDraftAsync(
            criterion.Slug,
            new(Rubric("HTTP APIs"), "Private authoring notes", criterion.Version),
            Token
        );
        var first = await types.CreateAsync(Token);
        Assert.Equal(
            Assert.Single((await types.GetHistoryAsync(first.Slug, new(), Token)).Items).OccurredAt,
            first.DraftUpdatedAt
        );
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            types.PublishAsync(first.Slug, first.Version, Token)
        );
        first = await types.SaveDraftAsync(
            first.Slug,
            new(
                Content(".NET", new OpeningTypeCriterionReference(criterion.Slug, 1)),
                first.Version
            ),
            Token
        );
        Assert.False(Assert.Single(first.Draft!.Criteria).IsPublished);
        Assert.Equal(
            (await types.GetHistoryAsync(first.Slug, new(), Token)).Items[0].OccurredAt,
            first.DraftUpdatedAt
        );
        var second = await types.CreateAsync(Token);
        second = await types.SaveDraftAsync(
            second.Slug,
            new(
                Content("Fullstack", new OpeningTypeCriterionReference(criterion.Slug, 1)),
                second.Version
            ),
            Token
        );
        var failure = await Assert.ThrowsAsync<HiringValidationException>(() =>
            types.PublishAsync(first.Slug, first.Version, Token)
        );
        Assert.Equal("hiring.opening-type.dependencies", failure.Code);
        Assert.Equal(2, (await types.GetHistoryAsync(first.Slug, new(), Token)).TotalCount);

        criterion = await criteria.SaveDraftAsync(
            criterion.Slug,
            new(Rubric("HTTP API design"), "Updated", criterion.Version),
            Token
        );
        Assert.Equal(
            "HTTP API design",
            (await types.GetAsync(first.Slug, Token)).Draft!.Criteria[0].Content.Name
        );
        criterion = await criteria.PublishAsync(criterion.Slug, criterion.Version, Token);
        first = await types.PublishAsync(first.Slug, first.Version, Token);
        Assert.Null(first.DraftUpdatedAt);
        second = await types.PublishAsync(second.Slug, second.Version, Token);
        Assert.True(Assert.Single(first.Published!.Criteria).IsPublished);
        Assert.Equal(
            second.Published!.Criteria[0].CriterionSlug,
            first.Published.Criteria[0].CriterionSlug
        );
        Assert.DoesNotContain(
            "Private authoring notes",
            System.Text.Json.JsonSerializer.Serialize(first)
        );
        Assert.NotEqual(default, first.PublishedRevisions[0].PublishedAt);

        criterion = await criteria.ReviseAsync(criterion.Slug, criterion.Version, Token);
        criterion = await criteria.SaveDraftAsync(
            criterion.Slug,
            new(Rubric("Changed meaning"), "", criterion.Version),
            Token
        );
        criterion = await criteria.PublishAsync(criterion.Slug, criterion.Version, Token);
        Assert.Equal(
            "HTTP API design",
            (await types.GetAsync(first.Slug, Token)).Published!.Criteria[0].Content.Name
        );
        first = await types.ReviseAsync(first.Slug, first.Version, Token);
        Assert.Equal(1, first.Draft!.Content.Criteria[0].Revision);
        first = await types.SaveDraftAsync(
            first.Slug,
            new(
                Content(".NET v2", new OpeningTypeCriterionReference(criterion.Slug, 2)),
                first.Version
            ),
            Token
        );
        first = await types.PublishAsync(first.Slug, first.Version, Token);
        Assert.Equal(2, first.Published!.Criteria[0].Revision);
        var original = await types.GetRevisionAsync(first.Slug, 1, Token);
        Assert.Equal("HTTP API design", original.Criteria[0].Content.Name);
        Assert.Equal(1, original.Criteria[0].Revision);
        var history = await types.GetHistoryAsync(first.Slug, new(0, 100), Token);
        Assert.Equal(6, history.TotalCount);
        var publication = history.Items.Single(x =>
            x.Action == "opening-type.published"
            && x.Details.GetProperty("Revision").GetProperty("Number").GetInt32() == 1
        );
        Assert.Equal(
            "HTTP API design",
            publication
                .Details.GetProperty("Revision")
                .GetProperty("Criteria")[0]
                .GetProperty("Content")
                .GetProperty("Name")
                .GetString()
        );
        Assert.Equal(
            first.PublishedRevisions.Single(x => x.Number == 1).PublishedAt,
            publication.OccurredAt,
            TimeSpan.FromSeconds(1)
        );
    }

    [Fact]
    public async Task OpeningTypes_AssociationOrderingRemovalAndDuplicates_KeepAnExplicitUniqueScope()
    {
        var (owner, organization, _) = await Organization();
        await using var scope = fixture.Services(owner, organization);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var a = await criteria.CreateAsync(Token);
        var b = await criteria.CreateAsync(Token);
        var types = scope.GetRequiredService<IOpeningTypesService>();
        var type = await types.CreateAsync(Token);
        type = await types.SaveDraftAsync(
            type.Slug,
            new(
                Content(
                    "Scope",
                    new OpeningTypeCriterionReference(a.Slug, 1),
                    new OpeningTypeCriterionReference(b.Slug, 1)
                ),
                type.Version
            ),
            Token
        );
        type = await types.SaveDraftAsync(
            type.Slug,
            new(
                Content(
                    "Scope",
                    new OpeningTypeCriterionReference(b.Slug, 1),
                    new OpeningTypeCriterionReference(a.Slug, 1)
                ),
                type.Version
            ),
            Token
        );
        Assert.Equal([b.Slug, a.Slug], type.Draft!.Criteria.Select(x => x.CriterionSlug));
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            types.SaveDraftAsync(
                type.Slug,
                new(
                    Content(
                        "Duplicate",
                        new OpeningTypeCriterionReference(a.Slug, 1),
                        new OpeningTypeCriterionReference(a.Slug, 1)
                    ),
                    type.Version
                ),
                Token
            )
        );
        type = await types.SaveDraftAsync(
            type.Slug,
            new(Content("Scope", new OpeningTypeCriterionReference(a.Slug, 1)), type.Version),
            Token
        );
        Assert.Equal(a.Slug, Assert.Single(type.Draft!.Criteria).CriterionSlug);
        type = await types.SaveDraftAsync(type.Slug, new(new("", "", "", []), type.Version), Token);
        Assert.Empty(type.Draft!.Criteria);
        Assert.False(scope.GetRequiredService<HiringDbContext>().Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task OpeningTypes_ForeignAndMissingReferences_AreRejectedWithoutHistory()
    {
        var (owner, organization, _) = await Organization();
        var (otherOwner, otherOrganization, _) = await Organization();
        await using var foreign = fixture.Services(otherOwner, otherOrganization);
        var criterion = await foreign.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        await using var scope = fixture.Services(owner, organization);
        var types = scope.GetRequiredService<IOpeningTypesService>();
        var type = await types.CreateAsync(Token);
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            types.SaveDraftAsync(
                type.Slug,
                new(
                    Content("Foreign", new OpeningTypeCriterionReference(criterion.Slug, 1)),
                    type.Version
                ),
                Token
            )
        );
        await using var fresh = fixture.Services(owner, organization);
        var unchanged = await fresh
            .GetRequiredService<IOpeningTypesService>()
            .GetAsync(type.Slug, Token);
        Assert.Equal(type.Version, unchanged.Version);
        Assert.Empty(unchanged.Draft!.Content.Criteria);
        Assert.Equal(
            1,
            (
                await fresh
                    .GetRequiredService<IOpeningTypesService>()
                    .GetHistoryAsync(type.Slug, new(), Token)
            ).TotalCount
        );
        await Assert.ThrowsAsync<OpeningTypeNotFoundException>(() =>
            foreign.GetRequiredService<IOpeningTypesService>().GetAsync(type.Slug, Token)
        );
        var localCriterion = await fresh.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            fresh
                .GetRequiredService<IOpeningTypesService>()
                .SaveDraftAsync(
                    type.Slug,
                    new(
                        Content(
                            "Missing revision",
                            new OpeningTypeCriterionReference(localCriterion.Slug, 99)
                        ),
                        type.Version
                    ),
                    Token
                )
        );
    }

    [Fact]
    public async Task OpeningTypes_ConcurrentSaves_AcceptOnlyOneVersionAndAudit()
    {
        var (owner, organization, _) = await Organization();
        await using var setup = fixture.Services(owner, organization);
        var type = await setup.GetRequiredService<IOpeningTypesService>().CreateAsync(Token);
        async Task<bool> Save(string name)
        {
            await using var scope = fixture.Services(owner, organization);
            try
            {
                await scope
                    .GetRequiredService<IOpeningTypesService>()
                    .SaveDraftAsync(type.Slug, new(Content(name), type.Version), Token);
                return true;
            }
            catch (HiringConflictException)
            {
                return false;
            }
        }

        var results = await Task.WhenAll(Save("First"), Save("Second"));
        Assert.Single(results, x => x);
        await using var fresh = fixture.Services(owner, organization);
        var types = fresh.GetRequiredService<IOpeningTypesService>();
        Assert.Equal(type.Version + 1, (await types.GetAsync(type.Slug, Token)).Version);
        Assert.Equal(2, (await types.GetHistoryAsync(type.Slug, new(), Token)).TotalCount);
    }

    [Fact]
    public async Task OpeningTypes_SeparatePermissions_ProtectTypesAndCriterionSources()
    {
        var (owner, organization, _) = await Organization();
        await using var setup = fixture.Services(owner, organization);
        var criterion = await setup.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        var type = await setup.GetRequiredService<IOpeningTypesService>().CreateAsync(Token);
        type = await setup
            .GetRequiredService<IOpeningTypesService>()
            .SaveDraftAsync(
                type.Slug,
                new(
                    Content("Protected", new OpeningTypeCriterionReference(criterion.Slug, 1)),
                    type.Version
                ),
                Token
            );
        var grants = setup.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner, new(HiringPermissions.Maintain, false, 1), Token);
        await using var noCriteria = fixture.Services(owner, organization);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            noCriteria.GetRequiredService<ICriteriaService>().CreateAsync(Token)
        );
        Assert.Single(
            (
                await noCriteria
                    .GetRequiredService<IOpeningTypesService>()
                    .ListAsync(new(), null, null, null, false, Token)
            ).Items
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            noCriteria.GetRequiredService<IOpeningTypesService>().GetAsync(type.Slug, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            noCriteria
                .GetRequiredService<IOpeningTypesService>()
                .GetHistoryAsync(type.Slug, new(), Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            noCriteria
                .GetRequiredService<IOpeningTypesService>()
                .SaveDraftAsync(type.Slug, new(Content("Remove source"), type.Version), Token)
        );
        await grants.ChangeAsync(owner, new(OpeningTypePermissions.Maintain, false, 1), Token);
        await grants.ChangeAsync(owner, new(OpeningTypePermissions.View, true, 0), Token);
        await grants.ChangeAsync(owner, new(HiringPermissions.View, true, 0), Token);
        await using var reader = fixture.Services(owner, organization);
        Assert.NotNull(
            await reader.GetRequiredService<IOpeningTypesService>().GetAsync(type.Slug, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            reader.GetRequiredService<IOpeningTypesService>().CreateAsync(Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            reader
                .GetRequiredService<IOpeningTypesService>()
                .PublishAsync(type.Slug, type.Version, Token)
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringDbContext_PublishedTypeAndAssociationWrites_AreRejected(
        bool asynchronous
    )
    {
        var (owner, organization, _) = await Organization();
        await using var setup = fixture.Services(owner, organization);
        var criteria = setup.GetRequiredService<ICriteriaService>();
        var criterion = await criteria.CreateAsync(Token);
        criterion = await criteria.SaveDraftAsync(
            criterion.Slug,
            new(Rubric("HTTP"), "", criterion.Version),
            Token
        );
        await criteria.PublishAsync(criterion.Slug, criterion.Version, Token);
        var types = setup.GetRequiredService<IOpeningTypesService>();
        var type = await types.CreateAsync(Token);
        type = await types.SaveDraftAsync(
            type.Slug,
            new(
                Content("Published", new OpeningTypeCriterionReference(criterion.Slug, 1)),
                type.Version
            ),
            Token
        );
        await types.PublishAsync(type.Slug, type.Version, Token);
        var typeId = setup
            .GetRequiredService<HiringDbContext>()
            .ChangeTracker.Entries()
            .Single(x => x.Metadata.ClrType.Name == "OpeningType")
            .Property("Id")
            .CurrentValue!;
        foreach (var target in new[] { "revision", "association", "delete", "insert" })
        {
            await using var scope = fixture.Services(owner, organization);
            var db = scope.GetRequiredService<HiringDbContext>();
            var revisionType = db
                .Model.GetEntityTypes()
                .Single(x => x.ClrType.Name == "OpeningTypeRevisionRow")
                .ClrType;
            var associationType = db
                .Model.GetEntityTypes()
                .Single(x => x.ClrType.Name == "OpeningTypeCriterionRow")
                .ClrType;
            if (target == "revision")
            {
                var row = (await db.FindAsync(revisionType, [organization, typeId, 1], Token))!;
                db.Entry(row).Property("Name").CurrentValue = "Illegal edit";
            }
            else if (target == "insert")
            {
                var row = Activator.CreateInstance(associationType, nonPublic: true)!;
                var entry = db.Entry(row);
                entry.Property("OrganizationId").CurrentValue = organization;
                entry.Property("OpeningTypeId").CurrentValue = typeId;
                entry.Property("OpeningTypeRevision").CurrentValue = 1;
                entry.Property("CriterionId").CurrentValue = Guid.NewGuid();
                entry.Property("CriterionSlug").CurrentValue = "other";
                entry.Property("CriterionRevision").CurrentValue = 1;
                entry.State = EntityState.Added;
            }
            else
            {
                var row = (
                    await db.FindAsync(
                        associationType,
                        [organization, typeId, 1, criterion.Id],
                        Token
                    )
                )!;
                if (target == "association")
                    db.Entry(row).Property("Position").CurrentValue = 9;
                else
                    db.Remove(row);
            }

            await using var transaction = await db.Database.BeginTransactionAsync(Token);
            if (asynchronous)
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    db.SaveChangesAsync(Token)
                );
            else
                Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
        }
    }

    [Fact]
    public async Task OpeningTypes_ListAndHistoryPaging_ApplyServerFiltersAndStableOrdering()
    {
        var (owner, organization, _) = await Organization();
        await using var scope = fixture.Services(owner, organization);
        var types = scope.GetRequiredService<IOpeningTypesService>();
        for (var i = 0; i < 12; i++)
        {
            var type = await types.CreateAsync(Token);
            await types.SaveDraftAsync(
                type.Slug,
                new(Content($"Scope {i:D2}"), type.Version),
                Token
            );
        }

        var first = await types.ListAsync(new(0, 5), "Scope", "draft", "name", false, Token);
        var second = await types.ListAsync(new(1, 5), "Scope", "draft", "name", false, Token);
        Assert.Equal(12, first.TotalCount);
        Assert.Equal("Scope 00", first.Items[0].Name);
        Assert.Equal("Scope 05", second.Items[0].Name);
        Assert.Empty((await types.ListAsync(new(), "%", null, null, false, Token)).Items);
        Assert.Empty((await types.ListAsync(new(), null, "published", null, false, Token)).Items);
        Assert.Equal(
            "Scope 11",
            (await types.ListAsync(new(), null, null, "name", true, Token)).Items[0].Name
        );
        await Assert.ThrowsAsync<InvalidPageException>(() =>
            types.ListAsync(new(0, 101), null, null, null, false, Token)
        );
        var history1 = await types.GetHistoryAsync(first.Items[0].Slug, new(0, 1), Token);
        var history2 = await types.GetHistoryAsync(first.Items[0].Slug, new(1, 1), Token);
        Assert.Equal(2, history1.TotalCount);
        Assert.NotEqual(history1.Items[0].Id, history2.Items[0].Id);
    }

    [Fact]
    public async Task OpeningTypeEndpoints_InvalidPagesAndMissingCsrf_AreRejected()
    {
        var (_, _, slug, subject) = await HttpOrganization();
        using var client = fixture.Client(subject);
        var path = $"/api/organizations/{slug}/hiring/opening-types";
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(path, Token)).StatusCode);
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (await client.GetAsync(path + "?pageSize=101", Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync(path, null, Token)).StatusCode
        );
        using var outsider = fixture.Client("opening-type-outsider-" + Guid.NewGuid());
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync(path, Token)).StatusCode);
    }

    [Fact]
    public async Task OpeningTypes_AuditFailure_RollsBackScopeAndVersion()
    {
        var (owner, organization, _) = await Organization();
        await using var scope = fixture.Services(owner, organization);
        var types = scope.GetRequiredService<IOpeningTypesService>();
        var criterion = await scope.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        var type = await types.CreateAsync(Token);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var install = new NpgsqlCommand(
            """
            CREATE FUNCTION hiring.reject_type_history() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN IF NEW.action LIKE 'opening-type.%' THEN RAISE EXCEPTION 'fixture history failure'; END IF; RETURN NEW; END; $$;
            CREATE TRIGGER reject_type_history BEFORE INSERT ON hiring.history FOR EACH ROW EXECUTE FUNCTION hiring.reject_type_history();
            """,
            connection
        );
        await install.ExecuteNonQueryAsync(Token);
        try
        {
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                types.SaveDraftAsync(
                    type.Slug,
                    new(
                        Content(
                            "Must roll back",
                            new OpeningTypeCriterionReference(criterion.Slug, 1)
                        ),
                        type.Version
                    ),
                    Token
                )
            );
            await using var fresh = fixture.Services(owner, organization);
            var unchanged = await fresh
                .GetRequiredService<IOpeningTypesService>()
                .GetAsync(type.Slug, Token);
            Assert.Equal(type.Version, unchanged.Version);
            Assert.Equal("", unchanged.Draft!.Content.Name);
            Assert.Empty(unchanged.Draft.Criteria);
            Assert.Equal(
                1,
                (
                    await fresh
                        .GetRequiredService<IOpeningTypesService>()
                        .GetHistoryAsync(type.Slug, new(), Token)
                ).TotalCount
            );
        }
        finally
        {
            await using var remove = new NpgsqlCommand(
                "DROP TRIGGER reject_type_history ON hiring.history; DROP FUNCTION hiring.reject_type_history();",
                connection
            );
            await remove.ExecuteNonQueryAsync(Token);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringDbContext_ForeignTypeRows_AreRejectedBeforeSaving(bool asynchronous)
    {
        var (owner, organization, _) = await Organization();
        foreach (
            var name in new[] { "OpeningType", "OpeningTypeRevisionRow", "OpeningTypeCriterionRow" }
        )
        {
            await using var scope = fixture.Services(owner, organization);
            var db = scope.GetRequiredService<HiringDbContext>();
            var type = db.Model.GetEntityTypes().Single(x => x.ClrType.Name == name).ClrType;
            var row = Activator.CreateInstance(type, nonPublic: true)!;
            var entry = db.Add(row);
            entry.Property("OrganizationId").CurrentValue = Guid.NewGuid();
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
    }

    [Fact]
    public async Task OpeningTypeAssociations_ForeignCriterionId_IsRejectedByDatabaseConstraint()
    {
        var (owner, organization, _) = await Organization();
        var (otherOwner, otherOrganization, _) = await Organization();
        await using var scope = fixture.Services(owner, organization);
        var type = await scope.GetRequiredService<IOpeningTypesService>().CreateAsync(Token);
        await using var foreign = fixture.Services(otherOwner, otherOrganization);
        var criterion = await foreign.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO hiring.opening_type_criteria ("OrganizationId", "OpeningTypeId", "OpeningTypeRevision", "CriterionId", "CriterionSlug", "CriterionRevision", "Position")
            SELECT "OrganizationId", "Id", 1, @criterion, @criterionSlug, 1, 0 FROM hiring.opening_types WHERE "OrganizationId" = @organization AND "Slug" = @slug
            """,
            connection
        );
        command.Parameters.AddWithValue("organization", organization);
        command.Parameters.AddWithValue("slug", type.Slug);
        command.Parameters.AddWithValue("criterion", criterion.Id);
        command.Parameters.AddWithValue("criterionSlug", criterion.Slug);
        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            command.ExecuteNonQueryAsync(Token)
        );
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, exception.SqlState);
    }

    private async Task<(Guid Owner, Guid Organization, string Slug)> Organization()
    {
        var (owner, organization, slug, _) = await HttpOrganization();
        return (owner, organization, slug);
    }

    private async Task<(
        Guid Owner,
        Guid Organization,
        string Slug,
        string Subject
    )> HttpOrganization()
    {
        var subject = "opening-type-" + Guid.NewGuid();
        var owner = (await fixture.Account(subject)).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Opening types", Token);
        await using var scope = fixture.Services(owner, organization.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner, new(HiringPermissions.Maintain, true, 0), Token);
        await grants.ChangeAsync(owner, new(OpeningTypePermissions.Maintain, true, 0), Token);
        return (owner, organization.Id, organization.Slug, subject);
    }
}

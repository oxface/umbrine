using System.Reflection;
using System.Text.Json;
using Gloaming.Persistence.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class HiringJsonPersistenceTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<(
        Guid Owner,
        Guid Organization,
        OpeningDetail Opening,
        CriterionDetail Criterion
    )> PrepareAsync()
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        await using var scope = fixture.Services(owner, organization);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(owner, new(OpeningPermissions.Maintain, true, 0), Token);
        await permissions.ChangeAsync(owner, new(OpeningTypePermissions.Maintain, true, 0), Token);
        var defaults = scope.GetRequiredService<ICriterionDefaults>();
        await defaults.SaveAsync(new(0, [new("basic", "Basic"), new("expert", "Expert")]), Token);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var criterion = await criteria.CreateAsync(Token);
        criterion = await criteria.SaveDraftAsync(
            criterion.Slug,
            new(
                new(
                    "Testing",
                    "Evidence",
                    [
                        new("basic", "Basic", "Basic evidence"),
                        new("expert", "Expert", "Expert evidence"),
                    ]
                ),
                "Library context",
                criterion.Version
            ),
            Token
        );
        var additional = await criteria.CreateAsync(Token);
        var types = scope.GetRequiredService<IOpeningTypesService>();
        var type = await types.CreateAsync(Token);
        type = await types.SaveDraftAsync(
            type.Slug,
            new(new("Developer", "Scope", "", [new(criterion.Slug, 1)]), type.Version),
            Token
        );
        var openings = scope.GetRequiredService<IOpeningsService>();
        var opening = await openings.CreateAsync(Token);
        opening = await openings.SaveDraftAsync(
            opening.Slug,
            new(
                opening.Draft with
                {
                    Name = "Developer",
                    Description = "Product development",
                    BackgroundNotes = "Original context",
                    OpeningType = new(type.Slug, 1),
                    AdditionalCriteria = [new(additional.Slug, 1)],
                    Requirements =
                    [
                        new(
                            criterion.Slug,
                            "expert",
                            OpeningPriority.High,
                            "Interview evidence",
                            false
                        ),
                        new(additional.Slug, null, null, "", false),
                    ],
                },
                opening.Version,
                opening.SourceVersion
            ),
            Token
        );
        return (owner, organization, opening, criterion);
    }

    [Fact]
    public async Task HiringJson_RetainedDocuments_RoundTripWithoutChangingShapeOrSharingCollections()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var db = scope.GetRequiredService<HiringDbContext>();
        // Seed the prior serializer's exact representation in this disposable test database.
        var openingJson = JsonSerializer.Serialize(data.Opening.Draft);
        var criterionJson = JsonSerializer.Serialize(data.Criterion.Draft!.Content);
        var levelsJson = JsonSerializer.Serialize(
            new RatingScaleLevel[] { new("basic", "Basic"), new("expert", "Expert") }
        );
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE hiring.openings SET \"DraftJson\" = {openingJson}::jsonb WHERE \"OrganizationId\" = {data.Organization} AND \"Slug\" = {data.Opening.Slug}",
            Token
        );
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE hiring.criterion_revisions SET \"ContentJson\" = {criterionJson}::jsonb WHERE \"OrganizationId\" = {data.Organization} AND \"CriterionId\" = {data.Criterion.Id} AND \"Number\" = 1",
            Token
        );
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE hiring.criterion_defaults SET \"LevelsJson\" = {levelsJson}::jsonb WHERE \"OrganizationId\" = {data.Organization}",
            Token
        );
        var openings = scope.GetRequiredService<IOpeningsService>();
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var current = await openings.GetAsync(data.Opening.Slug, Token);
        Assert.Equal(data.Opening.SourceVersion, current.SourceVersion);
        Assert.Single(current.Draft.AdditionalCriteria);
        Assert.Equal(2, current.Draft.Requirements.Count);
        Assert.Equal(OpeningPriority.High, current.Draft.Requirements[0].Priority);
        Assert.Null(current.Draft.Requirements[1].Priority);
        Assert.Equal(
            2,
            (await criteria.GetAsync(data.Criterion.Slug, Token)).Draft!.Content.Levels.Count
        );
        Assert.Equal(
            2,
            (await scope.GetRequiredService<ICriterionDefaults>().GetAsync(Token)).Levels.Count
        );

        var requirements = Assert.IsType<OpeningRequirementDraft[]>(current.Draft.Requirements);
        requirements[0] = requirements[0] with { AssessmentNotes = "Unadopted change" };
        Assert.Equal(
            "Interview evidence",
            (await openings.GetAsync(current.Slug, Token)).Draft.Requirements[0].AssessmentNotes
        );

        current = await openings.GetAsync(current.Slug, Token);
        current = await openings.SaveDraftAsync(
            current.Slug,
            new(current.Draft with { OpeningType = null }, current.Version, current.SourceVersion),
            Token
        );
        db.ChangeTracker.Clear();
        current = await openings.GetAsync(current.Slug, Token);
        Assert.Null(current.Draft.OpeningType);
        current = await openings.SaveDraftAsync(
            current.Slug,
            new(
                current.Draft with
                {
                    OpeningType = data.Opening.Draft.OpeningType,
                },
                current.Version,
                current.SourceVersion
            ),
            Token
        );
        db.ChangeTracker.Clear();
        current = await openings.GetAsync(current.Slug, Token);
        Assert.Equal(data.Opening.Draft.OpeningType, current.Draft.OpeningType);
        Assert.Single(current.Draft.AdditionalCriteria);
        Assert.Equal(2, current.Draft.Requirements.Count);
        var retained = await db
            .Database.SqlQuery<string>(
                $"SELECT \"DraftJson\"::text AS \"Value\" FROM hiring.openings WHERE \"OrganizationId\" = {data.Organization} AND \"Slug\" = {current.Slug}"
            )
            .SingleAsync(Token);
        using var document = JsonDocument.Parse(retained);
        Assert.Equal(
            "High",
            document.RootElement.GetProperty("Requirements")[0].GetProperty("Priority").GetString()
        );
        Assert.Equal(
            JsonValueKind.Null,
            document.RootElement.GetProperty("Requirements")[1].GetProperty("Priority").ValueKind
        );
    }

    [Fact]
    public async Task HiringJson_RequestAndResponseCollections_CannotMutateTrackedContent()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var db = scope.GetRequiredService<HiringDbContext>();
        var openings = scope.GetRequiredService<IOpeningsService>();
        var request = data.Opening.Draft with
        {
            AdditionalCriteria = data.Opening.Draft.AdditionalCriteria.ToList(),
            Requirements = data.Opening.Draft.Requirements.ToList(),
        };
        var saved = await openings.SaveDraftAsync(
            data.Opening.Slug,
            new(request, data.Opening.Version, data.Opening.SourceVersion),
            Token
        );
        request.AdditionalCriteria.Clear();
        request.Requirements.Clear();
        saved.Draft.AdditionalCriteria[0] = new("unadopted", 99);
        saved.Draft.Requirements[0] = saved.Draft.Requirements[0] with
        {
            AssessmentNotes = "Unadopted response edit",
        };
        var trackedOpening = Assert.IsType<OpeningDraft>(
            Entry(db, "Opening").ComplexProperty("Draft").CurrentValue
        );
        Assert.Single(trackedOpening.AdditionalCriteria);
        Assert.Equal(2, trackedOpening.Requirements.Count);
        Assert.Equal(
            data.Opening.Draft.AdditionalCriteria[0],
            trackedOpening.AdditionalCriteria[0]
        );
        Assert.Equal("Interview evidence", trackedOpening.Requirements[0].AssessmentNotes);

        var criteria = scope.GetRequiredService<ICriteriaService>();
        var requestedLevels = data.Criterion.Draft!.Content.Levels.ToList();
        var criterionRequest = data.Criterion.Draft.Content with { Levels = requestedLevels };
        var savedCriterion = await criteria.SaveDraftAsync(
            data.Criterion.Slug,
            new(criterionRequest, data.Criterion.Draft.Context, data.Criterion.Version),
            Token
        );
        requestedLevels.Clear();
        Assert.Throws<NotSupportedException>(() =>
            ((IList<RubricLevelDraft>)savedCriterion.Draft!.Content.Levels)[0] = new(
                "changed",
                "Changed",
                "Not adopted"
            )
        );
        var trackedCriterion = GetList<RubricLevelDraft>(
            Entry(db, "CriterionRevisionRow").ComplexProperty("Content").CurrentValue!,
            "Levels"
        );
        Assert.Equal(2, trackedCriterion.Count);
        Assert.Equal("basic", trackedCriterion[0].Key);
        db.ChangeTracker.DetectChanges();
        Assert.Equal(EntityState.Unchanged, Entry(db, "Opening").State);
        Assert.Equal(EntityState.Unchanged, Entry(db, "CriterionRevisionRow").State);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringJson_NestedOnlyChanges_PersistThroughBothSaveGuards(bool asynchronous)
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var db = scope.GetRequiredService<HiringDbContext>();
        var openings = scope.GetRequiredService<IOpeningsService>();
        var criteria = scope.GetRequiredService<ICriteriaService>();
        await openings.GetAsync(data.Opening.Slug, Token);
        // Load the revision as tracked state without exposing internal model types to this assembly.
        var revisionType = db
            .Model.GetEntityTypes()
            .Single(x => x.ClrType.Name == "CriterionRevisionRow")
            .ClrType;
        var revision = await db.FindAsync(
            revisionType,
            [data.Organization, data.Criterion.Id, 1],
            Token
        );
        Assert.NotNull(revision);
        var defaultsType = db
            .Model.GetEntityTypes()
            .Single(x => x.ClrType.Name == "CriterionDefaultsRow")
            .ClrType;
        await db.FindAsync(defaultsType, [data.Organization], Token);
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        SetValue(
            Entry(db, "Opening").ComplexProperty("Draft").CurrentValue!,
            "BackgroundNotes",
            "Native JSON-only edit"
        );
        var content = Entry(db, "CriterionRevisionRow").ComplexProperty("Content").CurrentValue!;
        GetList<RubricLevelDraft>(content, "Levels")
            .Add(new("advanced", "Advanced", "Added evidence"));
        GetList<RatingScaleLevel>(Entry(db, "CriterionDefaultsRow").Entity, "Levels")
            .Add(new("advanced", "Advanced"));
        await SaveAsync(db, asynchronous);
        db.ChangeTracker.Clear();
        db.ChangeTracker.AutoDetectChangesEnabled = true;
        var opening = await openings.GetAsync(data.Opening.Slug, Token);
        Assert.Equal("Native JSON-only edit", opening.Draft.BackgroundNotes);
        Assert.Equal(data.Opening.Version, opening.Version);
        Assert.Equal(data.Opening.Draft.Name, opening.Draft.Name);
        Assert.Equal(
            3,
            (await criteria.GetAsync(data.Criterion.Slug, Token)).Draft!.Content.Levels.Count
        );
        Assert.Equal(
            3,
            (await scope.GetRequiredService<ICriterionDefaults>().GetAsync(Token)).Levels.Count
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringJson_PublishedNestedCollectionEdit_IsRejected(bool asynchronous)
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        await criteria.PublishAsync(data.Criterion.Slug, data.Criterion.Version, Token);
        var db = scope.GetRequiredService<HiringDbContext>();
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        var content = Entry(db, "CriterionRevisionRow").ComplexProperty("Content").CurrentValue!;
        GetList<RubricLevelDraft>(content, "Levels").Clear();
        await Assert.ThrowsAsync<InvalidOperationException>(() => SaveAsync(db, asynchronous));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringJson_ForeignTenantNestedEdit_IsRejected(bool asynchronous)
    {
        var data = await PrepareAsync();
        object opening;
        await using (var source = fixture.Services(data.Owner, data.Organization))
        {
            await source.GetRequiredService<IOpeningsService>().GetAsync(data.Opening.Slug, Token);
            opening = Entry(source.GetRequiredService<HiringDbContext>(), "Opening").Entity;
        }

        var other = await new HiringCriteriaTests(fixture).Organization();
        await using var target = fixture.Services(other.Owner, other.Organization);
        var db = target.GetRequiredService<HiringDbContext>();
        db.Attach(opening);
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        SetValue(
            Entry(db, "Opening").ComplexProperty("Draft").CurrentValue!,
            "BackgroundNotes",
            "Foreign edit"
        );
        await Assert.ThrowsAsync<TenantOwnershipException>(() => SaveAsync(db, asynchronous));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringConversationJson_NestedProposalEdit_PersistsWithGuardsAndReadOnlyPublicValues(
        bool asynchronous
    )
    {
        var data = await PrepareAsync();
        Guid conversationId;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var service = scope.GetRequiredService<IOpeningConversations>();
            var result = await service.GenerateProposalAsync(
                data.Opening.Slug,
                new(
                    data.Opening.Version,
                    data.Opening.SourceVersion,
                    "Improve the description only."
                ),
                Token
            );
            conversationId = result.Id;
            var db = scope.GetRequiredService<HiringDbContext>();
            var entry = Entry(db, "OpeningConversationRow");
            var tracked = GetList<OpeningRequirementDraft>(
                entry.ComplexProperty("Proposal").CurrentValue!,
                "Requirements"
            );
            var original = tracked[0];
            Assert.Throws<NotSupportedException>(() =>
                ((IList<OpeningRequirementDraft>)result.Proposal!.Requirements)[0] = original with
                {
                    AssessmentNotes = "Public projection edit",
                }
            );
            Assert.Equal(original.AssessmentNotes, tracked[0].AssessmentNotes);

            db.ChangeTracker.AutoDetectChangesEnabled = false;
            tracked[0] = original with { AssessmentNotes = "Retained nested change" };
            await SaveAsync(db, asynchronous);
        }

        await using var reader = fixture.Services(data.Owner, data.Organization);
        var retained = await reader
            .GetRequiredService<IOpeningConversations>()
            .GetLatestConversationAsync(data.Opening.Slug, Token);
        Assert.Equal(conversationId, retained!.Id);
        Assert.Equal(
            "Retained nested change",
            Assert.Single(retained.Proposal!.Requirements).AssessmentNotes
        );
        Assert.DoesNotContain(
            data.Opening.Draft.Requirements,
            x => x.AssessmentNotes == "Retained nested change"
        );
    }

    private static EntityEntry Entry(HiringDbContext db, string name) =>
        db.ChangeTracker.Entries().Single(x => x.Metadata.ClrType.Name == name);

    private static List<T> GetList<T>(object value, string property) =>
        (List<T>)
            (
                value
                    .GetType()
                    .GetField(
                        char.ToLowerInvariant(property[0]) + property[1..],
                        BindingFlags.Instance | BindingFlags.NonPublic
                    )
                    ?.GetValue(value)
                ?? value.GetType().GetProperty(property)!.GetValue(value)
            )!;

    private static void SetValue(object value, string property, string content) =>
        value.GetType().GetProperty(property)!.SetValue(value, content);

    private static async Task SaveAsync(HiringDbContext db, bool asynchronous)
    {
        if (asynchronous)
            await db.SaveChangesAsync(Token);
        else
            db.SaveChanges();
    }
}

using System.Collections;
using System.Reflection;
using Gloaming.Tenancy.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class HiringPersistenceTests(FoundationFixture fixture)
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
    public async Task HiringRelational_BusinessState_RoundTripsWithoutSharingCollections()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var db = scope.GetRequiredService<HiringDbContext>();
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
        var priorities = await db
            .Database.SqlQuery<string>(
                $"SELECT r.\"Priority\" AS \"Value\" FROM hiring.opening_requirements r JOIN hiring.openings o ON o.\"OrganizationId\" = r.\"OrganizationId\" AND o.\"Id\" = r.\"OpeningId\" WHERE o.\"OrganizationId\" = {data.Organization} AND o.\"Slug\" = {current.Slug} AND r.\"Priority\" IS NOT NULL"
            )
            .ToArrayAsync(Token);
        Assert.Equal("High", Assert.Single(priorities));
    }

    [Fact]
    public async Task HiringRelational_RequestAndResponseCollections_CannotMutateTrackedContent()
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
        var trackedOpening = Entry(db, "Opening");
        var references = trackedOpening
            .Collection("AdditionalCriteria")
            .CurrentValue!.Cast<object>()
            .ToArray();
        var requirements = trackedOpening
            .Collection("Requirements")
            .CurrentValue!.Cast<object>()
            .ToArray();
        var reference = Assert.Single(references);
        Assert.Equal(
            data.Opening.Draft.AdditionalCriteria[0].CriterionSlug,
            db.Entry(reference).Property("CriterionSlug").CurrentValue
        );
        Assert.Equal(2, requirements.Length);
        Assert.Contains(requirements, requirement =>
            Equals(
                db.Entry(requirement).Property("AssessmentNotes").CurrentValue,
                "Interview evidence"
            )
        );
        Assert.DoesNotContain(requirements, requirement =>
            Equals(
                db.Entry(requirement).Property("AssessmentNotes").CurrentValue,
                "Unadopted response edit"
            )
        );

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
        var trackedRevision = Entry(db, "CriterionRevisionRow");
        var levels = trackedRevision.Collection("Levels").CurrentValue!.Cast<object>().ToArray();
        Assert.Equal(2, levels.Length);
        Assert.Contains(levels, level =>
            Equals(db.Entry(level).Property("Key").CurrentValue, "basic")
        );
        var readOnlyLevels = (IList)
            trackedRevision
                .Entity.GetType()
                .GetProperty("Levels")!
                .GetValue(trackedRevision.Entity)!;
        Assert.Throws<NotSupportedException>(() => readOnlyLevels.Clear());
        db.ChangeTracker.DetectChanges();
        Assert.Equal(EntityState.Unchanged, Entry(db, "Opening").State);
        Assert.Equal(EntityState.Unchanged, Entry(db, "CriterionRevisionRow").State);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringRelational_NestedOnlyChanges_PersistThroughBothSaveGuards(
        bool asynchronous
    )
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var db = scope.GetRequiredService<HiringDbContext>();
        var openings = scope.GetRequiredService<IOpeningsService>();
        var criteria = scope.GetRequiredService<ICriteriaService>();
        await LoadTrackedOpeningAsync(db, data.Organization, data.Opening.Slug);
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
        SetValue(Entry(db, "Opening").Entity, "BackgroundNotes", "Relational-only edit");
        SetValue(Entry(db, "CriterionRubricLevel").Entity, "Label", "Updated rubric level");
        SetValue(Entry(db, "CriterionDefaultLevel").Entity, "Label", "Updated default level");
        await SaveAsync(db, asynchronous);
        db.ChangeTracker.Clear();
        db.ChangeTracker.AutoDetectChangesEnabled = true;
        var opening = await openings.GetAsync(data.Opening.Slug, Token);
        Assert.Equal("Relational-only edit", opening.Draft.BackgroundNotes);
        Assert.Equal(data.Opening.Version, opening.Version);
        Assert.Equal(data.Opening.Draft.Name, opening.Draft.Name);
        Assert.Contains(
            (await criteria.GetAsync(data.Criterion.Slug, Token)).Draft!.Content.Levels,
            level => level.Label == "Updated rubric level"
        );
        Assert.Contains(
            (await scope.GetRequiredService<ICriterionDefaults>().GetAsync(Token)).Levels,
            level => level.Label == "Updated default level"
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringRelational_PublishedNestedCollectionEdit_IsRejected(bool asynchronous)
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        await criteria.PublishAsync(data.Criterion.Slug, data.Criterion.Version, Token);
        var db = scope.GetRequiredService<HiringDbContext>();
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        SetValue(
            Entry(db, "CriterionRubricLevel").Entity,
            "Label",
            "Cannot change published evidence"
        );
        await Assert.ThrowsAsync<InvalidOperationException>(() => SaveAsync(db, asynchronous));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringRelational_ForeignTenantNestedEdit_IsRejected(bool asynchronous)
    {
        var data = await PrepareAsync();
        object opening;
        await using (var source = fixture.Services(data.Owner, data.Organization))
        {
            await LoadTrackedOpeningAsync(
                source.GetRequiredService<HiringDbContext>(),
                data.Organization,
                data.Opening.Slug
            );
            opening = Entry(source.GetRequiredService<HiringDbContext>(), "Opening").Entity;
        }

        var other = await new HiringCriteriaTests(fixture).Organization();
        await using var target = fixture.Services(other.Owner, other.Organization);
        var db = target.GetRequiredService<HiringDbContext>();
        db.Attach(opening);
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        SetValue(Entry(db, "OpeningRequirement").Entity, "AssessmentNotes", "Foreign edit");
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
        Assert.DoesNotContain(data.Opening.Draft.Requirements, x =>
            x.AssessmentNotes == "Retained nested change"
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringComplex_TextOnlyChange_PersistsWithoutChangingExclusion(
        bool asynchronous
    )
    {
        var data = await new InterviewContentTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var content = scope.GetRequiredService<IInterviewContentService>();
        var exclusions = scope.GetRequiredService<IInterviewContentExclusions>();
        await exclusions.ExcludeAsync(
            data.Item.Slug,
            new(data.Item.Version, "Keep original"),
            Token
        );
        var original = (await content.GetAsync(data.Item.Slug, Token)).Draft!.Content.Text;
        var db = scope.GetRequiredService<HiringDbContext>();
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        SetValue(
            Entry(db, "InterviewContentRevisionRow").Entity,
            "Text",
            original with
            {
                Prompt = "Changed inline text",
                EstimatedMinutes = 9,
            }
        );
        await SaveAsync(db, asynchronous);

        await using var reader = fixture.Services(data.Owner, data.Organization);
        var restored = await reader
            .GetRequiredService<IInterviewContentService>()
            .GetAsync(data.Item.Slug, Token);
        Assert.Equal("Changed inline text", restored.Draft!.Content.Text.Prompt);
        Assert.Equal(9, restored.Draft.Content.Text.EstimatedMinutes);
        Assert.Null(restored.Draft.Content.Text.TechnologyContext);
        var excluded = Assert.Single(
            (
                await reader
                    .GetRequiredService<IInterviewContentExclusions>()
                    .ListAsync(new(), null, Token)
            ).Items
        );
        Assert.Equal(original, excluded.Content.Text);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringComplex_ForeignTextOnlyChange_IsRejected(bool asynchronous)
    {
        var data = await new InterviewContentTests(fixture).PrepareAsync();
        object revision;
        await using (var source = fixture.Services(data.Owner, data.Organization))
        {
            await source
                .GetRequiredService<IInterviewContentService>()
                .GetAsync(data.Item.Slug, Token);
            var sourceDb = source.GetRequiredService<HiringDbContext>();
            var type = sourceDb
                .Model.GetEntityTypes()
                .Single(x => x.ClrType.Name == "InterviewContentRevisionRow")
                .ClrType;
            revision = (
                await sourceDb.FindAsync(type, [data.Organization, data.Item.Id, 1], Token)
            )!;
        }

        var other = await new HiringCriteriaTests(fixture).Organization();
        await using var target = fixture.Services(other.Owner, other.Organization);
        var db = target.GetRequiredService<HiringDbContext>();
        db.Attach(revision);
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        SetValue(
            revision,
            "Text",
            data.Item.Draft!.Content.Text with
            {
                Prompt = "Foreign text edit",
            }
        );
        await Assert.ThrowsAsync<TenantOwnershipException>(() => SaveAsync(db, asynchronous));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringComplex_PublishedTextOnlyChange_IsRejected(bool asynchronous)
    {
        var data = await new InterviewContentTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        await scope
            .GetRequiredService<ICriteriaService>()
            .PublishAsync(data.Criterion.Slug, data.Criterion.Version, Token);
        var content = scope.GetRequiredService<IInterviewContentService>();
        var item = await content.GetAsync(data.Item.Slug, Token);
        await content.PublishAsync(item.Slug, new(item.Version, item.SourceVersion), Token);
        var db = scope.GetRequiredService<HiringDbContext>();
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        SetValue(
            Entry(db, "InterviewContentRevisionRow").Entity,
            "Text",
            item.Draft!.Content.Text with
            {
                Prompt = "Published text edit",
            }
        );
        await Assert.ThrowsAsync<InvalidOperationException>(() => SaveAsync(db, asynchronous));
    }

    [Fact]
    public async Task HiringCollections_RepeatedLevelReplacement_PreservesOrderChangesAndRemovals()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var db = scope.GetRequiredService<HiringDbContext>();
        var criterion = data.Criterion;
        RubricLevelDraft[][] changes =
        [
            [
                new("expert", "Expert updated", "New evidence"),
                new("basic", "Basic", "Basic evidence"),
                new("strong", "Strong", "Strong evidence"),
            ],
            [
                new("strong", "Strong updated", "More evidence"),
                new("expert", "Expert final", "Final evidence"),
            ],
        ];
        foreach (var levels in changes)
        {
            criterion = await criteria.SaveDraftAsync(
                criterion.Slug,
                new(
                    criterion.Draft!.Content with
                    {
                        Levels = levels,
                    },
                    criterion.Draft.Context,
                    criterion.Version
                ),
                Token
            );
            db.ChangeTracker.Clear();
            criterion = await criteria.GetAsync(criterion.Slug, Token);
            Assert.Equal(levels, criterion.Draft!.Content.Levels);
        }
    }

    [Fact]
    public async Task HiringCollections_RepeatedGuidanceReplacement_PreservesNestedChangesAndRemovals()
    {
        var data = await new InterviewContentTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var content = scope.GetRequiredService<IInterviewContentService>();
        var db = scope.GetRequiredService<HiringDbContext>();
        var item = data.Item;
        InterviewLevelGuidance[][] changes =
        [
            [
                new("strong", "Updated evidence", "First probe"),
                new("basic", "New evidence", "Second probe"),
            ],
            [new("basic", "Final evidence", "Final probe")],
        ];
        foreach (var guidance in changes)
        {
            var reference = Assert.Single(item.Draft!.Content.Criteria) with
            {
                LevelGuidance = guidance,
            };
            item = await content.SaveDraftAsync(
                item.Slug,
                new(
                    item.Draft.Content with
                    {
                        Criteria = [reference],
                    },
                    item.Draft.Context,
                    item.Version
                ),
                Token
            );
            db.ChangeTracker.Clear();
            item = await content.GetAsync(item.Slug, Token);
            Assert.Equal(guidance, Assert.Single(item.Draft!.Content.Criteria).LevelGuidance);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringCollections_PublishedLevelReplacement_IsRejected(bool asynchronous)
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        await scope
            .GetRequiredService<ICriteriaService>()
            .PublishAsync(data.Criterion.Slug, data.Criterion.Version, Token);
        var db = scope.GetRequiredService<HiringDbContext>();
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        ReplaceRubricLevels(Entry(db, "CriterionRevisionRow"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => SaveAsync(db, asynchronous));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringCollections_ForeignLevelReplacement_IsRejected(bool asynchronous)
    {
        var data = await PrepareAsync();
        object revision;
        await using (var source = fixture.Services(data.Owner, data.Organization))
        {
            var sourceDb = source.GetRequiredService<HiringDbContext>();
            var type = sourceDb
                .Model.GetEntityTypes()
                .Single(x => x.ClrType.Name == "CriterionRevisionRow")
                .ClrType;
            revision = (
                await sourceDb.FindAsync(type, [data.Organization, data.Criterion.Id, 1], Token)
            )!;
        }

        var other = await new HiringCriteriaTests(fixture).Organization();
        await using var target = fixture.Services(other.Owner, other.Organization);
        var db = target.GetRequiredService<HiringDbContext>();
        db.Attach(revision);
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        ReplaceRubricLevels(db.Entry(revision));
        await Assert.ThrowsAsync<TenantOwnershipException>(() => SaveAsync(db, asynchronous));
    }

    [Fact]
    public async Task SessionTimeSlice_ForeignTenantQuery_ReturnsNoRows()
    {
        var data = await StartSessionClockAsync();
        await using (var source = fixture.Services(data.Owner, data.Organization))
            Assert.Equal(
                1,
                await CountTimeSlicesAsync(source.GetRequiredService<HiringDbContext>())
            );

        var other = await new HiringCriteriaTests(fixture).Organization();
        await using var target = fixture.Services(other.Owner, other.Organization);
        Assert.Equal(0, await CountTimeSlicesAsync(target.GetRequiredService<HiringDbContext>()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SessionTimeSlice_ForeignAttachedChange_IsRejected(bool asynchronous)
    {
        var data = await StartSessionClockAsync();
        object slice;
        await using (var source = fixture.Services(data.Owner, data.Organization))
        {
            var sourceDb = source.GetRequiredService<HiringDbContext>();
            var id = await sourceDb
                .Database.SqlQuery<Guid>(
                    $"""SELECT "Id" AS "Value" FROM hiring.interview_time_slices WHERE "OrganizationId" = {data.Organization}"""
                )
                .SingleAsync(Token);
            slice = (
                await sourceDb.FindAsync(TimeSliceType(sourceDb), [data.Organization, id], Token)
            )!;
        }

        var other = await new HiringCriteriaTests(fixture).Organization();
        await using var target = fixture.Services(other.Owner, other.Organization);
        var db = target.GetRequiredService<HiringDbContext>();
        db.Attach(slice);
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        SetValue(slice, "SectionKey", "foreign");
        await Assert.ThrowsAsync<TenantOwnershipException>(() => SaveAsync(db, asynchronous));
    }

    /// <summary>Starts a prepared interview's clock so its organization owns one time slice.</summary>
    private async Task<(Guid Owner, Guid Organization)> StartSessionClockAsync()
    {
        var workspace = await new InterviewSessionTests(fixture).PrepareAsync();
        var data = workspace.Data;
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var session = await scope
            .GetRequiredService<IInterviewSessions>()
            .StartAsync(data.CaseSlug, InterviewSessionTests.Request(workspace), Token);
        await scope
            .GetRequiredService<IInterviewSessionConduct>()
            .ChangeClockAsync(
                session.Slug,
                new(session.Version, InterviewClockAction.Start, "intro", null),
                Token
            );
        return (data.Owner, data.Organization);
    }

    private static Type TimeSliceType(HiringDbContext db) =>
        db.Model.GetEntityTypes().Single(x => x.ClrType.Name == "SessionTimeSlice").ClrType;

    private static Task<int> CountTimeSlicesAsync(HiringDbContext db) =>
        (Task<int>)
            typeof(HiringPersistenceTests)
                .GetMethod(nameof(CountAsync), BindingFlags.NonPublic | BindingFlags.Static)!
                .MakeGenericMethod(TimeSliceType(db))
                .Invoke(null, [db])!;

    private static Task<int> CountAsync<T>(HiringDbContext db)
        where T : class => db.Set<T>().CountAsync(Token);

    private static void ReplaceRubricLevels(EntityEntry revision)
    {
        var field = revision.Metadata.FindNavigation("Levels")!.FieldInfo!;
        var replacement = (IList)Activator.CreateInstance(field.FieldType)!;
        foreach (var level in revision.Collection("Levels").CurrentValue!.Cast<object>())
        {
            var copy = Activator.CreateInstance(level.GetType(), nonPublic: true)!;
            foreach (var property in level.GetType().GetProperties())
                property.SetValue(copy, property.GetValue(level));
            SetValue(copy, "Label", "Replacement edit");
            replacement.Add(copy);
        }

        field.SetValue(revision.Entity, replacement);
    }

    private static async Task LoadTrackedOpeningAsync(
        HiringDbContext db,
        Guid organizationId,
        string slug
    )
    {
        // Persistence guards need tracked entities; DTO reads deliberately do not enroll them.
        var type = db.Model.GetEntityTypes().Single(x => x.ClrType.Name == "Opening").ClrType;
        var id = await db
            .Database.SqlQuery<Guid>(
                $"""SELECT "Id" AS "Value" FROM hiring.openings WHERE "OrganizationId" = {organizationId} AND "Slug" = {slug}"""
            )
            .SingleAsync(Token);
        Assert.NotNull(await db.FindAsync(type, [organizationId, id], Token));
    }

    private static EntityEntry Entry(HiringDbContext db, string name) =>
        db.ChangeTracker.Entries().First(x => x.Metadata.ClrType.Name == name);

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

    private static void SetValue(object value, string property, object content) =>
        value.GetType().GetProperty(property)!.SetValue(value, content);

    private static async Task SaveAsync(HiringDbContext db, bool asynchronous)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(Token);
        if (asynchronous)
            await db.SaveChangesAsync(Token);
        else
            db.SaveChanges();

        await transaction.CommitAsync(Token);
    }
}

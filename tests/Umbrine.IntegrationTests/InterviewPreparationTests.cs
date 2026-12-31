using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InterviewPreparationTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    internal sealed record Workspace(
        Guid Owner,
        Guid Organization,
        string CaseSlug,
        string OpeningSlug,
        string CriterionSlug,
        Guid PersonId,
        InterviewContentDetail Item
    );

    internal async Task<Workspace> PrepareAsync()
    {
        var data = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        foreach (
            var permission in new[]
            {
                InterviewerPermissions.Maintain,
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
            }
        )
            await scope
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(data.Owner, new(permission, true, 0), Token);
        var criterionSlug = data.Opening.Source.Criteria[0].CriterionSlug;
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var criterion = await criteria.GetAsync(criterionSlug, Token);
        await criteria.PublishAsync(criterionSlug, criterion.Version, Token);
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Prepared interviewer", null), Token);
        person = await people.ApplyAsync(person.Slug, person.Version, Token);
        person = await people.LinkAccountAsync(person.Slug, new(data.Owner, person.Version), Token);
        var interviewers = scope.GetRequiredService<IInterviewersService>();
        var registration = await interviewers.RegisterAsync(new(person.Id), Token);
        var rubric = await interviewers.GetQualificationSourceAsync(criterionSlug, 1, Token);
        await interviewers.SaveExpertiseAsync(
            person.Slug,
            new(
                registration.Version,
                true,
                [
                    new(
                        criterionSlug,
                        1,
                        rubric.Revision.Content.Levels[^1].Key,
                        rubric.RubricFingerprint
                    ),
                ],
                [".NET"],
                ""
            ),
            Token
        );
        await interviewers.SavePoolAsync(data.Opening.Slug, new(0, [person.Id]), Token);
        var blueprints = scope.GetRequiredService<IOpeningBlueprintService>();
        var blueprint = await blueprints.GetAsync(data.Opening.Slug, Token);
        await blueprints.SaveAsync(
            data.Opening.Slug,
            new(
                new(
                    "Interview",
                    "",
                    30,
                    [
                        new("intro", "Introduction", "Meet", "PM", 5, []),
                        new(
                            "tech",
                            "Technical",
                            "Verify evidence",
                            "Technical interviewer",
                            25,
                            [criterionSlug]
                        ),
                    ]
                ),
                "",
                blueprint.Version,
                blueprint.SourceVersion
            ),
            Token
        );
        var content = scope.GetRequiredService<IInterviewContentService>();
        var item = await content.CreateAsync(InterviewContentKind.Question, Token);
        item = await content.SaveDraftAsync(
            item.Slug,
            new(
                new(
                    InterviewContentKind.Question,
                    new(
                        "Explain retries",
                        "How would you make an operation idempotent?",
                        "Idempotency",
                        "Concrete evidence",
                        "Duplicates",
                        "Failures"
                    )
                    {
                        EstimatedMinutes = 9,
                        TechnologyContext = ".NET",
                    },
                    [new(criterionSlug, 1, [])]
                ),
                "",
                item.Version
            ),
            Token
        );
        item = await content.PublishAsync(item.Slug, new(item.Version, item.SourceVersion), Token);
        return new(
            data.Owner,
            data.Organization,
            data.Case.Slug,
            data.Opening.Slug,
            criterionSlug,
            person.Id,
            item
        );
    }

    private static SaveInterviewPreparation Selection(
        Workspace data,
        InterviewPreparationDetail record
    ) =>
        new(
            [
                new("intro", [data.PersonId], []),
                new("tech", [data.PersonId], [new(data.Item.Slug, 1, data.PersonId)]),
            ],
            record.Version,
            record.SourceVersion
        );

    [Fact]
    public async Task InterviewPreparation_SaveAndRead_RetainsPublishedSelectionAndAttributedAudit()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewPreparationService>();
        var initial = await service.GetAsync(data.CaseSlug, Token);
        var options = await service.ListMaterialsAsync(
            data.CaseSlug,
            "tech",
            data.PersonId,
            new(),
            "Explain",
            Token
        );
        Assert.Contains(options.Items, x => x.Slug == data.Item.Slug);
        var saved = await service.SaveAsync(data.CaseSlug, Selection(data, initial), Token);
        Assert.False(saved.IsSourceChanged);
        saved = await service.SaveAsync(
            data.CaseSlug,
            Selection(data, saved) with
            {
                Sections =
                [
                    new("intro", [], []),
                    new("tech", [data.PersonId], [new(data.Item.Slug, 1, data.PersonId)]),
                ],
            },
            Token
        );
        Assert.Equal(2, saved.Version);
        Assert.Equal(9, saved.Analysis[1].SelectedKnownMinutes);
        Assert.Contains("available-shortfall", saved.Analysis[1].WarningCodes);
        Assert.DoesNotContain("available-shortfall", saved.Analysis[0].WarningCodes);
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var restored = await fresh
            .GetRequiredService<IInterviewPreparationService>()
            .GetAsync(data.CaseSlug, Token);
        Assert.Equal(data.Item.Slug, Assert.Single(restored.Sections[1].Selection.Materials).Slug);
        Assert.False(restored.IsSourceChanged);
        var history = await fresh
            .GetRequiredService<IConsiderationsService>()
            .GetHistoryAsync(data.CaseSlug, new(), Token);
        Assert.Contains(history.Items, x => x.Action == "consideration.interview-prepared");
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.SaveAsync(data.CaseSlug, Selection(data, initial), Token)
        );
    }

    [Theory]
    [InlineData(InterviewContentPermissions.Maintain, InterviewContentPermissions.View)]
    [InlineData(InterviewerPermissions.Maintain, InterviewerPermissions.View)]
    public async Task ConsiderationHistory_ViewerWithoutPreparationAccess_WithholdsOnlyPreparationDetails(
        string revokedPermission,
        string restoringPermission
    )
    {
        var data = await PrepareAsync();
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var service = scope.GetRequiredService<IInterviewPreparationService>();
            var initial = await service.GetAsync(data.CaseSlug, Token);
            await service.SaveAsync(data.CaseSlug, Selection(data, initial), Token);
        }

        var authorized = await ReadCaseHistoryAsync(data);
        var prepared = Assert.Single(authorized.Items, x =>
            x.Action == "consideration.interview-prepared"
        );
        var snapshot = Assert.NotNull(prepared.Details).GetRawText();
        Assert.Contains("Prepared interviewer", snapshot, StringComparison.Ordinal);
        Assert.Contains(data.Item.Slug, snapshot, StringComparison.Ordinal);
        Assert.Contains(authorized.Items, x => x.Action == "consideration.created");

        await using (var scope = fixture.Services(data.Owner, data.Organization))
            await scope
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(data.Owner, new(revokedPermission, false, 1), Token);

        await using (var scope = fixture.Services(data.Owner, data.Organization))
            await Assert.ThrowsAsync<AccessDeniedException>(() =>
                scope
                    .GetRequiredService<IInterviewPreparationService>()
                    .GetAsync(data.CaseSlug, Token)
            );

        var restricted = await ReadCaseHistoryAsync(data);
        Assert.Equal(authorized.TotalCount, restricted.TotalCount);
        var withheld = Assert.Single(restricted.Items, x =>
            x.Action == "consideration.interview-prepared"
        );
        Assert.Equal(prepared.Id, withheld.Id);
        Assert.Equal(prepared.OccurredAt, withheld.OccurredAt);
        Assert.Equal(prepared.ActorId, withheld.ActorId);
        Assert.Null(withheld.Details);
        foreach (var entry in authorized.Items.Where(x => x.Id != prepared.Id))
        {
            var ordinary = Assert.Single(restricted.Items, x => x.Id == entry.Id);
            Assert.Equal(
                Assert.NotNull(entry.Details).GetRawText(),
                Assert.NotNull(ordinary.Details).GetRawText()
            );
        }

        // Viewing authority, not maintenance, is what restores the historical detail.
        await using (var scope = fixture.Services(data.Owner, data.Organization))
            await scope
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(data.Owner, new(restoringPermission, true, 0), Token);

        var restored = await ReadCaseHistoryAsync(data);
        Assert.Equal(
            snapshot,
            Assert
                .NotNull(Assert.Single(restored.Items, x => x.Id == prepared.Id).Details)
                .GetRawText()
        );
    }

    private async Task<PagedResult<CandidateHistoryEntry>> ReadCaseHistoryAsync(Workspace data)
    {
        await using var scope = fixture.Services(data.Owner, data.Organization);
        return await scope
            .GetRequiredService<IConsiderationsService>()
            .GetHistoryAsync(data.CaseSlug, new(), Token);
    }

    [Fact]
    public async Task InterviewPreparation_ChangedSource_RejectsStaleWriteAndRetainsSnapshot()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewPreparationService>();
        var initial = await service.GetAsync(data.CaseSlug, Token);
        var saved = await service.SaveAsync(data.CaseSlug, Selection(data, initial), Token);
        var blueprints = scope.GetRequiredService<IOpeningBlueprintService>();
        var blueprint = await blueprints.GetAsync(data.OpeningSlug, Token);
        await blueprints.SaveAsync(
            data.OpeningSlug,
            new(
                blueprint.Content with
                {
                    Name = "Changed interview",
                },
                "",
                blueprint.Version,
                blueprint.SourceVersion
            ),
            Token
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.SaveAsync(data.CaseSlug, Selection(data, saved), Token)
        );
        var changed = await service.GetAsync(data.CaseSlug, Token);
        Assert.True(changed.IsSourceChanged);
        Assert.Equal("Interview", changed.Name);
        Assert.Equal("Changed interview", changed.Blueprint.Content.Name);
        blueprint = await blueprints.GetAsync(data.OpeningSlug, Token);
        await blueprints.SaveAsync(
            data.OpeningSlug,
            new(
                blueprint.Content with
                {
                    Sections = blueprint.Content.Sections.Take(1).ToArray(),
                },
                "",
                blueprint.Version,
                blueprint.SourceVersion
            ),
            Token
        );
        changed = await service.GetAsync(data.CaseSlug, Token);
        await service.SaveAsync(
            data.CaseSlug,
            new([new("intro", [data.PersonId], [])], changed.Version, changed.SourceVersion),
            Token
        );
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var adopted = await fresh
            .GetRequiredService<IInterviewPreparationService>()
            .GetAsync(data.CaseSlug, Token);
        Assert.False(adopted.IsSourceChanged);
        Assert.Single(adopted.Sections);
        Assert.Empty(adopted.SelectedMaterials);
    }

    [Fact]
    public async Task InterviewPreparation_PersonalExclusion_RemovesOnlyEligibleOptionWithoutLeakingReason()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewPreparationService>();
        var initial = await service.GetAsync(data.CaseSlug, Token);
        await scope
            .GetRequiredService<IInterviewContentExclusions>()
            .ExcludeAsync(data.Item.Slug, new(data.Item.Version, "Private reason"), Token);
        var options = await service.ListMaterialsAsync(
            data.CaseSlug,
            "tech",
            data.PersonId,
            new(),
            null,
            Token
        );
        Assert.DoesNotContain(options.Items, x => x.Slug == data.Item.Slug);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.SaveAsync(data.CaseSlug, Selection(data, initial), Token)
        );
        var current = await service.GetAsync(data.CaseSlug, Token);
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            service.SaveAsync(data.CaseSlug, Selection(data, current), Token)
        );
        Assert.DoesNotContain(
            "Private reason",
            System.Text.Json.JsonSerializer.Serialize(current),
            StringComparison.Ordinal
        );
    }

    [Fact]
    public async Task InterviewPreparation_ForeignOrArchivedCase_RefusesReadOrWrite()
    {
        var data = await PrepareAsync();
        var other = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var outsider = fixture.Services(other.Owner, other.Organization);
        await Assert.ThrowsAsync<ConsiderationNotFoundException>(() =>
            outsider
                .GetRequiredService<IInterviewPreparationService>()
                .GetAsync(data.CaseSlug, Token)
        );
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewPreparationService>();
        var initial = await service.GetAsync(data.CaseSlug, Token);
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var record = await cases.GetAsync(data.CaseSlug, Token);
        await cases.SetArchivedAsync(record.Slug, new(true, record.Version), Token);
        var current = await service.GetAsync(data.CaseSlug, Token);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.SaveAsync(data.CaseSlug, Selection(data, current), Token)
        );
        Assert.Equal(0, initial.Version);
    }

    [Fact]
    public async Task InterviewPreparation_ArchivedMaterial_RetainsSnapshotButCannotBeIntroducedElsewhere()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewPreparationService>();
        var initial = await service.GetAsync(data.CaseSlug, Token);
        await service.SaveAsync(data.CaseSlug, Selection(data, initial), Token);
        var removal = await scope
            .GetRequiredService<IInterviewContentService>()
            .RemoveAsync(data.Item.Slug, data.Item.Version, Token);
        Assert.Equal(InterviewContentRemovalKind.Archived, removal.Kind);
        var current = await service.GetAsync(data.CaseSlug, Token);
        Assert.True(current.IsSourceChanged);
        Assert.Equal(data.Item.Slug, Assert.Single(current.SelectedMaterials).Slug);
        Assert.Contains("material-unavailable", current.Analysis[1].WarningCodes);
        current = await service.SaveAsync(data.CaseSlug, Selection(data, current), Token);
        Assert.False(current.IsSourceChanged);
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            service.SaveAsync(
                data.CaseSlug,
                Selection(data, current) with
                {
                    Sections =
                    [
                        new("intro", [data.PersonId], [new(data.Item.Slug, 1, data.PersonId)]),
                        new("tech", [data.PersonId], []),
                    ],
                },
                Token
            )
        );
        var cleared = await service.SaveAsync(
            data.CaseSlug,
            Selection(data, current) with
            {
                Sections = [new("intro", [data.PersonId], []), new("tech", [data.PersonId], [])],
            },
            Token
        );
        Assert.Empty(cleared.SelectedMaterials);
    }
}

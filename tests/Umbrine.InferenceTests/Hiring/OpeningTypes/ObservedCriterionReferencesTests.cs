using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.Criteria.Authoring.Tools;
using Umbrine.Hiring.OpeningTypes.Authoring;
using Umbrine.Inference;
using Umbrine.InferenceTests.Hiring.Criteria;

namespace Umbrine.InferenceTests.Hiring.OpeningTypes;

public sealed class ObservedCriterionReferencesTests
{
    private static readonly CriterionCatalogueEntry Source = new(
        "http",
        4,
        false,
        new(1, CriterionExamples.Draft, "", true),
        1
    );

    private static OpeningTypeProposal Proposal(
        CriterionSuggestionAction action = CriterionSuggestionAction.Reuse
    ) =>
        new(
            "Backend",
            "HTTP scope.",
            [
                new(
                    "http",
                    action,
                    "HTTP APIs",
                    "Matching assessment scope.",
                    "http",
                    1,
                    4,
                    action == CriterionSuggestionAction.Revise ? CriterionExamples.Draft : null
                ),
            ]
        );

    [Fact]
    public void ObservedReferences_UnobservedOrChangedVersion_RejectsReference()
    {
        var references = new ObservedCriterionReferences([]);
        Assert.Throws<InferenceException>(() =>
            references.ValidateObservedReferences((Proposal()).Criteria)
        );
        references.Record(Source with { Version = 3 });
        Assert.Throws<InferenceException>(() =>
            references.ValidateObservedReferences((Proposal()).Criteria)
        );
    }

    [Theory]
    [InlineData(true, true, 1)]
    [InlineData(false, false, 1)]
    [InlineData(false, true, 2)]
    public void ObservedReferences_UnavailableRevisionForReconciliation_RejectsProposal(
        bool hasDraft,
        bool published,
        int latestPublished
    )
    {
        var references = new ObservedCriterionReferences([]);
        references.Record(
            Source with
            {
                HasDraft = hasDraft,
                LatestPublishedRevision = latestPublished,
                Revision = Source.Revision with { IsPublished = published },
            }
        );
        Assert.Throws<InferenceException>(() =>
            references.ValidateObservedReferences(
                (Proposal(CriterionSuggestionAction.Revise)).Criteria
            )
        );
    }

    [Fact]
    public void ObservedReferences_RestoredObservation_AdmitsExactReuseAndReconciliation()
    {
        var original = new ObservedCriterionReferences([]);
        original.Record(Source);
        var restored = new ObservedCriterionReferences(original.Entries);
        restored.ValidateObservedReferences((Proposal()).Criteria);
        restored.ValidateObservedReferences((Proposal(CriterionSuggestionAction.Revise)).Criteria);
        var changedScale = CriterionExamples.Draft with
        {
            Levels = CriterionExamples.Draft.Levels.Reverse().ToArray(),
        };
        var proposal = Proposal(CriterionSuggestionAction.Revise);
        Assert.Throws<InferenceException>(() =>
            restored.ValidateObservedReferences(
                (
                    proposal with
                    {
                        Criteria = [proposal.Criteria[0] with { Content = changedScale }],
                    }
                ).Criteria
            )
        );
    }

    [Theory]
    [InlineData(CriterionChangeIntent.Reconcile)]
    public void ObservedReferences_PendingEditIntent_AdmitsUnchangedDraftAndRejectsPublishedHandoff(
        CriterionChangeIntent intent
    )
    {
        var proposal = Proposal();
        proposal = proposal with
        {
            Criteria = [proposal.Criteria[0] with { ChangeIntent = intent }],
        };
        var published = new ObservedCriterionReferences([]);
        published.Record(Source);
        Assert.Throws<InferenceException>(() =>
            published.ValidateObservedReferences((proposal).Criteria)
        );

        var pending = new ObservedCriterionReferences([]);
        pending.Record(
            Source with
            {
                HasDraft = true,
                Revision = Source.Revision with { IsPublished = false },
            }
        );
        pending.ValidateObservedReferences((proposal).Criteria);
        Assert.Null(proposal.Criteria[0].Content);
    }

    [Theory]
    [InlineData(CriterionChangeIntent.Extend, false, true)]
    [InlineData(CriterionChangeIntent.Reconcile, false, false)]
    [InlineData(null, false, false)]
    [InlineData(CriterionChangeIntent.Extend, true, false)]
    public void ObservedReferences_PendingDraftRevision_OnlyAdmitsObservedExtension(
        CriterionChangeIntent? intent,
        bool publishedSource,
        bool admitted
    )
    {
        var references = new ObservedCriterionReferences([]);
        references.Record(
            Source with
            {
                HasDraft = true,
                Revision = Source.Revision with { IsPublished = publishedSource },
            }
        );
        var proposal = Proposal(CriterionSuggestionAction.Revise);
        proposal = proposal with
        {
            Criteria = [proposal.Criteria[0] with { ChangeIntent = intent }],
        };
        if (admitted)
            references.ValidateObservedReferences((proposal).Criteria);
        else
            Assert.Throws<InferenceException>(() =>
                references.ValidateObservedReferences((proposal).Criteria)
            );
    }

    [Fact]
    public async Task CriterionTool_ReadCurrentDraft_RedactsNotesAndRecordsExactObservation()
    {
        var references = new ObservedCriterionReferences([]);
        var tools = new CriterionCatalogueTools(new CatalogueQueries(), references).CreateTools();
        var read = Assert.IsAssignableFrom<AIFunction>(
            tools.Single(x => x.Name == "ReadCriterion")
        );
        var result = await read.InvokeAsync(
            new AIFunctionArguments { ["slug"] = "http", ["revision"] = 0 },
            TestContext.Current.CancellationToken
        );
        var observed = Assert
            .IsType<JsonElement>(result)
            .Deserialize<CriterionCatalogueEntry>(JsonSerializerOptions.Web);
        Assert.NotNull(observed);
        Assert.Equal(2, observed.Revision.Number);
        Assert.Equal("", observed.Revision.Context);
        Assert.DoesNotContain(
            "Private notes",
            System.Text.Json.JsonSerializer.Serialize(references.Entries),
            StringComparison.Ordinal
        );
        references.ValidateObservedReferences(
            (
                new OpeningTypeProposal(
                    "Backend",
                    "Scope.",
                    [
                        new(
                            "http",
                            CriterionSuggestionAction.Reuse,
                            "HTTP APIs",
                            "Current draft.",
                            "http",
                            2,
                            4,
                            null
                        ),
                    ]
                )
            ).Criteria
        );
    }

    private sealed class CatalogueQueries : ICriteriaService
    {
        public Task<CriterionDetail> GetAsync(string slug, CancellationToken cancellationToken) =>
            Task.FromResult(
                new CriterionDetail(
                    Guid.NewGuid(),
                    slug,
                    4,
                    new(2, CriterionExamples.Draft, "Private notes", false),
                    Source.Revision,
                    []
                )
            );

        public Task<CriterionRevision> GetRevisionAsync(
            string slug,
            int number,
            CancellationToken cancellationToken
        ) =>
            Task.FromResult(
                new CriterionRevision(number, CriterionExamples.Draft, "Private notes", false)
            );

        public Task<PagedResult<CriterionSummary>> ListAsync(
            PageRequest page,
            string? search,
            string? state,
            string? sort,
            bool descending,
            CancellationToken cancellationToken
        ) => throw new NotSupportedException();

        public Task<CriterionDetail> CreateAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<CriterionDetail> SaveDraftAsync(
            string slug,
            SaveCriterionDraft request,
            CancellationToken cancellationToken
        ) => throw new NotSupportedException();

        public Task<CriterionDetail> PublishAsync(
            string slug,
            long expectedVersion,
            CancellationToken cancellationToken
        ) => throw new NotSupportedException();

        public Task<CriterionDetail> ReviseAsync(
            string slug,
            long expectedVersion,
            CancellationToken cancellationToken
        ) => throw new NotSupportedException();

        public Task<PagedResult<CriterionHistoryEntry>> GetHistoryAsync(
            string slug,
            PageRequest page,
            CancellationToken cancellationToken
        ) => throw new NotSupportedException();
    }
}

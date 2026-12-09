using System.Text.Json;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Inference;

namespace Umbrine.Hiring.Criteria.Authoring;

/// <summary>A planner's coverage decision, without any generated rubric content.</summary>
/// <remarks>DraftingInstruction requests a new specialist turn. Null retains a matching previous
/// draft, or links an observed revision for Reuse. Source material is supplied by the workflow,
/// never reconstructed from this instruction.</remarks>
internal sealed record CriterionSelection(
    string Key,
    CriterionSuggestionAction Action,
    string CriterionName,
    string Reason,
    string? CriterionSlug,
    int? Revision,
    long? ExpectedVersion,
    string? DraftingInstruction,
    CriterionChangeIntent? ChangeIntent = null
)
{
    internal CriterionSuggestion ToSuggestion(CriterionDraft? content) =>
        new(
            Key,
            Action,
            content?.Name ?? CriterionName,
            Reason,
            CriterionSlug,
            Revision,
            ExpectedVersion,
            content,
            ChangeIntent
        );
}

/// <summary>Prepares typed tasks and combines their exact results with coverage decisions.</summary>
/// <remarks>These pure operations share matching admission across the Opening and Opening type
/// graphs. Authorized observations supply existing content; only the specialist authors rubrics.</remarks>
internal static class CriterionTaskPreparation
{
    /// <summary>
    /// Builds the specialist's source notes as structured JSON, so the author's description and
    /// background notes are distinct properties rather than a labelled string.
    /// </summary>
    internal static string Source(string description, string backgroundNotes) =>
        JsonSerializer.Serialize(new { description, backgroundNotes }, CriterionDraftAgent.Json);

    /// <summary>Prepares one specialist task for each selection that asks for new drafting.</summary>
    /// <remarks><paramref name="feedback"/> is the human instruction, passed verbatim. The planner's
    /// instruction only travels as <see cref="CriterionDraftInput.PlannerGuidance"/>. More tasks than
    /// <paramref name="maximumDrafts"/> is invalid planner output. It fails here, before the batch
    /// starts, so an oversized plan makes no specialist call.</remarks>
    internal static CriterionDraftBatch Prepare(
        IReadOnlyList<CriterionSelection> selections,
        IReadOnlyList<CriterionSuggestion> previous,
        string source,
        string feedback,
        IReadOnlyList<RatingScaleLevel> scale,
        ObservedCriterionReferences references,
        int maximumDrafts = CriterionDraftBatchSteps.MaximumDrafts
    )
    {
        CriterionSuggestionRules.ValidateDecisions(
            selections.Select(x => x.ToSuggestion(null)).ToArray()
        );
        references.ValidateObservedSelections(selections.Select(x => x.ToSuggestion(null)));
        var round = Guid.NewGuid().ToString("N");
        var tasks = new List<CriterionDraftTask>();
        foreach (var selection in selections)
        {
            if (selection.Action == CriterionSuggestionAction.Reuse)
            {
                if (selection.DraftingInstruction is not null)
                    throw new InferenceException(InferenceFailure.InvalidOutput);
                continue;
            }

            var retained = FindPrevious(selection, previous);
            if (selection.DraftingInstruction is null)
            {
                if (retained is null)
                    throw new InferenceException(InferenceFailure.InvalidOutput);
                continue;
            }

            if (
                string.IsNullOrWhiteSpace(selection.DraftingInstruction)
                || selection.DraftingInstruction.Length > 8000
            )
                throw new InferenceException(InferenceFailure.InvalidOutput);
            var current = retained
                ?? (
                    selection.Action == CriterionSuggestionAction.Revise
                        ? references
                            .GetObservedRevision(
                                selection.CriterionSlug!,
                                selection.Revision!.Value
                            )
                            .Content
                        : null
                );
            if (tasks.Count >= maximumDrafts)
                throw new InferenceException(InferenceFailure.InvalidOutput);

            var taskScale = current
                ?.Levels.Select(x => new RatingScaleLevel(x.Key, x.Label))
                .ToArray()
                ?? scale;
            tasks.Add(
                new(
                    selection.Key,
                    $"{round}/{selection.Key}",
                    new(
                        source,
                        current,
                        feedback,
                        taskScale,
                        PlannerGuidance: $"Work only on criterion '{selection.CriterionName}'. {selection.DraftingInstruction}"
                    )
                )
            );
        }

        return new(tasks.ToArray());
    }

    internal static CriterionSuggestion Complete(
        CriterionSelection selection,
        IReadOnlyList<CriterionSuggestion> previous,
        CriterionDraftBatchResult batch
    )
    {
        if (selection.Action == CriterionSuggestionAction.Reuse)
            return selection.ToSuggestion(null);

        var result = batch.Results.SingleOrDefault(x => x.Key == selection.Key)?.Content;
        var content = result
            ?? (selection.DraftingInstruction is null ? FindPrevious(selection, previous) : null)
            ?? throw new InferenceException(InferenceFailure.InvalidOutput);
        return selection.ToSuggestion(content);
    }

    private static CriterionDraft? FindPrevious(
        CriterionSelection selection,
        IReadOnlyList<CriterionSuggestion> previous
    ) =>
        previous
            .SingleOrDefault(x =>
                x.Key == selection.Key
                && x.Action == selection.Action
                && x.CriterionName == selection.CriterionName
                && x.CriterionSlug == selection.CriterionSlug
                && x.Revision == selection.Revision
                && x.ExpectedVersion == selection.ExpectedVersion
                && x.ChangeIntent == selection.ChangeIntent
            )
            ?.Content;
}

using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Interviews.Reports;

namespace Umbrine.Hiring.Interviews.Reports;

internal static class InterviewReportRules
{
    internal static void Validate(
        InterviewReportContent content,
        string impressionComment,
        InterviewReportSources sources,
        IReadOnlyList<InterviewCriterion> criteria,
        InterviewOverallRating? overallRating = null
    )
    {
        if (
            (overallRating is not null && !Enum.IsDefined(overallRating.Value))
            || content is null
            || content.Summary is null
            || content.Summary.Length > 16000
            || impressionComment is null
            || impressionComment.Length > 8000
            || sources is null
            || sources.TranscriptText is null
            || sources.TranscriptText.Length > 128000
            || sources.EvidenceIds is null
            || sources.EvidenceIds.Count > 500
            || sources.EvidenceIds.Distinct().Count() != sources.EvidenceIds.Count
            || content.Findings is null
            || content.Findings.Count > 200
            || content.Findings.Any(x => x is null)
            || content.Findings.Select(x => x.CriterionSlug).Distinct().Count()
                != content.Findings.Count
        )
            throw new HiringValidationException("hiring.report.invalid");
        foreach (var finding in content.Findings)
        {
            var criterion = criteria.SingleOrDefault(x => x.Slug == finding.CriterionSlug);
            if (
                criterion is null
                || (
                    finding.LevelKey is not null
                    && !criterion.Content.Levels.Any(x => x.Key == finding.LevelKey)
                )
                || finding.Evidence is null
                || finding.Evidence.Length > 16000
                || finding.Comment is null
                || finding.Comment.Length > 16000
                || finding.RequirementGap?.Length > 8000
                || finding.SourceKeys is null
                || finding.SourceKeys.Any(key => string.IsNullOrWhiteSpace(key) || key.Length > 100)
                || finding.SourceKeys.Count > 502
                || finding.SourceKeys.Distinct().Count() != finding.SourceKeys.Count
            )
                throw new HiringValidationException("hiring.report.invalid");
        }
    }

    internal static void ValidateCompletion(InterviewReportDetail draft)
    {
        Validate(
            draft.Content,
            draft.ImpressionComment,
            draft.Sources,
            draft.Interview.Criteria,
            draft.OverallRating
        );
        if (
            draft.OverallRating is null
            || string.IsNullOrWhiteSpace(draft.Content.Summary)
            || draft.Content.Findings.Count != draft.Interview.Criteria.Count
            || draft.Content.Findings.Any(finding =>
                finding.LevelKey is not null
                && string.IsNullOrWhiteSpace(finding.Evidence)
                && string.IsNullOrWhiteSpace(finding.Comment)
            )
        )
            throw new HiringValidationException("hiring.report.incomplete");
        var sources = SelectSources(draft.Sources, draft.Notes)
            .Select(source => source.Key)
            .ToHashSet(StringComparer.Ordinal);
        if (
            draft.Sources.EvidenceIds.Any(id => !draft.Notes.Evidence.Any(note => note.Id == id))
            || draft.Content.Findings.Any(finding =>
                finding.SourceKeys.Any(key => !sources.Contains(key))
            )
        )
            throw new HiringValidationException("hiring.report.missing-sources");
    }

    internal static void ValidateProposal(
        InterviewReportContent content,
        InterviewReportDraftInput input
    )
    {
        Validate(content, "", new(false, [], ""), input.Criteria);
        var keys = input.Sources.Select(x => x.Key).ToHashSet(StringComparer.Ordinal);
        if (
            content.Findings.Count != input.Criteria.Count
            || content.Findings.Any(x =>
                x.SourceKeys.Any(key => !keys.Contains(key))
                || (!string.IsNullOrWhiteSpace(x.RequirementGap) && x.SourceKeys.Count == 0)
                || (
                    x.LevelKey is not null
                    && (string.IsNullOrWhiteSpace(x.Evidence) || x.SourceKeys.Count == 0)
                )
            )
        )
            throw new HiringValidationException("hiring.report.invalid");
    }

    /// <summary>Builds and validates a saved and pending baseline for a layout-only turn.</summary>
    /// <remarks>Requires a version-checked pending proposal and saved content with current sources.
    /// Throws a validation error when the two versions need author reconciliation.</remarks>
    internal static InterviewReportContent CreateLayoutBaseline(InterviewReportDraftInput input)
    {
        var previous =
            input.PreviousProposal ?? throw new HiringValidationException("hiring.report.invalid");
        var saved = input.CurrentDraft;
        // When Summary is in scope, the model receives both versions and must retain their
        // substance. Only findings-only turns restore a Summary verbatim from the baseline.
        var summary =
            input.LayoutScope == InterviewReportRefinementScope.FindingsLayout
                ? MergeLayoutText(saved.Summary, previous.Summary)
                : previous.Summary;
        var savedFindings = saved.Findings.ToDictionary(x => x.CriterionSlug);
        var findings = previous
            .Findings.Select(x =>
                savedFindings.TryGetValue(x.CriterionSlug, out var manual)
                    ? MergeLayoutFinding(manual, x)
                    : x
            )
            .ToArray();
        var baseline = new InterviewReportContent(summary, findings);
        try
        {
            ValidateProposal(baseline, input);
        }
        catch (HiringValidationException)
        {
            // A valid manual draft can still lack the evidence needed for a proposal.
            throw new HiringValidationException("hiring.report.layout-conflict");
        }

        return baseline;
    }

    /// <summary>Protects the baseline of a layout-only turn before it becomes a pending proposal.</summary>
    /// <remarks>The merged result must pass ordinary proposal validation before review.</remarks>
    internal static InterviewReportContent ProtectLayoutRefinement(
        InterviewReportContent proposal,
        InterviewReportDraftInput input
    )
    {
        var baseline = CreateLayoutBaseline(input);
        if (input.LayoutScope == InterviewReportRefinementScope.SummaryLayout)
            return baseline with { Summary = proposal.Summary };

        ValidateProposal(proposal, input);
        var proposedFindings = proposal.Findings.ToDictionary(x => x.CriterionSlug);
        var findings = new List<InterviewReportFinding>(baseline.Findings.Count);
        foreach (var original in baseline.Findings)
        {
            var edited = proposedFindings[original.CriterionSlug];
            if (
                original.LevelKey != edited.LevelKey
                || !original.SourceKeys.SequenceEqual(edited.SourceKeys)
                || string.IsNullOrWhiteSpace(original.Evidence)
                    != string.IsNullOrWhiteSpace(edited.Evidence)
                || string.IsNullOrWhiteSpace(original.Comment)
                    != string.IsNullOrWhiteSpace(edited.Comment)
                || string.IsNullOrWhiteSpace(original.RequirementGap)
                    != string.IsNullOrWhiteSpace(edited.RequirementGap)
            )
                throw new HiringValidationException("hiring.report.invalid");

            findings.Add(edited);
        }

        var summary =
            input.LayoutScope == InterviewReportRefinementScope.FindingsLayout
                ? baseline.Summary
                : proposal.Summary;
        return new(summary, findings);
    }

    private static InterviewReportFinding MergeLayoutFinding(
        InterviewReportFinding saved,
        InterviewReportFinding pending
    )
    {
        var savedHasSourceContent = HasSourceContent(saved);
        var pendingHasSourceContent = HasSourceContent(pending);
        if (
            !savedHasSourceContent
            && saved.LevelKey is null
            && string.IsNullOrWhiteSpace(saved.Comment)
        )
            return pending;

        if (
            !pendingHasSourceContent
            && pending.LevelKey is null
            && string.IsNullOrWhiteSpace(pending.Comment)
        )
            return saved;

        // Any substantive finding has a judgment, even if its only content is a comment
        // explaining why the criterion was left unassessed.
        if (
            saved.LevelKey != pending.LevelKey
            || (
                savedHasSourceContent
                && pendingHasSourceContent
                && !saved.SourceKeys.SequenceEqual(pending.SourceKeys)
            )
        )
            throw new HiringValidationException("hiring.report.layout-conflict");

        return saved with
        {
            Evidence = MergeLayoutText(saved.Evidence, pending.Evidence),
            Comment = MergeLayoutText(saved.Comment, pending.Comment),
            RequirementGap = MergeOptionalLayoutText(saved.RequirementGap, pending.RequirementGap),
            SourceKeys = savedHasSourceContent ? saved.SourceKeys : pending.SourceKeys,
        };
    }

    private static bool HasSourceContent(InterviewReportFinding finding) =>
        finding.SourceKeys.Count > 0
        || !string.IsNullOrWhiteSpace(finding.Evidence)
        || !string.IsNullOrWhiteSpace(finding.RequirementGap);

    private static string MergeLayoutText(string saved, string pending) =>
        MergeOptionalLayoutText(saved, pending) ?? "";

    private static string? MergeOptionalLayoutText(string? saved, string? pending)
    {
        if (string.IsNullOrWhiteSpace(saved))
            return pending;

        if (string.IsNullOrWhiteSpace(pending) || saved == pending)
            return saved;

        // Do not infer that different nonblank text is semantically equivalent.
        throw new HiringValidationException("hiring.report.layout-conflict");
    }

    internal static InterviewReportSource[] SelectSources(
        InterviewReportSources selection,
        InterviewNotes notes
    ) =>
        (
            selection.IncludeGeneralNotes && !string.IsNullOrWhiteSpace(notes.GeneralNotes)
                ? new[]
                {
                    new InterviewReportSource(
                        "general-notes",
                        "My general notes",
                        notes.GeneralNotes
                    ),
                }
                : []
        )
            .Concat(
                notes
                    .Evidence.Where(x =>
                        selection.EvidenceIds.Contains(x.Id) && !string.IsNullOrWhiteSpace(x.Text)
                    )
                    .Select(x => new InterviewReportSource(
                        $"note:{x.Id:D}",
                        x.CriterionSlug ?? x.MaterialSlug ?? x.SectionKey ?? "My observation",
                        x.Text
                    ))
            )
            .Concat(
                !string.IsNullOrWhiteSpace(selection.TranscriptText)
                    ? [new("transcript", "My supplied transcript", selection.TranscriptText)]
                    : []
            )
            .ToArray();
}

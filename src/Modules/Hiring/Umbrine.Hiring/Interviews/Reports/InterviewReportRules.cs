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

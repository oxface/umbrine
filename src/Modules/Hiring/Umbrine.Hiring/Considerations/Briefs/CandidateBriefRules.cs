using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Openings;

namespace Umbrine.Hiring.Considerations.Briefs;

public static class CandidateBriefRules
{
    public static void Validate(CandidateBriefContent content)
    {
        if (
            content is null
            || content.Summary is null
            || content.Summary.Length > 32000
            || content.Findings is null
            || content.Findings.Count > 200
            || content.Findings.Any(x =>
                x is null
                || string.IsNullOrWhiteSpace(x.CriterionSlug)
                || x.CriterionSlug.Length > 100
                || x.Evidence is null
                || x.Evidence.Length > 16000
                || x.ToVerify is null
                || x.ToVerify.Length > 16000
                || x.SourceKeys is null
                || x.SourceKeys.Count > 3
                || x.SourceKeys.Any(k =>
                    k is not ("cv" or "screening-notes" or "candidate-background")
                )
                || x.SourceKeys.Distinct().Count() != x.SourceKeys.Count
                || x.Warnings is null
                || x.Warnings.Count > 40
                || x.Warnings.Any(w =>
                    w is null
                    || !Enum.IsDefined(w.Kind)
                    || w.Message is null
                    || w.Message.Length > 8000
                    || w.SourceKeys is null
                    || w.SourceKeys.Count > 3
                    || w.SourceKeys.Any(k =>
                        k is not ("cv" or "screening-notes" or "candidate-background")
                    )
                    || w.SourceKeys.Distinct().Count() != w.SourceKeys.Count
                )
            )
            || content.Findings.Select(x => x.CriterionSlug).Distinct().Count()
                != content.Findings.Count
        )
            throw new HiringValidationException("hiring.brief.invalid");
    }

    public static void ValidateReferences(
        CandidateBriefContent content,
        OpeningDetail opening,
        CandidateContext sources
    )
    {
        Validate(content);
        var included = OpeningAssessmentScope
            .IncludedCriteria(opening)
            .ToHashSet(StringComparer.Ordinal);
        if (
            content.Findings.Any(x =>
                !included.Contains(x.CriterionSlug)
                || x.SourceKeys.Concat(x.Warnings.SelectMany(w => w.SourceKeys))
                    .Any(k =>
                        string.IsNullOrWhiteSpace(
                            k switch
                            {
                                "cv" => sources.CvText,
                                "screening-notes" => sources.ScreeningNotes,
                                "candidate-background" => sources.BackgroundNotes,
                                _ => "",
                            }
                        )
                    )
            )
        )
            throw new HiringValidationException("hiring.brief.invalid");
    }

    public static void ValidateProposal(
        CandidateBriefContent content,
        OpeningDetail opening,
        CandidateContext sources
    )
    {
        ValidateReferences(content, opening, sources);
        if (
            content.Findings.Any(x =>
                !string.IsNullOrWhiteSpace(x.Evidence) && x.SourceKeys.Count == 0
                || x.Warnings.Any(w =>
                    string.IsNullOrWhiteSpace(w.Message)
                    || (
                        w.Kind == CandidateBriefWarningKind.ReportedMismatch
                        && w.SourceKeys.Count == 0
                    )
                    || (
                        w.Kind == CandidateBriefWarningKind.ConflictingSources
                        && w.SourceKeys.Count < 2
                    )
                )
                || x.Warnings.Select(w => (w.Kind, w.Message)).Distinct().Count()
                    != x.Warnings.Count
            )
        )
            throw new HiringValidationException("hiring.brief.invalid");
    }
}

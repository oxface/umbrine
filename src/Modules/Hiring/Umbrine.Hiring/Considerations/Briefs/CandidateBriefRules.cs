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
                || x.SourceKeys.Count > 2
                || x.SourceKeys.Any(k => k is not ("cv" or "screening-notes"))
                || x.SourceKeys.Distinct().Count() != x.SourceKeys.Count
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
                || x.SourceKeys.Any(k =>
                    string.IsNullOrWhiteSpace(k == "cv" ? sources.CvText : sources.ScreeningNotes)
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
            )
        )
            throw new HiringValidationException("hiring.brief.invalid");
    }
}

using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews;

namespace Umbrine.Hiring.Interviews;

internal static class InterviewEvidenceRules
{
    internal static void Validate(InterviewSession session, SaveInterviewNotes request)
    {
        if (
            request.GeneralNotes is null
            || request.GeneralNotes.Length > 128000
            || request.Evidence is null
            || request.Evidence.Count > 500
            || request.Evidence.Any(x => x is null)
            || request.Evidence.Select(x => x.Id).Distinct().Count() != request.Evidence.Count
        )
            throw new HiringValidationException("hiring.interview.notes-invalid");
        foreach (var evidence in request.Evidence)
        {
            var section = session.Sections.SingleOrDefault(x => x.Key == evidence.SectionKey);
            if (
                evidence.Id == Guid.Empty
                || evidence.Text is null
                || evidence.Text.Length > 32000
                || (evidence.SectionKey is not null && section is null)
                || (
                    evidence.CriterionSlug is not null
                    && !session.Criteria.Any(x => x.Slug == evidence.CriterionSlug)
                )
                || (
                    section is not null
                    && evidence.CriterionSlug is not null
                    && !section.CriterionSlugs.Contains(evidence.CriterionSlug)
                )
                || (
                    evidence.MaterialSlug is not null
                    && (
                        section is null
                        || !section.Materials.Any(x => x.Slug == evidence.MaterialSlug)
                    )
                )
            )
                throw new HiringValidationException("hiring.interview.notes-invalid");
        }
    }
}

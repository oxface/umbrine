using Umbrine.Hiring.Contracts.Interviewers;

namespace Umbrine.Hiring.Interviewers;

internal static class InterviewerProjections
{
    internal static IReadOnlyList<InterviewerQualification> ToQualifications(
        this InterviewerExpertise interviewer
    ) =>
        Array.AsReadOnly(
            interviewer
                .Qualifications.OrderBy(
                    qualification => qualification.CriterionSlug,
                    StringComparer.Ordinal
                )
                .Select(qualification => new InterviewerQualification(
                    qualification.CriterionSlug,
                    qualification.Revision,
                    qualification.MaximumLevelKey,
                    qualification.RubricFingerprint
                )
                {
                    TechnologyContext = qualification.TechnologyContext,
                })
                .ToArray()
        );
}

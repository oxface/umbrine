using System.Security.Cryptography;
using System.Text.Json;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Interviewers;

/// <summary>Compares explicit assessment qualifications with the exact rubric and Opening target.</summary>
internal static class InterviewerCoverage
{
    internal static string Fingerprint(CriterionDraft content) =>
        Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(content)));

    internal static IReadOnlyList<OpeningCriterionCoverage> Resolve(
        OpeningDraft draft,
        OpeningSource source,
        IReadOnlyList<OpeningInterviewerMember> members
    ) =>
        source
            .Criteria.Where(x =>
                draft.Requirements.All(r => r.CriterionSlug != x.CriterionSlug || !r.IsExcluded)
            )
            .Select(criterion =>
            {
                var requirement = draft.Requirements.SingleOrDefault(x =>
                    x.CriterionSlug == criterion.CriterionSlug
                );
                var target = requirement?.TargetLevelKey;
                var levels = criterion.Content.Levels.Select(x => x.Key).ToList();
                var fingerprint = Fingerprint(criterion.Content);
                var covered = new List<Guid>();
                var review = new List<Guid>();
                foreach (var member in members.Where(x => x.IsActive))
                {
                    var qualification = member
                        .Expertise.Criteria.SingleOrDefault(x =>
                            x.Qualification.CriterionSlug == criterion.CriterionSlug
                        )
                        ?.Qualification;
                    if (qualification is null)
                        continue;
                    var maximum = levels.IndexOf(qualification.MaximumLevelKey);
                    var required = target is null ? 0 : levels.IndexOf(target);
                    if (
                        qualification.Revision != criterion.Revision
                        || qualification.RubricFingerprint != fingerprint
                        || maximum < 0
                        || required < 0
                    )
                        review.Add(member.PersonId);
                    else if (maximum >= required)
                        covered.Add(member.PersonId);
                }

                return new OpeningCriterionCoverage(
                    criterion.CriterionSlug,
                    criterion.Revision,
                    criterion.Content.Name,
                    criterion.Content.Levels.SingleOrDefault(x => x.Key == target)?.Label ?? target,
                    requirement?.Priority,
                    covered,
                    review
                );
            })
            .ToArray();
}

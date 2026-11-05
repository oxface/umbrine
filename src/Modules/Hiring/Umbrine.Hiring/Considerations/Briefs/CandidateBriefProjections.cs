using Umbrine.Hiring.Contracts.Considerations.Briefs;

namespace Umbrine.Hiring.Considerations.Briefs;

internal static class CandidateBriefProjections
{
    internal static CandidateBriefContent ToBrief(this Consideration row) =>
        new(
            row.BriefSummary,
            row.Findings.OrderBy(x => x.Position)
                .Select(x => new CandidateBriefFinding(
                    x.CriterionSlug,
                    x.Evidence,
                    x.ToVerify,
                    x.SourceKeys.ToArray()
                ))
                .ToArray()
        );
}

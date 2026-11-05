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
                )
                {
                    Warnings = x
                        .Warnings.OrderBy(w => w.Position)
                        .Select(w => new CandidateBriefWarning(
                            w.Kind,
                            w.Message,
                            w.SourceKeys.ToArray()
                        ))
                        .ToArray(),
                })
                .ToArray()
        );
}

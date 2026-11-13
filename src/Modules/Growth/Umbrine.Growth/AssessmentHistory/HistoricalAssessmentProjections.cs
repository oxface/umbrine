using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.AssessmentHistory;

internal static class HistoricalAssessmentProjections
{
    internal static HistoricalAssessmentContent ToContent(this HistoricalAssessment row) =>
        new(
            row.Title,
            row.AsOf,
            row.PersonName,
            row.CurrentPosition,
            row.TargetPosition,
            row.Context,
            row.SourceName,
            row.SourceReference,
            row.SourceSha256,
            row.SourceText,
            row.Notes,
            row.Participants.OrderBy(x => x.Position)
                .Select(x => new HistoricalParticipant(x.Key, x.Name, x.Role))
                .ToArray(),
            row.Skills.OrderBy(x => x.Position)
                .Select(x => new HistoricalSkillResult(
                    x.Key,
                    x.SourceLocation,
                    x.Category,
                    x.SkillName,
                    x.RequiredLevel,
                    x.AssessedLevel,
                    x.RubricReference,
                    x.Narrative,
                    x.PreviousFindings,
                    x.NewEvidence,
                    x.RemainingGaps,
                    x.LevelOrder.ToArray(),
                    x.Contributions.OrderBy(c => c.Position)
                        .Select(c => new HistoricalSkillContribution(
                            c.ParticipantKey,
                            c.AssessedLevel,
                            c.Narrative
                        ))
                        .ToArray(),
                    x.Experience.OrderBy(c => c.Position)
                        .Select(c => new HistoricalExperienceClaim(
                            c.Key,
                            c.Xp,
                            c.Scope,
                            c.Evidence,
                            c.SourceLocation
                        ))
                        .ToArray()
                ))
                .ToArray(),
            row.Conclusions.OrderBy(x => x.Position)
                .Select(x => new HistoricalConclusion(
                    x.Key,
                    x.ParticipantKey,
                    x.Section,
                    x.Text,
                    x.SourceLocation
                ))
                .ToArray(),
            row.ReportedSummaries.OrderBy(x => x.Position)
                .Select(x => new HistoricalReportedSummary(
                    x.Category,
                    x.Exceeds,
                    x.Meets,
                    x.Below,
                    x.Unassessed
                ))
                .ToArray()
        );

    internal static HistoricalAssessmentDetail ToDetail(this HistoricalAssessment row)
    {
        var content = row.ToContent();
        return new(
            row.Slug,
            row.Version,
            row.State,
            row.RecordedAt,
            content,
            content.Skills.Select(x => new HistoricalSkillComparison(x.Key, Compare(x))).ToArray()
        );
    }

    private static HistoricalGradeComparison Compare(HistoricalSkillResult skill)
    {
        if (skill.AssessedLevel is null)
            return HistoricalGradeComparison.Unassessed;
        if (string.IsNullOrWhiteSpace(skill.RequiredLevel))
            return HistoricalGradeComparison.Unknown;
        if (
            string.Equals(
                skill.RequiredLevel.Trim(),
                skill.AssessedLevel.Trim(),
                StringComparison.OrdinalIgnoreCase
            )
        )
            return HistoricalGradeComparison.Meets;
        var levels = skill.LevelOrder.Select(x => x.Trim()).ToArray();
        var required = Array.FindIndex(
            levels,
            x => string.Equals(x, skill.RequiredLevel.Trim(), StringComparison.OrdinalIgnoreCase)
        );
        var assessed = Array.FindIndex(
            levels,
            x => string.Equals(x, skill.AssessedLevel.Trim(), StringComparison.OrdinalIgnoreCase)
        );
        if (required < 0 || assessed < 0)
            return HistoricalGradeComparison.Unknown;
        return assessed > required
            ? HistoricalGradeComparison.Exceeds
            : HistoricalGradeComparison.Below;
    }
}

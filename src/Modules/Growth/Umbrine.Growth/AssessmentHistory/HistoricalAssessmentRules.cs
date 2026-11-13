using System.Text.Json;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.AssessmentHistory;

internal static class HistoricalAssessmentRules
{
    internal static void Validate(
        HistoricalAssessmentContent content,
        DateOnly today,
        bool complete
    )
    {
        if (
            content.Title.Length > 200
            || content.PersonName.Length > 200
            || content.CurrentPosition.Length > 200
            || content.TargetPosition.Length > 200
            || content.Context.Length > 16000
            || content.SourceName.Length > 300
            || content.SourceReference.Length > 2000
            || content.SourceText.Length > 1000000
            || content.Notes.Length > 16000
            || content.AsOf > today
            || (
                content.SourceSha256.Length != 0
                && (
                    content.SourceSha256.Length != 64
                    || content.SourceSha256.Any(c => !char.IsAsciiHexDigit(c))
                )
            )
            || content.Participants is null
            || content.Participants.Count > 100
            || content.Participants.Any(x =>
                x is null || !Key(x.Key) || x.Name.Length > 200 || x.Role.Length > 200
            )
            || content.Participants.Select(x => x.Key).Distinct(StringComparer.Ordinal).Count()
                != content.Participants.Count
            || content.Skills is null
            || content.Skills.Count > 500
            || content.Skills.Select(x => x?.Key).Distinct(StringComparer.Ordinal).Count()
                != content.Skills.Count
            || content.Conclusions is null
            || content.Conclusions.Count > 200
            || content.Conclusions.Select(x => x?.Key).Distinct(StringComparer.Ordinal).Count()
                != content.Conclusions.Count
            || content.ReportedSummaries is null
            || content.ReportedSummaries.Count > 100
            || content.ReportedSummaries.Any(x =>
                x is null
                || x.Category.Length > 200
                || x.Exceeds < 0
                || x.Meets < 0
                || x.Below < 0
                || x.Unassessed < 0
            )
            || JsonSerializer.Serialize(content).Length > 2000000
        )
            Invalid();

        var participants = content
            .Participants.Select(x => x.Key)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var skill in content.Skills)
        {
            if (
                skill is null
                || !Key(skill.Key)
                || skill.SourceLocation.Length > 300
                || skill.Category.Length > 200
                || skill.SkillName.Length > 200
                || skill.RequiredLevel.Length > 100
                || !Grade(skill.AssessedLevel)
                || skill.RubricReference.Length > 2000
                || skill.Narrative.Length > 64000
                || skill.PreviousFindings.Length > 64000
                || skill.NewEvidence.Length > 64000
                || skill.RemainingGaps.Length > 16000
                || skill.LevelOrder is null
                || skill.LevelOrder.Count > 30
                || skill.LevelOrder.Any(x => !Key(x))
                || skill
                    .LevelOrder.Select(x => x.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count() != skill.LevelOrder.Count
                || skill.Contributions is null
                || skill.Contributions.Count > 100
                || skill.Contributions.Any(x =>
                    x is null
                    || !participants.Contains(x.ParticipantKey)
                    || !Grade(x.AssessedLevel)
                    || x.Narrative.Length > 64000
                )
                || skill
                    .Contributions.Select(x => x.ParticipantKey)
                    .Distinct(StringComparer.Ordinal)
                    .Count() != skill.Contributions.Count
                || skill.Experience is null
                || skill.Experience.Count > 100
                || skill.Experience.Any(x =>
                    x is null
                    || !Key(x.Key)
                    || x.Xp is < 0 or > 1000000
                    || (x.Xp.HasValue && decimal.Round(x.Xp.Value, 4) != x.Xp.Value)
                    || x.Scope.Length > 16000
                    || x.Evidence.Length > 64000
                    || x.SourceLocation.Length > 300
                )
                || skill.Experience.Select(x => x.Key).Distinct(StringComparer.Ordinal).Count()
                    != skill.Experience.Count
            )
                Invalid();
        }

        if (
            content.Conclusions.Any(x =>
                x is null
                || !Key(x.Key)
                || (x.ParticipantKey is not null && !participants.Contains(x.ParticipantKey))
                || x.Section.Length > 200
                || x.Text.Length > 64000
                || x.SourceLocation.Length > 300
            )
        )
            Invalid();

        if (
            complete
            && (
                string.IsNullOrWhiteSpace(content.Title)
                || string.IsNullOrWhiteSpace(content.SourceName)
                || content.Participants.Any(x => string.IsNullOrWhiteSpace(x.Name))
                || content.Skills.Any(x => string.IsNullOrWhiteSpace(x.SkillName))
                || content.Conclusions.Any(x => string.IsNullOrWhiteSpace(x.Section))
            )
        )
            throw new GrowthValidationException("growth.assessment.incomplete");
    }

    private static bool Key(string value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 100;

    private static bool Grade(string? value) =>
        value is null || (!string.IsNullOrWhiteSpace(value) && value.Length <= 100);

    [System.Diagnostics.CodeAnalysis.DoesNotReturn]
    private static void Invalid() =>
        throw new GrowthValidationException("growth.assessment.invalid");
}

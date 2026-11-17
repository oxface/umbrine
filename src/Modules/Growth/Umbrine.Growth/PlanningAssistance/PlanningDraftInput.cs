using System.Security.Cryptography;
using System.Text.Json;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.ObjectiveAssistance;

namespace Umbrine.Growth.PlanningAssistance;

public sealed record PlanningObjective(
    string Slug,
    long Version,
    RoadmapObjectiveState State,
    string Title,
    IReadOnlyList<ObjectiveRequirement> Requirements
);

public sealed record PlanningDraftInput(
    GrowthDraftTarget Target,
    string Instruction,
    DateOnly Today,
    RoadmapDetail? Roadmap,
    SkillDetail? Skill,
    TargetProfileRevision? TargetProfile,
    IReadOnlyList<ObjectiveAssistanceSkill> Skills,
    IReadOnlyList<ObjectiveCoverageRequirement> SelectedRequirements,
    IReadOnlyList<PlanningObjective> ExistingObjectives,
    IReadOnlyList<ConfirmedSkillLevel> Standing,
    IReadOnlyList<HistoricalAssessmentDetail> AssessmentHistory
)
{
    internal long TargetVersion => Roadmap?.Version ?? Skill!.Version;

    internal string SourceKey() =>
        Convert.ToHexStringLower(
            SHA256.HashData(
                JsonSerializer.SerializeToUtf8Bytes(
                    this with
                    {
                        Instruction = "",
                    },
                    JsonSerializerOptions.Web
                )
            )
        );
}

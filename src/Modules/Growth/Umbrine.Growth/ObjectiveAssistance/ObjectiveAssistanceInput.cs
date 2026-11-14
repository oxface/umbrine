using System.Security.Cryptography;
using System.Text.Json;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.ObjectiveAssistance;

public sealed record ObjectiveAssistanceSkill(string Slug, SkillRevision Revision);

/// <summary>Growth-admitted sources for one private turn. Supplied content and references confer no authority.</summary>
public sealed record ObjectiveAssistanceInput(
    ObjectiveAssistanceKind Kind,
    string Instruction,
    long ObjectiveVersion,
    long DraftVersion,
    long ReviewVersion,
    long AssignmentVersion,
    ObjectiveCoverageSource Source,
    RoadmapPlan? Planning,
    TargetProfileRevision? Target,
    IReadOnlyList<ObjectiveAssistanceSkill> Skills,
    IReadOnlyList<ObjectiveCoverageRequirement> Requirements,
    IReadOnlyList<ObjectiveFinding> EarlierFindings
)
{
    internal string SourceKey() =>
        Convert.ToHexStringLower(
            SHA256.HashData(
                JsonSerializer.SerializeToUtf8Bytes(
                    this with
                    {
                        Instruction = "",
                        ReviewVersion = 0,
                        AssignmentVersion =
                            Kind == ObjectiveAssistanceKind.SubmittedClaim ? AssignmentVersion : 0,
                    },
                    JsonSerializerOptions.Web
                )
            )
        );
}

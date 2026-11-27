using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.PlanningAssistance;

namespace Umbrine.Server.Testing;

// Only the explicitly selected deterministic development/test client uses these fixtures.
public static class PlanningDraftFixtureResponses
{
    public static bool IsPlanning(IEnumerable<ChatMessage> messages)
    {
        var text = messages.LastOrDefault(x => x.Role == ChatRole.User)?.Text;
        return text?.Contains("\"assessmentHistory\"", StringComparison.Ordinal) == true
            && text.Contains("\"existingObjectives\"", StringComparison.Ordinal)
            && text.Contains("\"target\"", StringComparison.Ordinal);
    }

    public static ChatResponse Respond(
        IEnumerable<ChatMessage> messages,
        Func<GrowthPlanningProposal, GrowthPlanningProposal>? transform = null
    )
    {
        var input = JsonSerializer.Deserialize<PlanningDraftInput>(
            messages.Last(x => x.Role == ChatRole.User).Text,
            JsonSerializerOptions.Web
        )!;
        if (input.Target.Kind == GrowthDraftKind.JobProfile)
            return ProfileResponse(input, transform);

        if (input.Target.Kind == GrowthDraftKind.SkillTags)
            return SkillTagsResponse(input, transform);

        GrowthPlanningProposal proposal;
        if (input.Target.Kind == GrowthDraftKind.Skill)
            proposal = new(
                [],
                [],
                input.Skill!.Draft!.Content with
                {
                    Description =
                        input.Skill.Draft.Content.Description
                        + " Observable development expectations.",
                },
                []
            );
        else if (input.Target.Kind == GrowthDraftKind.Objectives)
            proposal = new(
                [],
                input
                    .SelectedRequirements.Take(2)
                    .Select(
                        (requirement, index) =>
                            new RoadmapObjectiveDraft(
                                "Practice " + (index + 1),
                                "Plan and perform a practical exercise.",
                                "Retain reproducible output and explain decisions.",
                                input.Roadmap!.Content.EndsOn,
                                [requirement.Reference!],
                                []
                            )
                    )
                    .ToArray(),
                null,
                ["Confirm that this work fits the period."]
            );
        else if (
            input.Standing.FirstOrDefault(x => !x.IsWithdrawn && x.LevelKey != null) is { } standing
        )
            proposal = new(
                [
                    new(
                        new(
                            standing.SkillSlug,
                            standing.Revision,
                            standing.LevelKey!,
                            DateOnly.FromDateTime(standing.ConfirmedAt.UtcDateTime),
                            "Approved performance review",
                            "Provisional planning copy"
                        ),
                        ["standing:" + standing.SkillSlug]
                    ),
                ],
                [],
                null,
                []
            );
        else if (
            input.Instruction.Contains("Previous assessment", StringComparison.OrdinalIgnoreCase)
        )
        {
            var skill = input.Skills[0];
            proposal = new(
                [
                    new(
                        new(
                            skill.Slug,
                            skill.Revision.Number,
                            skill.Revision.Content.Levels[0].Key,
                            input.Today.AddDays(-1),
                            "User-supplied previous assessment",
                            "Check the original assessment and date."
                        ),
                        ["instruction"]
                    ),
                ],
                [],
                null,
                []
            );
        }
        else
            proposal = new(
                [],
                [],
                null,
                ["What level and date did the previous assessment actually record?"]
            );
        return Response(transform?.Invoke(proposal) ?? proposal);
    }

    private static ChatResponse ProfileResponse(
        PlanningDraftInput input,
        Func<GrowthPlanningProposal, GrowthPlanningProposal>? transform
    )
    {
        var context = input.Profile!;
        var content = context.Draft!;
        var selected = context.AvailableLevels.FirstOrDefault(option =>
            input.Instruction.Contains(option.SkillName, StringComparison.OrdinalIgnoreCase)
            && input.Instruction.Contains(option.LevelLabel, StringComparison.OrdinalIgnoreCase)
        );
        if (
            selected is not null
            && !content.Requirements.Any(item => item.SkillSlug == selected.SkillSlug)
        )
            content = content with
            {
                Requirements =
                [
                    .. content.Requirements,
                    new(selected.SkillSlug, selected.Revision, selected.LevelKey),
                ],
            };

        var proposed = new GrowthPlanningProposal(
            [],
            [],
            null,
            selected is null ? ["Which published skill and level should be required?"] : []
        )
        {
            Profile = content with { Description = input.Instruction },
        };
        var result = transform?.Invoke(proposed) ?? proposed;
        return Response(new { Content = result.Profile, result.Questions });
    }

    private static ChatResponse SkillTagsResponse(
        PlanningDraftInput input,
        Func<GrowthPlanningProposal, GrowthPlanningProposal>? transform
    )
    {
        var skill = (input.Skill!.Draft ?? input.Skill.Published)!.Content;
        var proposal = new GrowthPlanningProposal([], [], null, [])
        {
            Tags = input
                .AvailableTags!.Where(tag =>
                    skill.Description.Contains(tag.Name, StringComparison.OrdinalIgnoreCase)
                    || input.Instruction.Contains(tag.Name, StringComparison.OrdinalIgnoreCase)
                )
                .Select(tag => new SuggestedSkillTag(
                    tag.Id,
                    tag.Name,
                    tag.Group,
                    $"The material covers {tag.Name}."
                ))
                .ToArray(),
        };
        var result = transform?.Invoke(proposal) ?? proposal;
        return Response(
            new
            {
                Suggestions = result.Tags?.Select(tag => new { TagId = tag.Id, tag.Reason }),
                result.Questions,
            }
        );
    }

    private static ChatResponse Response<T>(T proposal) =>
        new(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(proposal, JsonSerializerOptions.Web)
            )
        )
        {
            FinishReason = ChatFinishReason.Stop,
            ModelId = "e2e-fixture",
        };
}

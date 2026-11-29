using Umbrine.Growth.Contracts;
using Umbrine.Growth.ObjectiveAssistance;

namespace Umbrine.InferenceTests.Growth;

internal static class ObjectiveAssistanceExamples
{
    internal static ObjectiveAssistanceInput Input =>
        new(
            ObjectiveAssistanceKind.Completion,
            "Check my work",
            0,
            1,
            1,
            1,
            new(
                Guid.Parse("11111111-1111-1111-1111-111111111111"),
                null,
                new("Title", "Practical exercise", "Reproducible output", null, []),
                "Read theory only",
                [new("note", new(2026, 11, 1), "No practical exercise", [])]
            ),
            null,
            null,
            [],
            [new("practical", "Hands-on exercise", null)],
            []
        );
    internal static ObjectiveAssistanceProposal Proposal =>
        new(
            null,
            "Read theory. Practical exercise remains incomplete.",
            [
                new(
                    "practical",
                    CoverageOutcome.Gap,
                    "No practical work is supplied.",
                    ["claim"],
                    ["Can you demonstrate the exercise?"]
                ),
            ]
        );
}

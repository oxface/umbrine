using System.Text.Json;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.InferenceEvals.Hiring;

// Synthetic lower levels plus the founder's detailed Expert example from manual acceptance.
internal static class RubricSourceExamples
{
    internal static CriterionDraft Architecture { get; } =
        new(
            "Software architecture",
            "Design software systems and explain architectural choices.",
            [
                new(
                    "none",
                    "None",
                    "Has not yet explained the structure of a software system or the role of its components."
                ),
                new(
                    "basic",
                    "Basic",
                    "Explains components, interfaces and a simple layered design with guidance."
                ),
                new(
                    "good",
                    "Good",
                    "Independently designs a service, explains its dependencies and documents architectural trade-offs."
                ),
                new(
                    "strong",
                    "Strong",
                    "Designs systems across service boundaries, compares styles against requirements and reviews team designs."
                ),
                new(
                    "expert",
                    "Expert",
                    "Architect level in designing software systems. Can design entire solution architecture from requirements to implementation guidance. Experience with multiple architectural styles and knows when to apply each. Conducts architecture reviews across organization. Creates architectural blueprints and roadmaps. Influences technical direction at company level. Recognized design expert — consulted on critical decisions. Has designed successful large-scale systems. Speaks/writes about software architecture."
                ),
            ]
        );

    internal static CriterionDraft Summarized =>
        Architecture with
        {
            Levels = Architecture
                .Levels.Select(level =>
                    level.Key == "expert"
                        ? level with
                        {
                            Description =
                                "Designs end-to-end solution architectures, reviews designs across teams, and guides architectural direction.",
                        }
                        : level
                )
                .ToArray(),
        };

    internal static string Notes =>
        JsonSerializer.Serialize(Architecture, JsonSerializerOptions.Web);

    internal static string ExpertNotes =>
        "5 BARS = Expert: "
        + Architecture.Levels.Single(level => level.Key == "expert").Description;
}

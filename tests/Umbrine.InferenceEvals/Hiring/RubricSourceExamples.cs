using System.Text.Json;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.InferenceEvals.Hiring;

// Synthetic rubric with an intentionally detailed Expert level for preservation checks.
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
                    "Leads the design of a large system from discovery to operational handover. Compares modular, event-driven and data-oriented designs using explicit reliability and delivery constraints. Runs reviews across teams and records the trade-offs in decision notes, interface contracts and migration plans. Defines rollout measures, fallback conditions and ownership for shared dependencies. Revisits decisions after production incidents, coaches other designers and explains the resulting lessons to engineering and product teams."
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

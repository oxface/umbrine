using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.InferenceTests.Hiring.Criteria;

internal static class CriterionExamples
{
    public static CriterionDraft Draft =>
        new(
            "HTTP API design",
            "Design HTTP APIs with clear contracts.",
            [
                new("none", "None", "Cannot yet explain HTTP API contracts."),
                new("basic", "Basic", "Designs a simple endpoint with guidance."),
                new(
                    "good",
                    "Good",
                    "Independently designs consistent contracts and error handling."
                ),
                new("strong", "Strong", "Justifies compatibility and reliability trade-offs."),
                new("expert", "Expert", "Defines and evolves API standards across systems."),
            ]
        );
}

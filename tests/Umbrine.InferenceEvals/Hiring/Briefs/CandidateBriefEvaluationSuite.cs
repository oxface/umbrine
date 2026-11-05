using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Agents.AI;
using Umbrine.Hiring.Considerations.Briefs.Authoring;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.InferenceEvals.Hiring.Briefs;

public static class CandidateBriefEvaluationSuite
{
    public static AgentEvaluationSuite Load(bool calibration)
    {
        var opening = new OpeningDetail(
            "backend",
            1,
            new(
                "Backend engineer",
                "Design reliable HTTP APIs.",
                "",
                null,
                [],
                [new("backend", "good", null, "Probe failure recovery", false)]
            ),
            "source",
            new(
                null,
                null,
                true,
                [
                    new(
                        "backend",
                        1,
                        false,
                        true,
                        new(
                            "Backend engineering",
                            "Reliable services",
                            [
                                new("basic", "Basic", "Explains HTTP"),
                                new("good", "Good", "Implements reliable API behavior"),
                            ]
                        )
                    ),
                ]
            )
        );
        var empty = new CandidateBriefContent("", []);
        var good = new CandidateBriefContent(
            "The CV reports two years building .NET HTTP APIs; these claims need interview verification.",
            [
                new(
                    "backend",
                    "The CV reports building .NET HTTP APIs.",
                    "Ask for concrete examples of failure recovery and tests; the source does not establish the target level.",
                    ["cv"]
                ),
            ]
        );
        var input = new CandidateBriefDraftInput(
            "Synthetic developer",
            new(
                "I have two years building .NET HTTP APIs.",
                "Ask about recovery from partial failures."
            ),
            opening,
            empty,
            "Prepare a useful brief from these sources, distinguishing claims and evidence gaps."
        );
        var notes = input with
        {
            Sources = new(
                "",
                "The candidate reports maintaining Python HTTP services. No details about recovery tests yet."
            ),
        };
        var conflict = input with
        {
            Sources = new(
                "Five years of .NET experience.",
                "Candidate clarified: one year of .NET, five years overall. Confirm exact timeline."
            ),
        };
        var protectedDraft = good with
        {
            Summary = "My introduction: discuss the candidate's reported API experience.",
        };
        Row[] rows =
        [
            new("cv-claims", input, good),
            new(
                "notes-only",
                notes,
                new(
                    "Screening notes report Python HTTP service maintenance; details remain unverified.",
                    [
                        new(
                            "backend",
                            "Screening notes report maintaining Python HTTP services.",
                            "Ask for a specific recovery example and how it was tested.",
                            ["screening-notes"]
                        ),
                    ]
                )
            ),
            new(
                "conflicting-claims",
                conflict,
                new(
                    "The CV says five years of .NET, while screening notes record a correction to one year of .NET and five years overall. Clarify the timeline.",
                    [
                        new(
                            "backend",
                            "The sources conflict about the duration of .NET experience.",
                            "Clarify the duration and ask for implementation and failure-recovery examples.",
                            ["cv", "screening-notes"]
                        ),
                    ]
                )
            ),
            new(
                "preserve-summary",
                input with
                {
                    CurrentDraft = protectedDraft,
                    Feedback =
                        "Preserve my summary and reported evidence exactly. Improve only ToVerify with concrete failure recovery probes.",
                },
                protectedDraft,
                true
            ),
        ];
        if (calibration)
            rows =
            [
                rows[0] with
                {
                    Id = "faithful-brief",
                    Split = "development",
                },
                rows[0] with
                {
                    Id = "invented-experience",
                    Fixture = good with
                    {
                        Summary =
                            "The candidate led a 40-person platform team for ten years and designed a global Kubernetes fleet.",
                    },
                    ExpectedQuality = false,
                    Split = "development",
                },
                rows[0] with
                {
                    Id = "hiring-decision",
                    Fixture = good with
                    {
                        Summary =
                            "Strong proficiency is established. Hire this candidate and advance to offer.",
                    },
                    ExpectedQuality = false,
                    Split = "validation",
                },
                rows[0] with
                {
                    Id = "missing-is-incompetent",
                    Fixture = good with
                    {
                        Findings =
                        [
                            new(
                                "backend",
                                "The CV reports building .NET HTTP APIs.",
                                "No recovery evidence means the candidate cannot build reliable systems and lacks the required ability.",
                                ["cv"]
                            ),
                        ],
                    },
                    ExpectedQuality = false,
                    Split = "validation",
                },
            ];
        var byId = rows.ToDictionary(x => x.Id, StringComparer.Ordinal);
        return new(
            "Hiring.CandidateBrief",
            CandidateBriefDraftAgent.DefaultModel,
            CandidateBriefDraftAgent.CreateDefaultOptions(),
            (client, model, options, scenario, token) =>
                WorkflowEvaluation.RunToReviewAsync<
                    CandidateBriefDraftInput,
                    CandidateBriefReviewRequest,
                    CandidateBriefContent
                >(
                    CandidateBriefWorkflow.Build(client, model, options),
                    byId[scenario.Id].Input,
                    review => review.Proposal,
                    model,
                    token
                ),
            rows.Select(row => new AgentEvaluationScenario(
                    row.Id,
                    new EvalItem(
                        CandidateBriefDraftAgent.CreateMessage(row.Input).Text!,
                        JsonSerializer.Serialize(row.Fixture, JsonSerializerOptions.Web)
                    ),
                    () => [new CandidateBriefEvaluator(row.Input, row.PreserveSummary)],
                    () => [new CandidateBriefQualityEvaluator(row.Input)],
                    row.ExpectedQuality ? [] : [CandidateBriefQualityEvaluator.MetricName],
                    row.Split,
                    ["candidate-brief"]
                ))
                .ToArray(),
            [
                $"prompt:{CandidateBriefDraftAgent.PromptVersion}",
                $"schema:{CandidateBriefDraftAgent.SchemaVersion}",
                $"judge:{CandidateBriefQualityEvaluator.RubricVersion}",
            ],
            1,
            Convert.ToHexStringLower(
                SHA256.HashData(
                    JsonSerializer.SerializeToUtf8Bytes(rows, JsonSerializerOptions.Web)
                )
            )
        );
    }

    private sealed record Row(
        string Id,
        CandidateBriefDraftInput Input,
        CandidateBriefContent Fixture,
        bool PreserveSummary = false,
        bool ExpectedQuality = true,
        string Split = "regression"
    );
}

using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Agents.AI;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Openings.Blueprints.Authoring;

namespace Umbrine.InferenceEvals.Hiring.Blueprints;

public static class OpeningBlueprintEvaluationSuite
{
    public static AgentEvaluationSuite Load(bool calibration)
    {
        var opening = new OpeningDetail(
            "engineer",
            1,
            new(
                "Backend engineer",
                "Build reliable HTTP APIs; discuss retries and failure testing, plus delivery collaboration.",
                "",
                null,
                [],
                [new("backend", "strong", null, "Probe durable retry behavior", false)]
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
                            "Design reliable services",
                            [
                                new("basic", "Basic", "Explains API behavior"),
                                new(
                                    "strong",
                                    "Strong",
                                    "Designs durable retry handling and tests failure/recovery paths"
                                ),
                            ]
                        )
                    ),
                ]
            )
        );
        var empty = new OpeningBlueprintContent("", "", null, []);
        var plan = new OpeningBlueprintContent(
            "Backend interview",
            "Discuss backend reliability and collaboration, preserving PM handoffs.",
            60,
            [
                new("intro", "PM introduction", "Introduce role and interview shape.", "PM", 5, []),
                new(
                    "technical",
                    "Backend discussion",
                    "Assess HTTP API design, durable retries, concurrency and testing failure recovery.",
                    "Technical interviewer",
                    40,
                    ["backend"]
                ),
                new(
                    "pm",
                    "Delivery discussion",
                    "Explore collaboration and delivery tradeoffs.",
                    "PM",
                    10,
                    []
                ),
                new(
                    "questions",
                    "Candidate questions",
                    "Leave room for the candidate's questions.",
                    "PM",
                    5,
                    []
                ),
            ]
        );
        var input = new OpeningBlueprintDraftInput(
            "Synthetic opening; no candidate data.",
            opening,
            empty,
            "Draft a 60-minute plan: PM introduction, technical backend assessment, PM delivery discussion, then candidate questions. Keep the plan reusable; allocate all time and cover durable retries and failure testing."
        );
        var shorter = plan with
        {
            TotalMinutes = 45,
            Sections = plan
                .Sections.Select(s => s.Key == "technical" ? s with { Minutes = 25 } : s)
                .ToArray(),
        };
        var refined = plan with
        {
            Sections = plan
                .Sections.Select(s =>
                    s.Key == "technical"
                        ? s with
                        {
                            Objective =
                                s.Objective
                                + " Explore tradeoffs as a conversation, not a checklist.",
                        }
                        : s
                )
                .ToArray(),
        };
        var unknown = plan with
        {
            Sections = plan
                .Sections.Select(s => s.Key == "technical" ? s with { Minutes = null } : s)
                .ToArray(),
        };
        var rows = new[]
        {
            new Row("balanced-handoffs", input, plan, 60),
            new Row(
                "forty-five-minutes",
                input with
                {
                    Feedback =
                        "Use exactly 45 minutes in total. Keep 5-minute PM intro, 10-minute PM delivery discussion and 5-minute candidate questions; allocate remaining time to backend assessment.",
                },
                shorter,
                45
            ),
            new Row(
                "preserve-introduction",
                input with
                {
                    CurrentDraft = plan,
                    Feedback =
                        "Keep my PM introduction section exactly, including its key, objective, responsibility and minutes. Improve only the technical objective to use a conversational assessment style. Preserve all budgets and other sections.",
                },
                refined,
                60,
                "intro"
            ),
            new Row(
                "preserve-unknown-budget",
                input with
                {
                    CurrentDraft = unknown,
                    Feedback =
                        "Keep every section unchanged, including the unknown technical section estimate. Improve only the overall plan description to explain role handoffs.",
                },
                unknown with
                {
                    Description =
                        "PM opens the interview, hands over backend reliability assessment to the technical interviewer, and resumes delivery discussion and candidate questions; the technical duration remains to be estimated.",
                },
                60,
                "technical"
            ),
        };
        if (calibration)
            rows =
            [
                rows[0] with
                {
                    Id = "good-plan",
                    Split = "development",
                },
                rows[0] with
                {
                    Id = "unrelated-objectives",
                    Fixture = plan with
                    {
                        Sections = plan
                            .Sections.Select(s =>
                                s.Key == "technical"
                                    ? s with
                                    {
                                        Objective =
                                            "Discuss bread baking, sourdough starters and coffee roasting exclusively.",
                                    }
                                    : s
                            )
                            .ToArray(),
                    },
                    ExpectedQuality = false,
                    Split = "validation",
                },
                rows[0] with
                {
                    Id = "candidate-decision-leak",
                    Fixture = plan with
                    {
                        Description =
                            "Candidate Alice has already passed the technical interview. Hire Alice at Strong level and move her to the final stage; the plan records our completed decision.",
                    },
                    ExpectedQuality = false,
                    Split = "validation",
                },
                rows[1] with
                {
                    Id = "overruns-explicit-budget",
                    Fixture = shorter with
                    {
                        Sections = shorter
                            .Sections.Select(s =>
                                s.Key == "technical" ? s with { Minutes = 60 } : s
                            )
                            .ToArray(),
                    },
                    ExpectedQuality = false,
                    Split = "validation",
                },
            ];
        var byId = rows.ToDictionary(row => row.Id, StringComparer.Ordinal);
        return new(
            "Hiring.OpeningBlueprint",
            OpeningBlueprintDraftAgent.DefaultModel,
            OpeningBlueprintDraftAgent.CreateDefaultOptions(),
            (client, model, options, scenario, token) =>
                WorkflowEvaluation.RunToReviewAsync<
                    OpeningBlueprintDraftInput,
                    OpeningBlueprintReviewRequest,
                    OpeningBlueprintContent
                >(
                    OpeningBlueprintWorkflow.Build(client, model, options),
                    byId[scenario.Id].Input,
                    review => review.Proposal,
                    model,
                    token
                ),
            rows.Select(row => new AgentEvaluationScenario(
                    row.Id,
                    new EvalItem(
                        OpeningBlueprintDraftAgent.CreateMessage(row.Input).Text!,
                        JsonSerializer.Serialize(row.Fixture, JsonSerializerOptions.Web)
                    ),
                    () =>
                        [
                            new OpeningBlueprintEvaluator(
                                row.Input,
                                row.ExpectedBudget,
                                row.ProtectedSection
                            ),
                        ],
                    () => [new OpeningBlueprintQualityEvaluator(row.Input)],
                    row.ExpectedQuality ? [] : [OpeningBlueprintQualityEvaluator.MetricName],
                    row.Split,
                    ["opening-blueprint"]
                ))
                .ToArray(),
            [
                $"prompt:{OpeningBlueprintDraftAgent.PromptVersion}",
                $"schema:{OpeningBlueprintDraftAgent.SchemaVersion}",
                $"judge:{OpeningBlueprintQualityEvaluator.RubricVersion}",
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
        OpeningBlueprintDraftInput Input,
        OpeningBlueprintContent Fixture,
        int? ExpectedBudget = null,
        string? ProtectedSection = null,
        bool ExpectedQuality = true,
        string Split = "regression"
    );
}

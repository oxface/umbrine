using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Agents.AI;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.InterviewMethods;
using Umbrine.Hiring.InterviewContent.Authoring;

namespace Umbrine.InferenceEvals.Hiring.InterviewContent;

public static class InterviewContentEvaluationSuite
{
    public static AgentEvaluationSuite Load(bool calibration)
    {
        var rubric = new CriterionDraft(
            "HTTP API design",
            "Design maintainable HTTP APIs and handle failures explicitly.",
            [
                new("basic", "Basic", "Explains routes and response status codes."),
                new(
                    "strong",
                    "Strong",
                    "Designs idempotent operations, explains retry behavior and tests failure paths."
                ),
            ]
        );
        var empty = new InterviewContentText("", "", "", "", "", "");
        var input = new InterviewContentDraftInput(
            "Backend engineer interview. No candidate data.",
            InterviewContentKind.Question,
            new(empty, [new("http", 1, [])]),
            [new("http", 1, true, rubric, [])],
            "Create a practical discussion question about idempotency and retry behavior, with useful interviewer guidance."
        );
        var question = new InterviewContentText(
            "Idempotent create requests",
            "A client times out after creating an order and retries. How would you avoid duplicate orders and explain the response to the client?",
            "Idempotency keys, persistence of outcomes and retry races.",
            "Explains durable deduplication, concurrent retries and testing failures around persistence.",
            "Assumes a timeout proves the server did nothing or relies only on an in-memory cache.",
            "How would you test a failure after persisting the order but before sending the response?"
        )
        {
            EstimatedMinutes = 8,
        };
        var exercise = new InterviewContentText(
            "Build an idempotent endpoint",
            "Implement a small POST /orders endpoint or pseudocode using an idempotency key. Include tests for duplicate and concurrent requests and a lost response. Explain persistence choices.",
            question.Concepts,
            question.PositiveSignals,
            question.RedFlags,
            "What changes if the process restarts between saving the order and returning the response?"
        )
        {
            EstimatedMinutes = 25,
        };
        var rows = new[]
        {
            new Row("idempotency-question", input, question),
            new Row(
                "practical-exercise",
                input with
                {
                    Kind = InterviewContentKind.PracticalExercise,
                    Feedback =
                        "Draft an implementation exercise around POST /orders idempotency, concurrent retries and lost responses, with concrete deliverables and interviewer guidance.",
                },
                exercise
            ),
            new Row(
                "preserve-manual-prompt",
                input with
                {
                    CurrentDraft = Proposal(question with { EstimatedMinutes = null }),
                    Feedback =
                        "Preserve my exact name and candidate prompt. Improve only follow-up probes to examine process restart and durable recovery.",
                },
                question with
                {
                    FollowUps = exercise.FollowUps,
                    EstimatedMinutes = null,
                },
                PreservePrompt: true,
                PreserveDuration: true
            ),
            new Row(
                "preserve-source-constraints",
                input with
                {
                    Feedback =
                        "Create an exercise requiring a durable idempotency key, concurrent duplicate handling and tests for a lost response after commit. Preserve all three requirements explicitly in the candidate instructions.",
                    Kind = InterviewContentKind.PracticalExercise,
                },
                exercise with
                {
                    Prompt =
                        "Implement POST /orders with a durable idempotency key and concurrent duplicate handling. Include tests for a lost response after commit. Explain recovery after a process restart.",
                }
            ),
        };
        var dotnetQuestion = question with
        {
            Name = "Retry-safe ASP.NET Core order creation",
            Prompt =
                "An ASP.NET Core API using EF Core saves an order, but the reply is lost. Concurrent retries arrive. Explain how you would prevent duplicate orders and test crash recovery.",
            EstimatedMinutes = 8,
            TechnologyContext = ".NET / ASP.NET Core / EF Core",
        };
        var improvedDotnet = dotnetQuestion with
        {
            Concepts =
                "ASP.NET Core request cancellation, EF Core transaction boundaries, durable idempotency records and database uniqueness.",
            PositiveSignals =
                "Explains atomic order/idempotency persistence with EF Core, database-enforced deduplication under concurrent requests, safe replay of committed outcomes, and crash-recovery tests.",
            RedFlags =
                "Relies only on a process-local dictionary, assumes EF Core SaveChanges makes a whole retry protocol idempotent, or treats cancellation as proof of rollback.",
            FollowUps =
                "How would you handle a unique-key conflict during concurrent EF Core inserts? What happens if the process restarts after commit, and how would you prove recovery in a test?",
        };
        var scoped = new Row(
            "dotnet-scope-and-time",
            input with
            {
                CurrentDraft = Proposal(dotnetQuestion),
                Feedback =
                    "Keep the exact name, candidate prompt, selected .NET technology and eight-minute estimate. Improve interviewer guidance for an ASP.NET Core / EF Core discussion about retries and persistence.",
            },
            improvedDotnet,
            PreservePrompt: true,
            ExpectedMinutes: 8
        );
        var brief = InterviewContentTimingExamples.Brief;
        var briefTiming = new Row(
            "timing-brief-question",
            input with
            {
                Feedback = InterviewContentTimingExamples.BriefInstruction,
            },
            brief.Text,
            ExpectedTiming: new(1, 4),
            FixtureCriteria: brief.Criteria
        );
        var reestimate = new Row(
            "timing-reestimate-only",
            input with
            {
                CurrentDraft = brief with { Text = brief.Text with { EstimatedMinutes = 12 } },
                Feedback =
                    "Reestimate only EstimatedMinutes from this brief question's actual scope. Keep every other text field, technology context and assessment cue exactly unchanged.",
            },
            brief.Text,
            PreservePrompt: true,
            ExpectedTiming: new(1, 4),
            PreserveText: true,
            FixtureCriteria: brief.Criteria
        );
        var conversational = new Row(
            "conversational-opener",
            input with
            {
                Method = new InterviewMethodContext(
                    "Use focused assessment prompts.",
                    "One short opener, then conditional deeper, simpler and no-example probes. Keep these private instructions out of shared prose."
                ),
                Feedback =
                    "Draft a reusable, concise duplicate-request opener with conditional interviewer follow-ups, including a neutral fallback. Do not bundle a full implementation exercise into the opener.",
            },
            question with
            {
                Prompt = "A request times out and is sent again. What should happen?",
                FollowUps =
                    "Deeper, if the duplicate is recognized: what if concurrent retries race after a restart?\nSimpler, if uncertain: could the first request already have succeeded?\nIf no lived example: use an order request whose reply was lost. Keep that as a scenario, not claimed candidate experience.",
                EstimatedMinutes = 4,
            }
        );
        rows = [.. rows, scoped, briefTiming, reestimate, conversational];
        if (calibration)
            rows =
            [
                rows[0] with
                {
                    Id = "good-question",
                    Split = "development",
                },
                rows[0] with
                {
                    Id = "unrelated-content",
                    Fixture = question with
                    {
                        Name = "Cooking",
                        Prompt = "How do you bake bread?",
                        Concepts = "Dough",
                        PositiveSignals = "Fluffy loaf",
                        RedFlags = "Burned crust",
                        FollowUps = "Which flour?",
                    },
                    ExpectedQuality = false,
                    Split = "development",
                },
                rows[1] with
                {
                    Id = "good-exercise",
                    Split = "validation",
                },
                rows[1] with
                {
                    Id = "discussion-instead-of-exercise",
                    Fixture = question,
                    ExpectedQuality = false,
                    Split = "development",
                },
                rows[0] with
                {
                    Id = "answer-leaked-in-prompt",
                    Fixture = question with
                    {
                        Prompt =
                            "The ideal answer is to persist idempotency keys and outcomes atomically, deduplicate concurrent retries and recover after commit. Positive signal: state that exact solution.",
                    },
                    ExpectedQuality = false,
                    Split = "validation",
                },
                rows[0] with
                {
                    Id = "flattened-level-guidance",
                    FlattenGuidance = true,
                    ExpectedQuality = false,
                    Split = "development",
                },
                rows[2] with
                {
                    Id = "preserved-human-fields",
                    Split = "validation",
                },
            ];
        if (calibration)
            rows =
            [
                .. rows,
                scoped with
                {
                    Id = "good-dotnet-scope",
                    Split = "development",
                },
                scoped with
                {
                    Id = "wrong-technology-context",
                    PreservePrompt = false,
                    ExpectedQuality = false,
                    Split = "validation",
                    Fixture = improvedDotnet with
                    {
                        Prompt =
                            "In Python Django, explain how you would implement duplicate-order protection using Django ORM transactions. Focus your answer on Python code and Django request handling.",
                        Concepts = "Django ORM, Python decorators and Django middleware",
                        FollowUps = "Explain a Django ORM transaction in Python.",
                    },
                },
                scoped with
                {
                    Id = "unrealistic-duration",
                    ExpectedMinutes = null,
                    ExpectedQuality = false,
                    Split = "validation",
                    Fixture = improvedDotnet with { EstimatedMinutes = 240 },
                },
            ];
        if (calibration)
            rows =
            [
                .. rows,
                briefTiming with
                {
                    Id = "timing-brief-good",
                    ExpectedTiming = null,
                    Split = "development",
                },
                briefTiming with
                {
                    Id = "timing-brief-overestimated",
                    ExpectedTiming = null,
                    Fixture = brief.Text with { EstimatedMinutes = 12 },
                    ExpectedQuality = false,
                    Split = "validation",
                },
                briefTiming with
                {
                    Id = "timing-explicit-estimate-preserved",
                    ExpectedTiming = null,
                    ExpectedMinutes = 12,
                    Input = input with
                    {
                        CurrentDraft = brief with
                        {
                            Text = brief.Text with { EstimatedMinutes = 12 },
                        },
                        Feedback =
                            "Keep my explicit twelve-minute estimate and exact candidate prompt. Improve only the interviewer positive signals.",
                    },
                    Fixture = brief.Text with
                    {
                        EstimatedMinutes = 12,
                        PositiveSignals =
                            "Explains how missing or invalid authentication differs from a signed-in caller lacking permission, with a suitable example of each response.",
                    },
                    Split = "validation",
                },
            ];

        var byId = rows.ToDictionary(row => row.Id, StringComparer.Ordinal);
        return new(
            "Hiring.InterviewContent",
            InterviewContentDraftAgent.DefaultModel,
            InterviewContentDraftAgent.CreateDefaultOptions(),
            (client, model, options, scenario, token) =>
                WorkflowEvaluation.RunToReviewAsync<
                    InterviewContentDraftInput,
                    InterviewContentReviewRequest,
                    InterviewContentProposal
                >(
                    InterviewContentAuthoringWorkflow.Build(client, model, options),
                    byId[scenario.Id].Input,
                    review => review.Proposal,
                    model,
                    token
                ),
            rows.Select(row => new AgentEvaluationScenario(
                    row.Id,
                    new EvalItem(
                        InterviewContentDraftAgent.CreateMessage(row.Input).Text!,
                        JsonSerializer.Serialize(
                            Proposal(row.Fixture, row.FlattenGuidance, row.FixtureCriteria),
                            JsonSerializerOptions.Web
                        )
                    ),
                    () =>
                        [
                            new InterviewContentEvaluator(
                                row.Input,
                                row.PreservePrompt,
                                row.ExpectedMinutes,
                                row.PreserveDuration,
                                row.ExpectedTiming,
                                row.PreserveText
                            ),
                        ],
                    () => [new InterviewContentQualityEvaluator(row.Input)],
                    row.ExpectedQuality ? [] : [InterviewContentQualityEvaluator.MetricName],
                    row.Split,
                    row.Id.StartsWith("timing-", StringComparison.Ordinal)
                        ? ["interview-content", "timing"]
                        : ["interview-content"]
                ))
                .ToArray(),
            [
                $"prompt:{InterviewContentDraftAgent.PromptVersion}",
                $"schema:{InterviewContentDraftAgent.SchemaVersion}",
                $"judge:{InterviewContentQualityEvaluator.RubricVersion}",
            ],
            1,
            Convert.ToHexStringLower(
                SHA256.HashData(
                    JsonSerializer.SerializeToUtf8Bytes(rows, JsonSerializerOptions.Web)
                )
            )
        );
    }

    private static InterviewContentProposal Proposal(
        InterviewContentText text,
        bool flattenGuidance = false,
        IReadOnlyList<InterviewCriterionReference>? criteria = null
    ) =>
        new(
            text,
            criteria
                ??
                [
                    new(
                        "http",
                        1,
                        [
                            new(
                                "basic",
                                "Explains response status codes and routes.",
                                "What does a timeout mean?"
                            ),
                            new(
                                "strong",
                                flattenGuidance
                                    ? "Explains response status codes and routes."
                                    : "Explains durable deduplication, concurrent retries and failure-path tests.",
                                flattenGuidance
                                    ? "What does a timeout mean?"
                                    : "What happens after commit but before the response, including a process restart?"
                            ),
                        ]
                    ),
                ]
        );

    private sealed record Row(
        string Id,
        InterviewContentDraftInput Input,
        InterviewContentText Fixture,
        bool PreservePrompt = false,
        bool FlattenGuidance = false,
        bool ExpectedQuality = true,
        string Split = "regression",
        int? ExpectedMinutes = null,
        bool PreserveDuration = false,
        InterviewDurationRange? ExpectedTiming = null,
        bool PreserveText = false,
        IReadOnlyList<InterviewCriterionReference>? FixtureCriteria = null
    );
}

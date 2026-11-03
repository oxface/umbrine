using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Agents.AI;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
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
        );
        var exercise = new InterviewContentText(
            "Build an idempotent endpoint",
            "Implement a small POST /orders endpoint or pseudocode using an idempotency key. Include tests for duplicate and concurrent requests and a lost response. Explain persistence choices.",
            question.Concepts,
            question.PositiveSignals,
            question.RedFlags,
            "What changes if the process restarts between saving the order and returning the response?"
        );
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
                    CurrentDraft = Proposal(question),
                    Feedback =
                        "Preserve my exact name and candidate prompt. Improve only follow-up probes to examine process restart and durable recovery.",
                },
                question with
                {
                    FollowUps = exercise.FollowUps,
                },
                PreservePrompt: true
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
                            Proposal(row.Fixture, row.FlattenGuidance),
                            JsonSerializerOptions.Web
                        )
                    ),
                    () => [new InterviewContentEvaluator(row.Input, row.PreservePrompt)],
                    () => [new InterviewContentQualityEvaluator(row.Input)],
                    row.ExpectedQuality ? [] : [InterviewContentQualityEvaluator.MetricName],
                    row.Split,
                    ["interview-content"]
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
        bool flattenGuidance = false
    ) =>
        new(
            text,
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
        string Split = "regression"
    );
}

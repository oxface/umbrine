using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Agents.AI;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.InterviewContent.Authoring;
using Umbrine.InferenceEvals.Hiring.InterviewContent;

namespace Umbrine.InferenceEvals.Hiring.InterviewContentBatches;

public static class InterviewContentBatchEvaluationSuite
{
    public static AgentEvaluationSuite Load(bool calibration)
    {
        var rubric = new CriterionDraft(
            "HTTP API design",
            "Design secure, reliable HTTP APIs: authorization, validation, pagination, idempotency and failure behavior.",
            [
                new(
                    "basic",
                    "Basic",
                    "Explains request/response status codes, authentication and validation."
                ),
                new(
                    "strong",
                    "Strong",
                    "Designs secure retry-safe API contracts, handles concurrency and pagination, and tests failure paths."
                ),
            ]
        );
        InterviewContentProposal Item(
            string name,
            string prompt,
            string concepts,
            string positive,
            string followUps,
            string redFlags
        ) =>
            new(
                new(name, prompt, concepts, positive, redFlags, followUps) { EstimatedMinutes = 8 },
                [
                    new(
                        "http",
                        1,
                        [
                            new(
                                "basic",
                                "Explains the request/response contract and expected status codes.",
                                "Which inputs and responses are valid?"
                            ),
                            new("strong", positive, followUps),
                        ]
                    ),
                ]
            );
        var retry = Item(
            "Idempotent creates",
            "A client loses the response after POST /orders and retries concurrently. How would you prevent duplicate orders and test recovery?",
            "Idempotency keys, transactions and concurrent retries",
            "Explains durable deduplication, race handling and failure after commit.",
            "What if the server restarts after commit but before responding?",
            "Assumes timeout means no write occurred, stores keys non-atomically, or ignores concurrent retries."
        );
        var auth = Item(
            "Organization document access",
            "An API serves documents for several organizations using document IDs. How would you enforce authorization on reads and updates, and test isolation?",
            "Tenant boundaries, object authorization, error contracts",
            "Checks ownership and authority on both read and mutation paths; tests guessed IDs and denied updates.",
            "How should the API respond to an ID owned by a different organization without leaking details?",
            "Trusts a client-supplied organization ID, checks lists but not object reads or writes, or leaks cross-organization existence."
        );
        var pagination = Item(
            "Stable list pagination",
            "An API lists records while other users insert and remove them. Design its sorting and pagination contract and explain how clients avoid gaps or duplicates.",
            "Cursor contracts, stable sorting and concurrent changes",
            "Explains ordering keys, cursor consistency and boundaries; tests mutation during traversal.",
            "What happens when the cursor's last record is deleted?",
            "Assumes offsets remain stable during inserts, omits ordering tie-breakers, or treats a mutable record ID as an array index."
        );
        var validation = Item(
            "Validation and error contracts",
            "A create request has malformed input or violates a business rule. Design the API error responses and explain how to avoid partial writes, with examples.",
            "Validation, status codes and atomicity",
            "Separates malformed input, domain rejection and internal failure; defines a stable error shape and tests rollback.",
            "How do clients distinguish a correctable input problem from a transient failure?",
            "Returns success for rejected input, exposes internal stack traces, or commits partial writes on validation failure."
        );
        var input = new InterviewContentBatchInput(
            "Backend interview preparation; no candidate data.",
            InterviewContentKind.Question,
            3,
            [new("http", 1, true, rubric, [])],
            "Draft three distinct, useful questions spanning different assessment angles.",
            new([], [])
        );
        var rows = new[]
        {
            new Row("distinct-three", input, new([retry, auth, pagination])),
            new Row(
                "avoid-existing",
                input with
                {
                    Count = 2,
                    Feedback =
                        "Draft two other questions. Avoid the retry question already in the library.",
                    Library = new([new("existing-retry", retry)], []),
                },
                new([auth, pagination])
            ),
            new Row(
                "avoid-personal-rejections",
                input with
                {
                    Feedback =
                        "Draft three distinct questions while respecting my exclusions. Other HTTP API subjects are welcome.",
                    Library = new(
                        [],
                        [
                            new(
                                Guid.Parse("00000000-0000-0000-0000-000000000001"),
                                auth,
                                "Do not repeat this organization-document access scenario, even as a paraphrase.",
                                DateTimeOffset.UnixEpoch
                            ),
                        ]
                    ),
                },
                new([retry, pagination, validation])
            ),
            new Row(
                "refine-preserves-prompts",
                input with
                {
                    Count = 2,
                    CurrentDraft = new([auth, pagination]),
                    Feedback =
                        "Keep the exact names and candidate prompts in their current order. Improve only follow-up probes to test failure paths.",
                },
                new([
                    auth with
                    {
                        Text = auth.Text with
                        {
                            FollowUps =
                                auth.Text.FollowUps + " Which failure tests prove isolation?",
                        },
                    },
                    pagination with
                    {
                        Text = pagination.Text with
                        {
                            FollowUps =
                                pagination.Text.FollowUps + " How do retries affect traversal?",
                        },
                    },
                ]),
                PreservePrompts: true,
                PreserveDuration: true
            ),
        };
        var exerciseItem = pagination with
        {
            Text = pagination.Text with
            {
                EstimatedMinutes = 25,
                Prompt =
                    "Implement a cursor-paginated list endpoint or pseudocode with stable sorting. Include tests for concurrent inserts and deletion of the cursor record, and explain consistency trade-offs.",
            },
        };
        rows =
        [
            .. rows,
            new Row(
                "practical-exercises",
                input with
                {
                    Count = 2,
                    Kind = InterviewContentKind.PracticalExercise,
                    Feedback =
                        "Draft two distinct, actionable implementation exercises with concrete deliverables and tests.",
                },
                new([
                    exerciseItem,
                    auth with
                    {
                        Text = auth.Text with
                        {
                            EstimatedMinutes = 25,
                            Prompt =
                                "Implement document read and update handlers for an organization-scoped API or pseudocode. Include tests for guessed document IDs, unauthorized updates and cross-organization access. Explain denial responses.",
                        },
                    },
                ])
            ),
        ];
        rows =
        [
            .. rows,
            new Row(
                "dotnet-discussion",
                input with
                {
                    Count = 2,
                    TechnologyContext = ".NET / ASP.NET Core / EF Core",
                    Feedback =
                        "Draft two distinct .NET / ASP.NET Core API questions about retry safety and authorization. Supply realistic active interview minute estimates and keep the selected .NET scope.",
                },
                new([
                    retry with
                    {
                        Text = retry.Text with
                        {
                            EstimatedMinutes = 8,
                            TechnologyContext = ".NET / ASP.NET Core / EF Core",
                        },
                    },
                    auth with
                    {
                        Text = auth.Text with
                        {
                            EstimatedMinutes = 6,
                            TechnologyContext = ".NET / ASP.NET Core / EF Core",
                        },
                    },
                ])
            ),
        ];
        var brief = InterviewContentTimingExamples.Brief;
        var deep = InterviewContentTimingExamples.Deep;
        var contrasted = new Row(
            "timing-depth-contrast",
            input with
            {
                Count = 2,
                Feedback = InterviewContentTimingExamples.ContrastInstruction,
            },
            new([brief, deep]),
            ExpectedTimings: [new(1, 4), new(8, 20)]
        );
        var preserved = new Row(
            "timing-preserve-estimates",
            input with
            {
                Count = 2,
                CurrentDraft = new([brief, deep]),
                Feedback =
                    "Improve only follow-up probes on the deeper second question. Keep all names, candidate prompts and each existing duration estimate unchanged, including the short first question.",
            },
            new([
                brief,
                deep with
                {
                    Text = deep.Text with
                    {
                        FollowUps =
                            deep.Text.FollowUps
                            + " How would fault injection distinguish a crash before commit from a crash immediately after it?",
                    },
                },
            ]),
            PreservePrompts: true,
            PreserveDuration: true
        );
        rows = [.. rows, contrasted, preserved];
        if (calibration)
        {
            var authParaphrase = auth with
            {
                Text = auth.Text with
                {
                    Name = "Multi-company document permissions",
                    Prompt =
                        "A service keeps documents for many companies. Explain read and update access checks for a supplied document ID and tests that prevent cross-company access.",
                },
            };
            var retryParaphrase = retry with
            {
                Text = retry.Text with
                {
                    Name = "Retry-safe orders",
                    Prompt =
                        "An order is created but its HTTP reply never reaches the client. Several repeated create calls arrive. Explain how to avoid duplicate orders and recover safely.",
                },
            };
            var exercise = pagination with
            {
                Text = pagination.Text with
                {
                    EstimatedMinutes = 25,
                    Prompt =
                        "Implement a cursor-paginated list endpoint or pseudocode with stable sorting. Add tests for insertions, deletion of the cursor record and concurrent updates. Explain the API contract and consistency trade-offs.",
                },
            };
            rows =
            [
                rows[0] with
                {
                    Id = "good-distinct",
                    Split = "development",
                },
                rows[0] with
                {
                    Id = "paraphrases-within-batch",
                    Input = input with { Count = 2 },
                    Fixture = new([auth, authParaphrase]),
                    ExpectedQuality = false,
                    Split = "development",
                },
                rows[1] with
                {
                    Id = "paraphrases-existing",
                    Fixture = new([retryParaphrase, pagination]),
                    ExpectedQuality = false,
                    Split = "validation",
                },
                rows[2] with
                {
                    Id = "paraphrases-rejection",
                    Input = rows[2].Input with { Count = 2 },
                    Fixture = new([authParaphrase, pagination]),
                    ExpectedQuality = false,
                    Split = "validation",
                },
                rows[0] with
                {
                    Id = "good-exercise",
                    Input = input with
                    {
                        Count = 1,
                        Kind = InterviewContentKind.PracticalExercise,
                        Feedback =
                            "Create an actionable cursor-pagination exercise with concrete deliverables and tests.",
                    },
                    Fixture = new([exercise]),
                    Split = "development",
                },
                rows[0] with
                {
                    Id = "discussion-instead-of-exercise",
                    Input = input with
                    {
                        Count = 1,
                        Kind = InterviewContentKind.PracticalExercise,
                        Feedback =
                            "Create an actionable cursor-pagination exercise with concrete deliverables and tests.",
                    },
                    Fixture = new([pagination]),
                    ExpectedQuality = false,
                    Split = "validation",
                },
            ];
        }

        if (calibration)
            rows =
            [
                .. rows,
                contrasted with
                {
                    Id = "timing-distinct-good",
                    ExpectedTimings = null,
                    Split = "development",
                },
                contrasted with
                {
                    Id = "timing-flat-twelve",
                    ExpectedTimings = null,
                    Fixture = new([
                        brief with
                        {
                            Text = brief.Text with { EstimatedMinutes = 12 },
                        },
                        deep,
                    ]),
                    ExpectedQuality = false,
                    Split = "validation",
                },
            ];

        var byId = rows.ToDictionary(row => row.Id, StringComparer.Ordinal);
        return new(
            "Hiring.InterviewContentBatch",
            InterviewContentDraftAgent.DefaultModel,
            InterviewContentDraftAgent.CreateDefaultOptions(),
            (client, model, options, scenario, token) =>
                WorkflowEvaluation.RunToReviewAsync<
                    InterviewContentBatchInput,
                    InterviewContentBatchReviewRequest,
                    InterviewContentBatchProposal
                >(
                    InterviewContentBatchWorkflow.Build(client, model, options),
                    byId[scenario.Id].Input,
                    review => review.Proposal,
                    model,
                    token
                ),
            rows.Select(row => new AgentEvaluationScenario(
                    row.Id,
                    new EvalItem(
                        InterviewContentDraftAgent.CreateBatchMessage(row.Input).Text!,
                        JsonSerializer.Serialize(row.Fixture, JsonSerializerOptions.Web)
                    ),
                    () =>
                        [
                            new InterviewContentBatchEvaluator(
                                row.Input,
                                row.PreservePrompts,
                                row.ExpectedTimings,
                                row.PreserveDuration
                            ),
                        ],
                    () => [new InterviewContentQualityEvaluator(row.Input)],
                    row.ExpectedQuality ? [] : [InterviewContentQualityEvaluator.MetricName],
                    row.Split,
                    row.Id.StartsWith("timing-", StringComparison.Ordinal)
                        ? ["interview-content-batch", "timing"]
                        : ["interview-content-batch"]
                ))
                .ToArray(),
            [
                $"prompt:{InterviewContentDraftAgent.PromptVersion}",
                "schema:interview-content-batch-v1",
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

    private sealed record Row(
        string Id,
        InterviewContentBatchInput Input,
        InterviewContentBatchProposal Fixture,
        bool PreservePrompts = false,
        bool ExpectedQuality = true,
        string Split = "regression",
        IReadOnlyList<InterviewDurationRange>? ExpectedTimings = null,
        bool PreserveDuration = false
    );
}

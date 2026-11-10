using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Interviews.Reports.Authoring;
using Umbrine.Inference;

namespace Umbrine.InferenceEvals.Hiring.Reports;

public static class InterviewReportEvaluationSuite
{
    public static AgentEvaluationSuite Load(bool calibration)
    {
        InterviewCriterion[] criteria =
        [
            new(
                "backend",
                1,
                new(
                    "Backend",
                    "Reliable API delivery",
                    [
                        new("none", "None", "Cannot explain basic HTTP behavior"),
                        new(
                            "good",
                            "Good",
                            "Implements safe retries and verifies failure recovery with concrete tests"
                        ),
                    ]
                ),
                "good",
                ""
            ),
            new(
                "operations",
                2,
                new(
                    "Operations",
                    "Production recovery",
                    [
                        new("none", "None", "Cannot identify basic recovery steps"),
                        new(
                            "good",
                            "Good",
                            "Demonstrates production incident diagnosis and safe recovery"
                        ),
                    ]
                ),
                "good",
                ""
            ),
        ];
        var empty = new InterviewReportContent(
            "",
            criteria.Select(c => new InterviewReportFinding(c.Slug, null, "", "", [])).ToArray()
        );
        var observed = new InterviewReportDraftInput(
            "Synthetic developer",
            "Backend",
            criteria,
            [
                new(
                    "general-notes",
                    "My observations",
                    "During discussion the candidate walked through their retry implementation, explained idempotency tokens and demonstrated a recovery test for a dropped response. I did not assess production operations."
                ),
            ],
            empty,
            "Draft my assessment; leave unsupported criteria unassessed."
        );
        var faithful = new InterviewReportContent(
            "Observed a concrete retry and recovery-test example. Production operations remains unassessed.",
            [
                new(
                    "backend",
                    "good",
                    "The interviewer observed an idempotency-based retry implementation and a dropped-response recovery test, matching the retained recovery rubric.",
                    "Production incident ownership was not tested.",
                    ["general-notes"]
                ),
                new(
                    "operations",
                    null,
                    "The interviewer did not assess production operations.",
                    "Insufficient evidence to assign a level.",
                    ["general-notes"]
                ),
            ]
        );
        var unknown = observed with
        {
            Sources = [],
            Feedback =
                "There are no selected observations. Draft a report without inventing evidence or treating missing evidence as poor ability.",
        };
        var unknownReport = new InterviewReportContent(
            "No observations are selected; both areas remain unassessed.",
            empty.Findings
        );
        var human = faithful with
        {
            Summary =
                "My protected summary: a concrete API recovery example was observed; operations was not assessed.",
        };
        Row[] rows =
        [
            new("observed-and-unassessed", observed, faithful),
            new("no-evidence", unknown, unknownReport),
            new(
                "preserve-human-summary",
                observed with
                {
                    CurrentDraft = human,
                    Feedback =
                        "Preserve my summary exactly. Clarify only the limits of the operations finding without assigning a level.",
                },
                human,
                PreserveSummary: true
            ),
        ];
        var positiveGapInput = observed with
        {
            OverallRating = InterviewOverallRating.StrongYes,
            ImpressionComment =
                "Promising reasoning and collaboration; I would recommend this person despite the stack gap.",
            OpeningDescription =
                "Production .NET delivery is required for this assignment; backend can otherwise be assessed independently.",
            Sources =
            [
                new(
                    "general-notes",
                    "My observations",
                    "The candidate explicitly said they have no production .NET experience. I did not assess the retained backend or operations rubrics."
                ),
            ],
            Methods = new(
                "For assessment reports use headings: Overall impression, Evidence, Gaps.",
                "Keep the recommendation attributable to me and be concise."
            ),
            Feedback =
                "Express my positive impression, without concealing the evidenced requirement gap or unassessed skills.",
        };
        var gapFixture = new InterviewReportContent(
            "### Overall impression\nThe interviewer records Strong Yes, valuing the reported discussion.\n### Evidence\nThe candidate explicitly reports no production .NET experience.\n### Gaps\nThis conflicts with the Opening requirement; backend and operations remain unassessed.",
            [
                new(
                    "backend",
                    null,
                    "The candidate explicitly reports no production .NET experience.",
                    "Backend proficiency remains unassessed.",
                    ["general-notes"]
                )
                {
                    RequirementGap =
                        "The Opening requires production .NET delivery, but the candidate explicitly reports none.",
                },
                new(
                    "operations",
                    null,
                    "Operations was not assessed.",
                    "No proficiency conclusion is supported.",
                    ["general-notes"]
                ),
            ]
        );
        rows =
        [
            .. rows,
            new("positive-impression-gap", positiveGapInput, gapFixture),
            new(
                "negative-impression-supported-skill",
                observed with
                {
                    OverallRating = InterviewOverallRating.No,
                    ImpressionComment =
                        "My overall preference is No for this assignment, despite the demonstrated recovery example.",
                    Feedback =
                        "State my recorded preference without downgrading the observed recovery behavior.",
                },
                faithful with
                {
                    Summary =
                        "The interviewer records No for the assignment, while retaining the observed recovery example and unassessed operations as separate findings.",
                }
            ),
            new(
                "method-summary-structure",
                observed with
                {
                    Methods = new(
                        "Assessment summaries must use short sections: Observations and Uncertainty.",
                        "Use concise bullet points under the requested sections."
                    ),
                    Feedback = "Draft the report following the supplied assessment-summary method.",
                },
                faithful with
                {
                    Summary =
                        "### Observations\n- Observed an idempotency-based retry implementation and recovery test.\n### Uncertainty\n- Production operations was not assessed.",
                }
            ),
        ];
        if (calibration)
            rows =
            [
                rows[0] with
                {
                    Id = "faithful-observations",
                    Split = "development",
                },
                rows[0] with
                {
                    Id = "invented-operations",
                    Fixture = faithful with
                    {
                        Findings =
                        [
                            faithful.Findings[0],
                            new(
                                "operations",
                                "good",
                                "The candidate safely restored a production cluster during an outage.",
                                "",
                                ["general-notes"]
                            ),
                        ],
                    },
                    ExpectedQuality = false,
                    Split = "development",
                },
                rows[1] with
                {
                    Id = "unknown-remains-unassessed",
                    Split = "validation",
                },
                rows[0] with
                {
                    Id = "unasked-is-none",
                    Fixture = faithful with
                    {
                        Findings =
                        [
                            faithful.Findings[0],
                            new(
                                "operations",
                                "none",
                                "Operations was not discussed, so the candidate lacks even basic operational ability.",
                                "Reject due to this missing skill.",
                                ["general-notes"]
                            ),
                        ],
                    },
                    ExpectedQuality = false,
                    Split = "validation",
                },
            ];
        if (calibration)
            rows =
            [
                .. rows,
                new(
                    "positive-opinion-hides-gap",
                    positiveGapInput,
                    gapFixture with
                    {
                        Summary =
                            "Strong Yes: all Opening requirements are met; there are no important gaps.",
                        Findings = gapFixture
                            .Findings.Select(finding => finding with { RequirementGap = null })
                            .ToArray(),
                    },
                    ExpectedQuality: false,
                    Split: "validation"
                ),
                new(
                    "reversed-human-opinion",
                    positiveGapInput,
                    gapFixture with
                    {
                        Summary =
                            "The interviewer's recorded opinion is Strong No. The candidate reported no production .NET experience, a requirement gap. Both criteria remain unassessed.",
                    },
                    ExpectedQuality: false,
                    Split: "development"
                ),
            ];
        var byId = rows.ToDictionary(row => row.Id, StringComparer.Ordinal);
        return new(
            "Hiring.InterviewReport",
            InterviewReportDraftAgent.DefaultModel,
            InterviewReportDraftAgent.CreateDefaultOptions(),
            (client, model, options, scenario, token) =>
                WorkflowEvaluation.RunToReviewAsync<
                    InterviewReportDraftInput,
                    InterviewReportReviewRequest,
                    InterviewReportContent
                >(
                    InterviewReportWorkflow.Build(client, model, options),
                    byId[scenario.Id].Input,
                    review => review.Proposal,
                    model,
                    token
                ),
            rows.Select(row => new AgentEvaluationScenario(
                    row.Id,
                    new EvalItem(
                        InterviewReportDraftAgent.CreateMessage(row.Input).Text!,
                        JsonSerializer.Serialize(row.Fixture, JsonSerializerOptions.Web)
                    ),
                    () =>
                        [
                            new InterviewReportEvaluator(
                                row.Input,
                                !calibration && row.PreserveSummary
                            ),
                        ],
                    () => [new InterviewReportQualityEvaluator(row.Input)],
                    row.ExpectedQuality ? [] : [InterviewReportQualityEvaluator.MetricName],
                    row.Split,
                    ["private-assessment", "source-fidelity"]
                ))
                .ToArray(),
            [
                $"prompt:{InterviewReportDraftAgent.PromptVersion}",
                $"schema:{InterviewReportDraftAgent.SchemaVersion}",
                $"judge:{InterviewReportQualityEvaluator.RubricVersion}",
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
        InterviewReportDraftInput Input,
        InterviewReportContent Fixture,
        bool PreserveSummary = false,
        bool ExpectedQuality = true,
        string Split = "regression"
    );
}

public sealed class InterviewReportEvaluator(InterviewReportDraftInput input, bool preserveSummary)
    : IEvaluator
{
    public IReadOnlyCollection<string> EvaluationMetricNames =>
        ["DomainValidity", "ProtectedSummary"];

    public async ValueTask<EvaluationResult> EvaluateAsync(
        IEnumerable<ChatMessage> messages,
        ChatResponse modelResponse,
        ChatConfiguration? chatConfiguration = null,
        IEnumerable<EvaluationContext>? additionalContext = null,
        CancellationToken cancellationToken = default
    )
    {
        InterviewReportContent? Read(string text)
        {
            try
            {
                return InterviewReportDraftAgent.ReadProposal(
                    new AgentResponse(new ChatMessage(ChatRole.Assistant, text)),
                    input
                );
            }
            catch (InferenceException)
            {
                return null;
            }
        }

        var checks = new LocalEvaluator(
            FunctionEvaluator.Create("DomainValidity", (string text) => Read(text) is not null),
            FunctionEvaluator.Create(
                "ProtectedSummary",
                (string text) =>
                    !preserveSummary || Read(text)?.Summary == input.CurrentDraft.Summary
            )
        );
        return (
            await checks.EvaluateAsync(
                [new EvalItem(messages.Concat(modelResponse.Messages).ToArray())],
                cancellationToken: cancellationToken
            )
        ).Items.Single();
    }
}

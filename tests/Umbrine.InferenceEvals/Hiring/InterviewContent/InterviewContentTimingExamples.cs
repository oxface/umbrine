using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.InferenceEvals.Hiring.InterviewContent;

/// <summary>Synthetic timing benchmarks; ranges are evaluation expectations, not product limits or measured interview durations.</summary>
public static class InterviewContentTimingExamples
{
    public const string BriefInstruction =
        "Draft one brief question asking the difference between HTTP 401 and 403 with one example. No coding, system design, extended scenario or follow-up discussion is needed. Infer its active interview duration from that scope.";
    public const string ContrastInstruction =
        "Draft exactly two questions in this order. First: a brief distinction between HTTP 401 and 403 with one example, with no follow-up discussion. Second: a deep design discussion of concurrent retries after a lost POST /orders response, transaction boundaries, process restart and tests; include meaningful follow-ups. Infer each question's active interview duration from its own scope, rather than treating both as equally deep.";

    public static InterviewContentProposal Brief =>
        new(
            new(
                "HTTP authorization responses",
                "What is the difference between HTTP 401 and 403? Give one example of each.",
                "Authentication versus authorization.",
                "Distinguishes missing or invalid authentication from insufficient authority.",
                "Treats authentication and authorization failures as interchangeable.",
                ""
            )
            {
                EstimatedMinutes = 2,
            },
            [
                new(
                    "http",
                    1,
                    [
                        new(
                            "basic",
                            "Distinguishes authentication from authorization and gives appropriate examples.",
                            ""
                        ),
                    ]
                ),
            ]
        );

    public static InterviewContentProposal Deep =>
        new(
            new(
                "Retry recovery under concurrency",
                "A POST /orders reply is lost after an order is saved. Concurrent retries arrive and the server may restart. Design the idempotency contract and transaction boundaries, then describe tests for races and crash recovery.",
                "Durable idempotency, concurrent requests, transaction boundaries and recovery.",
                "Explains atomic persistence of the order and replayable result, uniqueness under races, and tests around commit and restart.",
                "Uses only process-local deduplication, assumes a timeout proves rollback, or omits race and crash tests.",
                "What if the process stops after commit but before returning the result? How do you test a concurrent duplicate and a conflicting request body?"
            )
            {
                EstimatedMinutes = 12,
            },
            [
                new(
                    "http",
                    1,
                    [
                        new(
                            "strong",
                            "Explains durable retry safety, concurrent outcomes and failure-path tests.",
                            "How do you prove that restart and concurrent retries cannot create duplicate orders?"
                        ),
                    ]
                ),
            ]
        );
}

public sealed record InterviewDurationRange(int Minimum, int Maximum)
{
    public bool Includes(int? minutes) => minutes >= Minimum && minutes <= Maximum;
}

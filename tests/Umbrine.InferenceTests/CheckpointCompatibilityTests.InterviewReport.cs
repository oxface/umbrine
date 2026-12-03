using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Interviews.Reports.Authoring;
using Umbrine.InferenceEvals;

namespace Umbrine.InferenceTests;

public sealed partial class CheckpointCompatibilityTests
{
    private const string ReportCheckpoint = "interview-report-authoring-v1.json";
    private static InterviewReportDraftInput ReportInput =>
        new(
            "Synthetic candidate",
            "Backend role",
            [
                new(
                    "backend",
                    1,
                    new("Backend", "Build services", [new("good", "Good", "Explains recovery")]),
                    "good",
                    ""
                ),
            ],
            [new("general-notes", "My notes", "The candidate demonstrated an API recovery test.")],
            new("", [new("backend", null, "", "", [])]),
            "Draft my assessment."
        );

    private static InterviewReportContent ReportProposal =>
        new(
            "Observed an API recovery test.",
            [new("backend", "good", "Observed an API recovery test.", "", ["general-notes"])]
        );

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterviewReportCheckpoint_PreFormatDefaults_ResumesForApplyAndRefine(
        bool refine
    )
    {
        using var client = FixtureChatClient.From(ReportProposal);
        var events = await ResumeAsync<
            InterviewReportReviewRequest,
            AuthoringReviewResponse<InterviewReportDraftInput>
        >(
            ReportCheckpoint,
            InterviewReportWorkflow.CheckpointVersion,
            InterviewReportWorkflow.Build(client, "offline-fixture"),
            refine
                ? new(
                    AuthoringReviewDecision.Refine,
                    ReportInput with
                    {
                        Feedback = "Keep attribution explicit.",
                        PreviousProposal = ReportProposal,
                    }
                )
                : new(AuthoringReviewDecision.Accept)
        );
        if (refine)
        {
            Assert.Single(events.OfType<RequestInfoEvent>());
            Assert.Contains(
                Assert.Single(client.Requests),
                message => message.Role == ChatRole.Assistant
            );
        }
        else
        {
            var result = Assert.IsType<AuthoringReviewOutcome<InterviewReportContent>>(
                Assert.Single(events.OfType<WorkflowOutputEvent>()).Data
            );
            Assert.True(result.Accepted);
            Assert.Equal(ReportProposal.Summary, result.Proposal!.Summary);
            Assert.Empty(client.Requests);
        }
    }

    // The retained pilot fixture was captured from dbd5d5b5c38498b774c80b568ee91661d2aff652.
    [Fact(Explicit = true)]
    public async Task InterviewReportCheckpoint_ExplicitCapture_WritesNativeReportReview()
    {
        var output =
            Environment.GetEnvironmentVariable("UMBRINE_CHECKPOINT_FIXTURE_OUTPUT")
            ?? throw new InvalidOperationException(
                "Set UMBRINE_CHECKPOINT_FIXTURE_OUTPUT to the intended fixture directory."
            );
        Directory.CreateDirectory(output);
        using var client = FixtureChatClient.From(ReportProposal);
        await CaptureAsync(
            ReportCheckpoint,
            output,
            InterviewReportWorkflow.CheckpointVersion,
            InterviewReportWorkflow.Build(client, "offline-fixture"),
            ReportInput
        );
    }
}

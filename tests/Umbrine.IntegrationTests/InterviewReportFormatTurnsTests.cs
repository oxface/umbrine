using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.InterviewMethods;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Interviews.Reports;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InterviewReportFormatTurnsTests(FoundationFixture fixture)
{
    private const string SummaryFormat = "Use Strengths and Risks headings.\nUse short bullets.";
    private const string FindingFormat = "Use an Observation: label and short paragraphs.";
    private const string Method =
        "Use a single paragraph for the summary and attribute unverified claims.";
    private const string Override =
        "For this turn, write the summary as a single paragraph without headings. Leave the findings unchanged.";
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReportFormatTurns_ChangedDefaults_PreserveDraftPublicationAndPendingApply(
        bool changesOutOfScopeFinding
    )
    {
        var (data, slug) = await PrepareAsync();
        await using var owner = fixture.Services(data.Data.Owner, data.Data.Organization);
        var defaults = await ConfigureAsync(owner, data.Data.Owner);
        await defaults.SaveAsync(new(0, SummaryFormat, FindingFormat), Token);

        await using var author = fixture.Services(data.Interviewer, data.Data.Organization);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            author.GetRequiredService<IInterviewReportFormatDefaults>().GetAsync(Token)
        );
        var reports = author.GetRequiredService<IInterviewReports>();
        var publishedReports = owner.GetRequiredService<IInterviewPublishedReports>();
        var completions = author.GetRequiredService<IInterviewReportCompletions>();
        var conversations = author.GetRequiredService<IInterviewReportConversations>();
        await author
            .GetRequiredService<IInterviewSessions>()
            .SaveNotesAsync(
                slug,
                new(
                    0,
                    "Demonstrated recovery. The candidate said they had not operated a production deployment.",
                    []
                ),
                Token
            );
        var draft = await reports.GetAsync(slug, Token);
        var criterion = Assert.Single(draft.Interview.Criteria);
        var finding = new InterviewReportFinding(
            criterion.Slug,
            criterion.Content.Levels[0].Key,
            "Demonstrated recovery.",
            "Production experience was self-reported.",
            ["general-notes"]
        )
        {
            RequirementGap = "Has not operated a production deployment.",
        };
        draft = await reports.SaveAsync(
            slug,
            new(
                draft.Version,
                draft.SourceVersion,
                new("Manual summary: recovery shown; production requirement not met.", [finding]),
                "My recommendation is Maybe",
                draft.Sources with
                {
                    TranscriptText = "The candidate described operations experience.",
                },
                InterviewOverallRating.Maybe
            ),
            Token
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            author
                .GetRequiredService<IInterviewReportFormatDefaults>()
                .SaveAsync(new(1, null, null), Token)
        );
        var completed = await completions.CompleteAsync(
            slug,
            new(draft.Version, draft.SourceVersion),
            Token
        );
        var publishedId = completed.LatestCompletion!.Id;
        var published = await publishedReports.GetAsync(slug, publishedId, Token);
        draft = await completions.StartRevisionAsync(slug, new(completed.Version), Token);

        // Supply a known valid typed proposal to exercise adoption; this does not test model writing quality.
        fixture.InferenceClients.CreateInterviewReportProposal = input =>
            input.CurrentDraft with
            {
                Summary =
                    input.Feedback == Override
                        ? "Recovery was demonstrated, but the candidate reported no production deployment experience."
                        : "Strengths\n\n- Recovery demonstrated.\n\nRisks\n\n- Production deployment gap.",
                Findings =
                    changesOutOfScopeFinding && input.Feedback == Override
                        ?
                        [
                            finding with
                            {
                                LevelKey = criterion.Content.Levels[^1].Key,
                                SourceKeys = ["transcript"],
                                Comment = "Changed the author's manual comment.",
                                RequirementGap = null,
                            },
                        ]
                        : [finding],
            };
        try
        {
            var callsBeforeGenerate = fixture.InferenceClients.Calls;
            var proposal = await conversations.GenerateProposalAsync(
                slug,
                new(draft.Version, ""),
                Token
            );
            Assert.Equal(callsBeforeGenerate + 1, fixture.InferenceClients.Calls);
            var generate = ReadTurn();
            AssertFormats(generate, SummaryFormat, FindingFormat);
            AssertLayoutPolicy();
            Assert.Equal(
                Method,
                generate.GetProperty("methods").GetProperty("organizationInstructions").GetString()
            );

            await using var resumed = fixture.Services(data.Interviewer, data.Data.Organization);
            var resumedConversations = resumed.GetRequiredService<IInterviewReportConversations>();
            proposal = await resumedConversations.RefineProposalAsync(
                slug,
                proposal.Id,
                new(
                    draft.Version,
                    proposal.Version,
                    Override,
                    InterviewReportRefinementScope.SummaryLayout
                ),
                Token
            );
            Assert.Equal(callsBeforeGenerate + 2, fixture.InferenceClients.Calls);
            var refine = ReadTurn();
            AssertFormats(refine, SummaryFormat, FindingFormat);
            AssertLayoutPolicy();
            Assert.Equal(Override, refine.GetProperty("feedback").GetString());
            Assert.Equal("SummaryLayout", refine.GetProperty("layoutScope").GetString());
            Assert.Equal(
                JsonSerializer.Serialize(finding),
                JsonSerializer.Serialize(Assert.Single(proposal.Proposal!.Findings))
            );
            var inputDraft = refine
                .GetProperty("currentDraft")
                .Deserialize<InterviewReportContent>(JsonSerializerOptions.Web)!;
            Assert.Equal(
                JsonSerializer.Serialize(draft.Content),
                JsonSerializer.Serialize(inputDraft)
            );
            Assert.Equal(
                "Strengths\n\n- Recovery demonstrated.\n\nRisks\n\n- Production deployment gap.",
                refine.GetProperty("previousProposal").GetProperty("summary").GetString()
            );

            const string newSummary = "Use a Decision context: label and one paragraph.";
            const string newFinding = "Use bullets when there are several separate observations.";
            await defaults.SaveAsync(new(1, newSummary, newFinding), Token);
            var stillPending = (
                await resumedConversations.GetLatestConversationAsync(slug, Token)
            )!;
            Assert.Equal(proposal.Id, stillPending.Id);
            Assert.Equal(proposal.Version, stillPending.Version);
            Assert.False(stillPending.IsStale);
            var savedDraft = await reports.GetAsync(slug, Token);
            Assert.Equal(draft.Version, savedDraft.Version);
            Assert.Equal(draft.SourceVersion, savedDraft.SourceVersion);
            Assert.False(savedDraft.IsSourceChanged);
            Assert.Equal(draft.State, savedDraft.State);
            Assert.Equal(draft.Revision, savedDraft.Revision);
            Assert.Equal(draft.LatestCompletion, savedDraft.LatestCompletion);
            Assert.Equal(draft.OverallRating, savedDraft.OverallRating);
            Assert.Equal(draft.ImpressionComment, savedDraft.ImpressionComment);
            Assert.Equal(
                JsonSerializer.Serialize(draft.Sources),
                JsonSerializer.Serialize(savedDraft.Sources)
            );
            Assert.Equal(
                JsonSerializer.Serialize(draft.Content),
                JsonSerializer.Serialize(savedDraft.Content)
            );
            Assert.Equal(
                JsonSerializer.Serialize(published),
                JsonSerializer.Serialize(await publishedReports.GetAsync(slug, publishedId, Token))
            );

            var applied = await resumedConversations.ApplyProposalAsync(
                slug,
                proposal.Id,
                new(draft.Version, proposal.Version),
                Token
            );
            Assert.Equal(callsBeforeGenerate + 2, fixture.InferenceClients.Calls);
            Assert.Equal(
                "Recovery was demonstrated, but the candidate reported no production deployment experience.",
                applied.Content.Summary
            );
            Assert.Equal(
                JsonSerializer.Serialize(finding),
                JsonSerializer.Serialize(Assert.Single(applied.Content.Findings))
            );
            Assert.Equal(InterviewOverallRating.Maybe, applied.OverallRating);
            Assert.Equal(draft.ImpressionComment, applied.ImpressionComment);
            Assert.Equal(draft.Version + 1, applied.Version);
            Assert.Equal(draft.SourceVersion, applied.SourceVersion);
            Assert.Equal(InterviewReportState.Draft, applied.State);
            Assert.Equal(publishedId, applied.LatestCompletion!.Id);
            Assert.Equal(
                JsonSerializer.Serialize(published),
                JsonSerializer.Serialize(await publishedReports.GetAsync(slug, publishedId, Token))
            );

            await conversations.GenerateProposalAsync(slug, new(applied.Version, ""), Token);
            var next = ReadTurn();
            AssertFormats(next, newSummary, newFinding);
            Assert.NotEqual(Override, next.GetProperty("feedback").GetString());
        }
        finally
        {
            fixture.InferenceClients.CreateInterviewReportProposal = null;
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReportFormatTurns_SummaryLayoutWithSavedAndPendingGaps_PreservesOrRejects(
        bool gapsDiffer
    )
    {
        const string savedGap = "Candidate reported no production deployment experience.";
        const string distinctGap = "Candidate reported no on-call incident response experience.";
        const string summary = "Recovery was demonstrated; experience gaps remain.";
        var pendingGap = gapsDiffer ? distinctGap : savedGap;
        var (data, slug) = await PrepareAsync();
        await using var author = fixture.Services(data.Interviewer, data.Data.Organization);
        var reports = author.GetRequiredService<IInterviewReports>();
        var conversations = author.GetRequiredService<IInterviewReportConversations>();
        await author
            .GetRequiredService<IInterviewSessions>()
            .SaveNotesAsync(
                slug,
                new(0, $"Demonstrated recovery. {savedGap} {distinctGap}", []),
                Token
            );
        var draft = await reports.GetAsync(slug, Token);
        var criterion = Assert.Single(draft.Interview.Criteria);
        var finding = new InterviewReportFinding(
            criterion.Slug,
            criterion.Content.Levels[0].Key,
            "Demonstrated recovery.",
            "Experience limits are self-reported.",
            ["general-notes"]
        )
        {
            RequirementGap = savedGap,
        };
        draft = await reports.SaveAsync(
            slug,
            new(
                draft.Version,
                draft.SourceVersion,
                new("Manual summary.", [finding]),
                "",
                draft.Sources
            ),
            Token
        );

        fixture.InferenceClients.CreateInterviewReportProposal = input =>
            input.PreviousProposal is null
                ? new("Pending summary.", [finding with { RequirementGap = pendingGap }])
                : new(
                    summary,
                    [
                        finding with
                        {
                            RequirementGap = gapsDiffer ? $"{savedGap}\n{pendingGap}" : savedGap,
                        },
                    ]
                );
        try
        {
            var pending = await conversations.GenerateProposalAsync(
                slug,
                new(draft.Version, ""),
                Token
            );
            Assert.Equal(pendingGap, Assert.Single(pending.Proposal!.Findings).RequirementGap);
            var request = new RefineInterviewReportProposal(
                draft.Version,
                pending.Version,
                Override,
                InterviewReportRefinementScope.SummaryLayout
            );

            if (!gapsDiffer)
            {
                var refined = await conversations.RefineProposalAsync(
                    slug,
                    pending.Id,
                    request,
                    Token
                );
                Assert.Equal(summary, refined.Proposal!.Summary);
                Assert.Equal(
                    JsonSerializer.Serialize(finding),
                    JsonSerializer.Serialize(Assert.Single(refined.Proposal.Findings))
                );
                return;
            }

            var callsBeforeRefine = fixture.InferenceClients.Calls;
            var problem = await Assert.ThrowsAsync<HiringValidationException>(() =>
                conversations.RefineProposalAsync(slug, pending.Id, request, Token)
            );
            Assert.Equal("hiring.report.layout-conflict", problem.Code);
            Assert.Equal(callsBeforeRefine, fixture.InferenceClients.Calls);

            await using var resumed = fixture.Services(data.Interviewer, data.Data.Organization);
            var resumedConversations = resumed.GetRequiredService<IInterviewReportConversations>();
            var retained = (await resumedConversations.GetLatestConversationAsync(slug, Token))!;
            Assert.Equal(pending.Id, retained.Id);
            Assert.Equal(pending.Version, retained.Version);
            Assert.Equal("review", retained.Status);
            Assert.False(retained.IsStale);
            Assert.Equal(
                JsonSerializer.Serialize(pending.Proposal),
                JsonSerializer.Serialize(retained.Proposal)
            );
            var saved = await resumed.GetRequiredService<IInterviewReports>().GetAsync(slug, Token);
            Assert.Equal(draft.Version, saved.Version);
            Assert.Equal(draft.SourceVersion, saved.SourceVersion);
            Assert.Equal(
                JsonSerializer.Serialize(draft.Content),
                JsonSerializer.Serialize(saved.Content)
            );

            var reconciled = await resumedConversations.RefineProposalAsync(
                slug,
                retained.Id,
                new(saved.Version, retained.Version, "Retain both supported requirement gaps."),
                Token
            );
            Assert.Equal(
                $"{savedGap}\n{pendingGap}",
                Assert.Single(reconciled.Proposal!.Findings).RequirementGap
            );
        }
        finally
        {
            fixture.InferenceClients.CreateInterviewReportProposal = null;
        }
    }

    [Theory]
    [InlineData("Patching was discussed.", false, true)]
    [InlineData("Candidate described patching an internal service.", false, true)]
    [InlineData("Patching was discussed.", true, true)]
    [InlineData("Candidate described patching an internal service.", true, false)]
    [InlineData("", true, false)]
    public async Task ReportFormatTurns_SummaryLayoutWithUnassessedEvidence_PreservesOrRejects(
        string savedEvidence,
        bool savedCitesNote,
        bool conflicts
    )
    {
        const string observed = "Candidate described patching an internal service.";
        const string summary = "Patching was described, not demonstrated.";
        var (data, slug) = await PrepareAsync();
        await using var author = fixture.Services(data.Interviewer, data.Data.Organization);
        var reports = author.GetRequiredService<IInterviewReports>();
        var conversations = author.GetRequiredService<IInterviewReportConversations>();
        await author
            .GetRequiredService<IInterviewSessions>()
            .SaveNotesAsync(slug, new(0, observed, []), Token);
        var draft = await reports.GetAsync(slug, Token);
        var criterion = Assert.Single(draft.Interview.Criteria);
        var pendingFinding = new InterviewReportFinding(
            criterion.Slug,
            null,
            observed,
            "Author noted that this was not a demonstration.",
            ["general-notes"]
        );
        var savedFinding = pendingFinding with
        {
            Evidence = savedEvidence,
            SourceKeys = savedCitesNote ? ["general-notes"] : [],
        };
        draft = await reports.SaveAsync(
            slug,
            new(
                draft.Version,
                draft.SourceVersion,
                new("Manual summary.", [savedFinding]),
                "",
                draft.Sources
            ),
            Token
        );

        // The deterministic response leaves the cited, unassessed finding unchanged on Refine.
        fixture.InferenceClients.CreateInterviewReportProposal = input =>
            new(input.PreviousProposal is null ? "Pending summary." : summary, [pendingFinding]);
        try
        {
            var pending = await conversations.GenerateProposalAsync(
                slug,
                new(draft.Version, ""),
                Token
            );
            var request = new RefineInterviewReportProposal(
                draft.Version,
                pending.Version,
                Override,
                InterviewReportRefinementScope.SummaryLayout
            );
            if (!conflicts)
            {
                var refined = await conversations.RefineProposalAsync(
                    slug,
                    pending.Id,
                    request,
                    Token
                );
                Assert.Equal(summary, refined.Proposal!.Summary);
                Assert.Equal(
                    JsonSerializer.Serialize(pendingFinding),
                    JsonSerializer.Serialize(Assert.Single(refined.Proposal.Findings))
                );
                return;
            }

            var callsBeforeRefine = fixture.InferenceClients.Calls;
            var problem = await Assert.ThrowsAsync<HiringValidationException>(() =>
                conversations.RefineProposalAsync(slug, pending.Id, request, Token)
            );
            Assert.Equal("hiring.report.layout-conflict", problem.Code);
            Assert.Equal(callsBeforeRefine, fixture.InferenceClients.Calls);

            await using var resumed = fixture.Services(data.Interviewer, data.Data.Organization);
            var resumedConversations = resumed.GetRequiredService<IInterviewReportConversations>();
            var retained = (await resumedConversations.GetLatestConversationAsync(slug, Token))!;
            Assert.Equal(pending.Id, retained.Id);
            Assert.Equal(pending.Version, retained.Version);
            Assert.Equal("review", retained.Status);
            Assert.False(retained.IsStale);
            Assert.Equal(
                JsonSerializer.Serialize(pending.Proposal),
                JsonSerializer.Serialize(retained.Proposal)
            );
            var saved = await resumed.GetRequiredService<IInterviewReports>().GetAsync(slug, Token);
            Assert.Equal(draft.Version, saved.Version);
            Assert.Equal(draft.SourceVersion, saved.SourceVersion);
            Assert.Equal(
                JsonSerializer.Serialize(draft.Content),
                JsonSerializer.Serialize(saved.Content)
            );

            var reconciled = await resumedConversations.RefineProposalAsync(
                slug,
                retained.Id,
                new(saved.Version, retained.Version, "Use the cited observation for Evidence."),
                Token
            );
            Assert.Equal(summary, reconciled.Proposal!.Summary);
            Assert.Equal(
                JsonSerializer.Serialize(pendingFinding),
                JsonSerializer.Serialize(Assert.Single(reconciled.Proposal.Findings))
            );
        }
        finally
        {
            fixture.InferenceClients.CreateInterviewReportProposal = null;
        }
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public Task ReportFormatTurns_SummaryLayoutWithSubstantiveJudgments_PreservesOrRejects(
        bool savedAssessed,
        bool pendingAssessed
    ) =>
        CheckLayoutAsync(
            criterion =>
            {
                var level = criterion.Content.Levels[0].Key;
                var pending = new InterviewReportFinding(
                    criterion.Slug,
                    pendingAssessed ? level : null,
                    "Candidate demonstrated recovery.",
                    "Only the recovery example was demonstrated.",
                    ["general-notes"]
                );
                return (pending with { LevelKey = savedAssessed ? level : null }, pending, pending);
            },
            conflicts: savedAssessed != pendingAssessed
        );

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task ReportFormatTurns_SummaryLayoutWithSavedGap_RequiresValidBaselineBeforeInference(
        bool savedCitesNote
    ) =>
        CheckLayoutAsync(
            criterion =>
            {
                var pending = new InterviewReportFinding(criterion.Slug, null, "", "", []);
                var reconciled = pending with
                {
                    RequirementGap = "Candidate reported no production deployment experience.",
                    SourceKeys = ["general-notes"],
                };
                return (
                    reconciled with
                    {
                        SourceKeys = savedCitesNote ? ["general-notes"] : [],
                    },
                    pending,
                    reconciled
                );
            },
            conflicts: !savedCitesNote
        );

    [Theory]
    [InlineData(
        "The rollback was observed.",
        "The rollback was observed. On-call ownership was not verified.",
        true
    )]
    [InlineData("The rollback was observed.", "The rollback was observed.", false)]
    [InlineData("", "On-call ownership was not verified.", false)]
    [InlineData("The rollback was observed.", "", false)]
    public Task ReportFormatTurns_SummaryLayoutWithSavedAndPendingComments_PreservesOrRefuses(
        string savedComment,
        string pendingComment,
        bool conflicts
    ) =>
        CheckLayoutAsync(
            criterion =>
            {
                var pending = new InterviewReportFinding(
                    criterion.Slug,
                    criterion.Content.Levels[0].Key,
                    "Candidate demonstrated recovery.",
                    pendingComment,
                    ["general-notes"]
                );
                var combined =
                    conflicts || savedComment.Length == 0 ? pendingComment : savedComment;
                return (
                    pending with
                    {
                        Comment = savedComment,
                    },
                    pending,
                    pending with
                    {
                        Comment = combined,
                    }
                );
            },
            conflicts
        );

    [Theory]
    [InlineData("I did not assess this criterion.", true, true)]
    [InlineData("I did not assess this criterion.", false, true)]
    [InlineData(" \t", true, false)]
    [InlineData("", false, false)]
    public Task ReportFormatTurns_SummaryLayoutWithCommentOnlyUnassessed_PreservesOrRefuses(
        string unassessedComment,
        bool savedUnassessed,
        bool conflicts
    ) =>
        CheckLayoutAsync(
            criterion =>
            {
                var unassessed = new InterviewReportFinding(
                    criterion.Slug,
                    null,
                    "",
                    unassessedComment,
                    []
                );
                var assessed = new InterviewReportFinding(
                    criterion.Slug,
                    criterion.Content.Levels[0].Key,
                    "Candidate demonstrated recovery.",
                    "The recovery example was demonstrated.",
                    ["general-notes"]
                );
                return savedUnassessed
                    ? (unassessed, assessed, assessed)
                    : (assessed, unassessed, assessed);
            },
            conflicts
        );

    [Theory]
    [InlineData(
        "Demonstrated recovery.",
        "Demonstrated recovery. Reported no production deployment experience.",
        true
    )]
    [InlineData(
        "Reported no production deployment experience.",
        "Reported no production deployment experience.",
        false
    )]
    [InlineData("", "Reported no production deployment experience.", false)]
    public Task ReportFormatTurns_FindingsLayoutWithSavedAndPendingSummaries_PreservesOrRefuses(
        string savedSummary,
        string pendingSummary,
        bool conflicts
    ) =>
        CheckLayoutAsync(
            criterion =>
            {
                var original = new InterviewReportFinding(
                    criterion.Slug,
                    criterion.Content.Levels[0].Key,
                    "Candidate demonstrated recovery.",
                    "",
                    ["general-notes"]
                )
                {
                    RequirementGap = "Candidate reported no production deployment experience.",
                };
                return (
                    original,
                    original,
                    original with
                    {
                        Evidence = "Observation: recovery demonstrated.",
                    }
                );
            },
            conflicts,
            InterviewReportRefinementScope.FindingsLayout,
            savedSummary,
            pendingSummary
        );

    private async Task CheckLayoutAsync(
        Func<
            InterviewCriterion,
            (
                InterviewReportFinding Saved,
                InterviewReportFinding Pending,
                InterviewReportFinding Expected
            )
        > arrange,
        bool conflicts,
        InterviewReportRefinementScope scope = InterviewReportRefinementScope.SummaryLayout,
        string savedSummary = "Manual summary.",
        string pendingSummary = "Pending summary."
    )
    {
        const string summary = "Recovery was demonstrated; only confirmed experience is reported.";
        var findingsOnly = scope == InterviewReportRefinementScope.FindingsLayout;
        var outputSummary = findingsOnly ? pendingSummary : summary;
        var (data, slug) = await PrepareAsync();
        await using var author = fixture.Services(data.Interviewer, data.Data.Organization);
        var reports = author.GetRequiredService<IInterviewReports>();
        var conversations = author.GetRequiredService<IInterviewReportConversations>();
        await author
            .GetRequiredService<IInterviewSessions>()
            .SaveNotesAsync(
                slug,
                new(
                    0,
                    "Candidate demonstrated recovery and reported no production deployment experience.",
                    []
                ),
                Token
            );
        var draft = await reports.GetAsync(slug, Token);
        var (savedFinding, pendingFinding, expectedFinding) = arrange(
            Assert.Single(draft.Interview.Criteria)
        );
        draft = await reports.SaveAsync(
            slug,
            new(
                draft.Version,
                draft.SourceVersion,
                new(savedSummary, [savedFinding]),
                "",
                draft.Sources
            ),
            Token
        );

        fixture.InferenceClients.CreateInterviewReportProposal = input =>
            input.PreviousProposal is null
                ? new(pendingSummary, [pendingFinding])
                : new(
                    outputSummary,
                    [findingsOnly || input.LayoutScope is null ? expectedFinding : pendingFinding]
                );
        try
        {
            var pending = await conversations.GenerateProposalAsync(
                slug,
                new(draft.Version, ""),
                Token
            );
            var request = new RefineInterviewReportProposal(
                draft.Version,
                pending.Version,
                findingsOnly
                    ? "Reformat Evidence as labelled observations. Do not change the summary."
                    : Override,
                scope
            );
            var callsBeforeRefine = fixture.InferenceClients.Calls;
            if (!conflicts)
            {
                var refined = await conversations.RefineProposalAsync(
                    slug,
                    pending.Id,
                    request,
                    Token
                );
                Assert.Equal(callsBeforeRefine + 1, fixture.InferenceClients.Calls);
                Assert.Equal(outputSummary, refined.Proposal!.Summary);
                Assert.Equal(
                    JsonSerializer.Serialize(expectedFinding),
                    JsonSerializer.Serialize(Assert.Single(refined.Proposal.Findings))
                );
                return;
            }

            var error = await Record.ExceptionAsync(() =>
                conversations.RefineProposalAsync(slug, pending.Id, request, Token)
            );
            Assert.Equal(callsBeforeRefine, fixture.InferenceClients.Calls);
            Assert.Equal(
                "hiring.report.layout-conflict",
                Assert.IsType<HiringValidationException>(error).Code
            );

            await using var resumed = fixture.Services(data.Interviewer, data.Data.Organization);
            var resumedConversations = resumed.GetRequiredService<IInterviewReportConversations>();
            var retained = (await resumedConversations.GetLatestConversationAsync(slug, Token))!;
            Assert.Equal(JsonSerializer.Serialize(pending), JsonSerializer.Serialize(retained));
            var saved = await resumed.GetRequiredService<IInterviewReports>().GetAsync(slug, Token);
            Assert.Equal(draft.Version, saved.Version);
            Assert.Equal(draft.SourceVersion, saved.SourceVersion);
            Assert.Equal(
                JsonSerializer.Serialize(draft.Content),
                JsonSerializer.Serialize(saved.Content)
            );

            var reconciled = await resumedConversations.RefineProposalAsync(
                slug,
                retained.Id,
                new(
                    saved.Version,
                    retained.Version,
                    "Reconcile the saved and pending work against the selected notes."
                ),
                Token
            );
            Assert.Equal(callsBeforeRefine + 1, fixture.InferenceClients.Calls);
            Assert.Equal(outputSummary, reconciled.Proposal!.Summary);
            Assert.Equal(
                JsonSerializer.Serialize(expectedFinding),
                JsonSerializer.Serialize(Assert.Single(reconciled.Proposal.Findings))
            );
        }
        finally
        {
            fixture.InferenceClients.CreateInterviewReportProposal = null;
        }
    }

    [Fact]
    public async Task ReportFormatTurns_MissingOrBlankTarget_OmitsOnlyThatDefaultOnCurrentTurn()
    {
        var (data, slug) = await PrepareAsync();
        await using var scope = fixture.Services(data.Data.Owner, data.Data.Organization);
        var defaults = await ConfigureAsync(scope, data.Data.Owner);
        var conversations = scope.GetRequiredService<IInterviewReportConversations>();
        var proposal = await conversations.GenerateProposalAsync(slug, new(0, ""), Token);
        AssertFormats(ReadTurn(), null, null);
        AssertLayoutPolicy();

        await defaults.SaveAsync(new(0, " \n\t", FindingFormat), Token);
        proposal = await conversations.RefineProposalAsync(
            slug,
            proposal.Id,
            new(0, proposal.Version, Override, InterviewReportRefinementScope.SummaryLayout),
            Token
        );
        AssertFormats(ReadTurn(), null, FindingFormat);
        AssertLayoutPolicy();

        await defaults.SaveAsync(new(1, SummaryFormat, " \n"), Token);
        await using var resumed = fixture.Services(data.Data.Owner, data.Data.Organization);
        await resumed
            .GetRequiredService<IInterviewReportConversations>()
            .RefineProposalAsync(
                slug,
                proposal.Id,
                new(0, proposal.Version, "Clarify the summary."),
                Token
            );
        var latest = ReadTurn();
        AssertFormats(latest, SummaryFormat, null);
        Assert.Equal("Clarify the summary.", latest.GetProperty("feedback").GetString());
        Assert.False(latest.TryGetProperty("layoutScope", out _));
        AssertLayoutPolicy();
        Assert.Contains(
            fixture.InferenceClients.Requests.Last(),
            message =>
                message.Role == ChatRole.User
                && message.Text.Contains(Override, StringComparison.Ordinal)
        );
    }

    private async Task<(InterviewSessionTests.Workspace Data, string Slug)> PrepareAsync()
    {
        var data = await new InterviewSessionTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Data.Owner, data.Data.Organization);
        var sessions = scope.GetRequiredService<IInterviewSessions>();
        var session = await sessions.StartAsync(
            data.Data.CaseSlug,
            InterviewSessionTests.Request(data),
            Token
        );
        await sessions.ShareAsync(session.Slug, new(data.PersonId, true, session.Version), Token);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        if (!await permissions.IsAllowedAsync(InterviewContentPermissions.Maintain, Token))
            await permissions.ChangeAsync(
                data.Data.Owner,
                new(InterviewContentPermissions.Maintain, true, 0),
                Token
            );
        await scope
            .GetRequiredService<IInterviewMethods>()
            .SaveOrganizationAsync(new(0, Method), Token);
        return (data, session.Slug);
    }

    private static async Task<IInterviewReportFormatDefaults> ConfigureAsync(
        IServiceProvider scope,
        Guid maintainer
    )
    {
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(
                maintainer,
                new(InterviewReportFormatPermissions.Configure, true, 0),
                Token
            );
        return scope.GetRequiredService<IInterviewReportFormatDefaults>();
    }

    private JsonElement ReadTurn() =>
        JsonSerializer.Deserialize<JsonElement>(
            fixture
                .InferenceClients.Requests.Last()
                .Last(message => message.Role == ChatRole.User)
                .Text
        );

    private void AssertLayoutPolicy()
    {
        var instructions = fixture.InferenceClients.InterviewReportInstructions.Last();
        Assert.NotNull(instructions);
        var policy = instructions.ReplaceLineEndings(" ");
        Assert.Contains(
            "current Feedback first, the target's dedicated format second, and compatible",
            policy
        );
        Assert.Contains("Use only the format defaults in the newest input", policy);
        Assert.Contains("Do not carry a layout override from history into a later turn", policy);
        Assert.Contains("attribution and gaps in either Summary when Summary is in scope", policy);
        Assert.Contains("overallSummaryFormat guides Summary only", policy);
        Assert.Contains(
            "criterionFindingFormat guides only Evidence, Comment and RequirementGap",
            policy
        );
        Assert.Contains(
            "Without criterionFindingFormat, use the ordinary finding layout; Methods guide Summary only",
            policy
        );
    }

    private static void AssertFormats(JsonElement turn, string? summary, string? finding)
    {
        Assert.Equal(
            summary is not null,
            turn.TryGetProperty("overallSummaryFormat", out var summaryFormat)
        );
        Assert.Equal(
            finding is not null,
            turn.TryGetProperty("criterionFindingFormat", out var findingFormat)
        );
        if (summary is not null)
            Assert.Equal(summary, summaryFormat.GetString());
        if (finding is not null)
            Assert.Equal(finding, findingFormat.GetString());
    }
}

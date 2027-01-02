using System.Data.Common;
using System.Text.Json;
using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Gloaming.Conversations.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewMethods;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference.Allowance;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InterviewReportTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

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
        return (data, session.Slug);
    }

    private static SaveInterviewReport Save(InterviewReportDetail report, string summary) =>
        new(
            report.Version,
            report.SourceVersion,
            report.Content with
            {
                Summary = summary,
            },
            report.ImpressionComment,
            report.Sources,
            report.OverallRating
        );

    [Fact]
    public async Task InterviewReport_IndependentAuthors_RetainsPrivateDraftsHistoryAndExplicitSources()
    {
        using var modelCalls = new ModelCallTransactions(fixture);
        var (data, slug) = await PrepareAsync();
        await using (var owner = fixture.Services(data.Data.Owner, data.Data.Organization))
        {
            await owner
                .GetRequiredService<IInterviewSessions>()
                .SaveNotesAsync(slug, new(0, "Organizer secret", []), Token);
            var reports = owner.GetRequiredService<IInterviewReports>();
            var report = await reports.GetAsync(slug, Token);
            Assert.All(report.Content.Findings, finding => Assert.Null(finding.LevelKey));
            await reports.SaveAsync(slug, Save(report, "Organizer assessment secret"), Token);
        }

        Guid noteId = Guid.NewGuid();
        Guid excludedId = Guid.NewGuid();
        await using (var participant = fixture.Services(data.Interviewer, data.Data.Organization))
        {
            await participant
                .GetRequiredService<IInterviewSessions>()
                .SaveNotesAsync(
                    slug,
                    new(
                        0,
                        "Unselected general secret",
                        [
                            new(noteId, "tech", null, null, "Observed a concrete recovery example"),
                            new(excludedId, "tech", null, null, "Unselected observation secret"),
                        ]
                    ),
                    Token
                );
            var reports = participant.GetRequiredService<IInterviewReports>();
            var report = await reports.GetAsync(slug, Token);
            Assert.Equal(0, report.Version);
            Assert.Equal("", report.Content.Summary);
            Assert.Empty((await reports.GetHistoryAsync(slug, new(), Token)).Items);
            report = await reports.SaveAsync(
                slug,
                Save(report, "Participant summary") with
                {
                    ImpressionComment = "My human recommendation",
                    OverallRating = InterviewOverallRating.StrongYes,
                    Sources = new(false, [noteId], "My pasted transcript"),
                },
                Token
            );
            Assert.Equal(1, report.Version);
            var conversations = participant.GetRequiredService<IInterviewReportConversations>();
            Assert.True((await conversations.GetAssistanceStatusAsync(Token)).IsAvailable);
            var conversation = await conversations.GenerateProposalAsync(
                slug,
                new(report.Version, ""),
                Token
            );
            modelCalls.AssertOnlyTheAssistantsOwnOpen();
            Assert.Equal("review", conversation.Status);
            var input = JsonSerializer.Deserialize<InterviewReportDraftInput>(
                fixture
                    .InferenceClients.Requests.Last()
                    .Last(message => message.Role == Microsoft.Extensions.AI.ChatRole.User)
                    .Text!,
                JsonSerializerOptions.Web
            )!;
            Assert.Equal(
                [$"note:{noteId:D}", "transcript"],
                input.Sources.Select(source => source.Key)
            );
            Assert.DoesNotContain(
                "secret",
                JsonSerializer.Serialize(input),
                StringComparison.Ordinal
            );
            Assert.Equal(report.Interview.Criteria.Count, conversation.Proposal!.Findings.Count);
        }

        await using (var participant = fixture.Services(data.Interviewer, data.Data.Organization))
        {
            var conversations = participant.GetRequiredService<IInterviewReportConversations>();
            var conversation = (await conversations.GetLatestConversationAsync(slug, Token))!;
            conversation = await conversations.RefineProposalAsync(
                slug,
                conversation.Id,
                new(1, conversation.Version, "Clarify the summary, preserve uncertainty."),
                Token
            );
            modelCalls.AssertOnlyTheAssistantsOwnOpen();
            Assert.Equal(2, conversation.Messages.Count(message => message.Proposal is not null));
            var report = await conversations.ApplyProposalAsync(
                slug,
                conversation.Id,
                new(1, conversation.Version),
                Token
            );
            Assert.Equal(2, report.Version);
            Assert.Equal("My human recommendation", report.ImpressionComment);
            Assert.Equal(InterviewOverallRating.StrongYes, report.OverallRating);
            Assert.StartsWith("Revised", report.Content.Summary, StringComparison.Ordinal);
            var history = await participant
                .GetRequiredService<IInterviewReports>()
                .GetHistoryAsync(slug, new(), Token);
            Assert.Contains(history.Items, entry => entry.Action == "interview.report-applied");
            Assert.DoesNotContain(
                "Organizer",
                JsonSerializer.Serialize(history),
                StringComparison.Ordinal
            );
            Assert.Equal(
                "applied",
                (await conversations.GetLatestConversationAsync(slug, Token))!.Status
            );
        }

        await using (var owner = fixture.Services(data.Data.Owner, data.Data.Organization))
        {
            var reports = owner.GetRequiredService<IInterviewReports>();
            Assert.Equal(
                "Organizer assessment secret",
                (await reports.GetAsync(slug, Token)).Content.Summary
            );
            Assert.DoesNotContain(
                "Participant",
                JsonSerializer.Serialize(await reports.GetHistoryAsync(slug, new(), Token)),
                StringComparison.Ordinal
            );
            Assert.Null(
                await owner
                    .GetRequiredService<IInterviewReportConversations>()
                    .GetLatestConversationAsync(slug, Token)
            );
        }
    }

    [Fact]
    public async Task Unit_InterviewReportRefinement_AddedEvidenceStartsFreshWorkingHistory()
    {
        var (data, slug) = await PrepareAsync();
        await using var scope = fixture.Services(data.Data.Owner, data.Data.Organization);
        var reports = scope.GetRequiredService<IInterviewReports>();
        var conversations = scope.GetRequiredService<IInterviewReportConversations>();
        var report = await reports.GetAsync(slug, Token);
        const string firstInstruction = "Draft a concise assessment.";
        var proposal = await conversations.GenerateProposalAsync(
            slug,
            new(report.Version, firstInstruction),
            Token
        );
        report = await reports.SaveAsync(
            slug,
            Save(report, "Current working draft") with
            {
                Sources = report.Sources with
                {
                    TranscriptText = "New synthetic supporting evidence.",
                },
            },
            Token
        );
        var before = fixture.InferenceClients.Calls;

        var refined = await conversations.RefineProposalAsync(
            slug,
            proposal.Id,
            new(report.Version, proposal.Version, "Assess the latest selected evidence."),
            Token
        );

        Assert.Equal(proposal.Id, refined.Id);
        Assert.Equal(2, refined.Messages.Count(message => message.Proposal is not null));
        var request = Assert.Single(fixture.InferenceClients.Requests.Skip(before));
        Assert.DoesNotContain(request, message => message.Text?.Contains(firstInstruction) == true);
        var input = JsonSerializer.Deserialize<InterviewReportDraftInput>(
            request.Last(message => message.Role == Microsoft.Extensions.AI.ChatRole.User).Text!,
            JsonSerializerOptions.Web
        )!;
        Assert.Null(input.PreviousProposal);
        Assert.Contains(input.Sources, source => source.Key == "transcript");
    }

    [Fact]
    public async Task InterviewReport_ChangedNotes_RejectsStaleApplyAndSupportsRefinementOrDiscard()
    {
        var (data, slug) = await PrepareAsync();
        await using var scope = fixture.Services(data.Data.Owner, data.Data.Organization);
        var sessions = scope.GetRequiredService<IInterviewSessions>();
        var reports = scope.GetRequiredService<IInterviewReports>();
        var conversations = scope.GetRequiredService<IInterviewReportConversations>();
        await sessions.SaveNotesAsync(slug, new(0, "Initial selected observation", []), Token);
        var initial = await reports.GetAsync(slug, Token);
        var report = await reports.SaveAsync(slug, Save(initial, "Human draft"), Token);
        const string originalInstruction = "Write a first draft for my review.";
        const string resetInstruction = "Use corrected current observations only.";
        var proposal = await conversations.GenerateProposalAsync(
            slug,
            new(report.Version, originalInstruction),
            Token
        );
        var conduct = scope.GetRequiredService<IInterviewSessionConduct>();
        var session = await sessions.GetAsync(slug, Token);
        await conduct.ChangeClockAsync(
            slug,
            new(session.Version, InterviewClockAction.Start, "tech", null),
            Token
        );
        Assert.False((await conversations.GetLatestConversationAsync(slug, Token))!.IsStale);
        await sessions.SaveNotesAsync(
            slug,
            new(1, "Corrected observation after discussion", []),
            Token
        );
        Assert.True((await reports.GetAsync(slug, Token)).IsSourceChanged);
        Assert.True((await conversations.GetLatestConversationAsync(slug, Token))!.IsStale);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            conversations.ApplyProposalAsync(
                slug,
                proposal.Id,
                new(report.Version, proposal.Version),
                Token
            )
        );
        Assert.Equal("Human draft", (await reports.GetAsync(slug, Token)).Content.Summary);
        var callsBeforeScopedRefinement = fixture.InferenceClients.Calls;
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            conversations.RefineProposalAsync(
                slug,
                proposal.Id,
                new(
                    report.Version,
                    proposal.Version,
                    "Use a paragraph.",
                    InterviewReportRefinementScope.SummaryLayout
                ),
                Token
            )
        );
        Assert.Equal(callsBeforeScopedRefinement, fixture.InferenceClients.Calls);
        proposal = await conversations.RefineProposalAsync(
            slug,
            proposal.Id,
            new(report.Version, proposal.Version, resetInstruction),
            Token
        );
        Assert.False(proposal.IsStale);
        var currentRequest = Assert.Single(
            fixture.InferenceClients.Requests.Skip(callsBeforeScopedRefinement)
        );
        var outbound = JsonSerializer.Serialize(currentRequest);
        Assert.DoesNotContain("Initial selected observation", outbound, StringComparison.Ordinal);
        Assert.Contains(
            "Corrected observation after discussion",
            outbound,
            StringComparison.Ordinal
        );
        Assert.DoesNotContain(
            "Initial selected observation",
            JsonSerializer.Serialize(proposal.Proposal),
            StringComparison.Ordinal
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            conversations.RefineProposalAsync(
                slug,
                proposal.Id,
                new(
                    report.Version,
                    proposal.Version,
                    "Use a paragraph.",
                    InterviewReportRefinementScope.SummaryLayout
                ),
                Token
            )
        );
        await using var restored = fixture.Services(data.Data.Owner, data.Data.Organization);
        var resumed = restored.GetRequiredService<IInterviewReportConversations>();
        var savedHead = (await resumed.GetLatestConversationAsync(slug, Token))!;
        Assert.Equal(proposal.Version, savedHead.Version);
        Assert.Contains(savedHead.Messages, message => message.Text == originalInstruction);
        var beforeResume = fixture.InferenceClients.Calls;
        proposal = await resumed.RefineProposalAsync(
            slug,
            savedHead.Id,
            new(report.Version, savedHead.Version, "Polish the current draft."),
            Token
        );
        var resumedRequest = Assert.Single(fixture.InferenceClients.Requests.Skip(beforeResume));
        var resumedMessages = JsonSerializer.Serialize(resumedRequest);
        Assert.DoesNotContain(
            "Initial selected observation",
            resumedMessages,
            StringComparison.Ordinal
        );
        Assert.DoesNotContain(originalInstruction, resumedMessages, StringComparison.Ordinal);
        Assert.Contains(resetInstruction, resumedMessages, StringComparison.Ordinal);
        Assert.Contains(
            "Corrected observation after discussion",
            resumedMessages,
            StringComparison.Ordinal
        );
        Assert.DoesNotContain(
            "Initial selected observation",
            JsonSerializer.Serialize(proposal.Proposal),
            StringComparison.Ordinal
        );
        Assert.Contains(proposal.Messages, message => message.Text == originalInstruction);

        report = await resumed.ApplyProposalAsync(
            slug,
            proposal.Id,
            new(report.Version, proposal.Version),
            Token
        );
        Assert.False(report.IsSourceChanged);
        proposal = await conversations.GenerateProposalAsync(slug, new(report.Version, ""), Token);
        await sessions.SaveNotesAsync(slug, new(2, "A further correction", []), Token);
        Assert.Equal(
            "discarded",
            (
                await conversations.DiscardProposalAsync(
                    slug,
                    proposal.Id,
                    new(proposal.Version),
                    Token
                )
            ).Status
        );
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Unit_InterviewReportResetFailure_PreservesPriorProposalAndCheckpoint(
        bool hitQuota
    )
    {
        var (data, slug) = await PrepareAsync();
        var organization = data.Data.Organization;
        await using var scope = fixture.Services(data.Data.Owner, organization);
        var reports = scope.GetRequiredService<IInterviewReports>();
        var report = await reports.GetAsync(slug, Token);
        var conversations = scope.GetRequiredService<IInterviewReportConversations>();
        var accepted = await conversations.GenerateProposalAsync(
            slug,
            new(report.Version, "Draft assessment"),
            Token
        );
        var revised = await reports.SaveAsync(
            slug,
            Save(report, "Reviewed working draft") with
            {
                Sources = report.Sources with { TranscriptText = "Current synthetic evidence." },
            },
            Token
        );

        var previousBinding = await NativeBindingAsync(scope.GetRequiredService<HiringDbContext>());
        using (var binding = JsonDocument.Parse(previousBinding))
        {
            Assert.All(binding.RootElement.EnumerateArray(), value =>
                Assert.False(string.IsNullOrWhiteSpace(value.GetString()))
            );
        }

        const string failedInstruction = "Refine with selected evidence.";
        var before = fixture.InferenceClients.Calls;
        if (hitQuota)
        {
            await fixture.SetInferenceLimit(organization.ToString("D"), 1, 100000000);
            var quota = await Assert.ThrowsAsync<InferenceAllowanceException>(RefineAsync);
            Assert.Equal("inference.organization-call-limit", quota.Code);
            Assert.Equal(before, fixture.InferenceClients.Calls);
            await fixture.SetInferenceLimit(organization.ToString("D"), 1000, 100000000);
        }
        else
        {
            fixture.InferenceClients.BeforeResponse = _ =>
                throw new HttpRequestException("Synthetic provider failure");
            try
            {
                var failure = await Assert.ThrowsAsync<AuthoringUnavailableException>(RefineAsync);
                Assert.Equal("inference.failed", failure.Code);
                Assert.Equal(before + 1, fixture.InferenceClients.Calls);
            }
            finally
            {
                fixture.InferenceClients.BeforeResponse = null;
            }
        }

        await using var fresh = fixture.Services(data.Data.Owner, organization);
        var reopened = fresh.GetRequiredService<IInterviewReportConversations>();
        var retained = (await reopened.GetLatestConversationAsync(slug, Token))!;
        Assert.Equal(accepted.Id, retained.Id);
        Assert.Equal("review", retained.Status);
        Assert.Equal(accepted.InputVersion, retained.InputVersion);
        Assert.True(retained.IsStale);
        Assert.Equal(
            JsonSerializer.Serialize(accepted.Proposal),
            JsonSerializer.Serialize(retained.Proposal)
        );
        Assert.Single(retained.Messages, message => message.Proposal is not null);
        Assert.Single(retained.Messages, message => message.Text == failedInstruction);
        var current = await fresh.GetRequiredService<IInterviewReports>().GetAsync(slug, Token);
        Assert.Equal(revised.Version, current.Version);
        Assert.Equal("Reviewed working draft", current.Content.Summary);
        Assert.Equal(
            previousBinding,
            await NativeBindingAsync(fresh.GetRequiredService<HiringDbContext>())
        );

        var retried = await reopened.RefineProposalAsync(
            slug,
            retained.Id,
            new(revised.Version, retained.Version, "Retry with the current evidence."),
            Token
        );
        Assert.False(retried.IsStale);
        Assert.Equal(2, retried.Messages.Count(message => message.Proposal is not null));

        Task<string> NativeBindingAsync(HiringDbContext db) =>
            db
                .Database.SqlQuery<string>(
                    $"""
                    SELECT json_build_array(c."CheckpointId", c."NativeSessionId", c."RequestId")::text AS "Value"
                    FROM hiring.interview_report_conversations AS c
                    JOIN hiring.agent_checkpoints AS k
                      ON k.partition_key = {organization.ToString("D")}
                      AND k.conversation_key = {accepted.Id.ToString("D")}
                      AND k.checkpoint_id = c."CheckpointId" AND k.session_id = c."NativeSessionId"
                    WHERE c."OrganizationId" = {organization} AND c."Id" = {accepted.Id} AND c."OwnerId" = {data.Data.Owner}
                    """
                )
                .SingleAsync(Token);

        Task RefineAsync() =>
            conversations.RefineProposalAsync(
                slug,
                accepted.Id,
                new(revised.Version, accepted.Version, failedInstruction),
                Token
            );
    }

    [Fact]
    public async Task InterviewReport_RevokedSharing_DeniesDraftConversationHistoryAndWrites()
    {
        var (data, slug) = await PrepareAsync();
        await using (var participant = fixture.Services(data.Interviewer, data.Data.Organization))
        {
            var reports = participant.GetRequiredService<IInterviewReports>();
            var report = await reports.GetAsync(slug, Token);
            await reports.SaveAsync(slug, Save(report, "Private participant assessment"), Token);
            await participant
                .GetRequiredService<IInterviewReportConversations>()
                .GenerateProposalAsync(slug, new(1, ""), Token);
        }

        await using (var owner = fixture.Services(data.Data.Owner, data.Data.Organization))
        {
            var sessions = owner.GetRequiredService<IInterviewSessions>();
            var session = await sessions.GetAsync(slug, Token);
            await sessions.ShareAsync(slug, new(data.PersonId, false, session.Version), Token);
        }

        await using (var participant = fixture.Services(data.Interviewer, data.Data.Organization))
        {
            var reports = participant.GetRequiredService<IInterviewReports>();
            await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
                reports.GetAsync(slug, Token)
            );
            await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
                reports.GetHistoryAsync(slug, new(), Token)
            );
            await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
                participant
                    .GetRequiredService<IInterviewReportConversations>()
                    .GetLatestConversationAsync(slug, Token)
            );
            await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
                reports.SaveAsync(slug, new(1, "", new("", []), "", new(false, [], "")), Token)
            );
        }
    }

    [Fact]
    public async Task InterviewReport_RepeatedEdits_UpdatesFindingsAndRejectsStaleVersions()
    {
        var (data, slug) = await PrepareAsync();
        await using var scope = fixture.Services(data.Data.Owner, data.Data.Organization);
        var reports = scope.GetRequiredService<IInterviewReports>();
        var initial = await reports.GetAsync(slug, Token);
        var criterion = initial.Interview.Criteria[0];
        var report = await reports.SaveAsync(
            slug,
            Save(initial, "Incomplete draft is allowed") with
            {
                Content = new(
                    "Incomplete draft is allowed",
                    [
                        new(
                            criterion.Slug,
                            criterion.Content.Levels[0].Key,
                            "",
                            "Needs completion",
                            []
                        ),
                    ]
                ),
            },
            Token
        );
        report = await reports.SaveAsync(
            slug,
            Save(report, "Edited again") with
            {
                Content = report.Content with
                {
                    Summary = "Edited again",
                    Findings =
                    [
                        report.Content.Findings[0] with
                        {
                            LevelKey = null,
                            Comment = "Unassessed remains distinct from the lowest level",
                        },
                    ],
                },
            },
            Token
        );
        Assert.Equal(2, report.Version);
        Assert.Null(Assert.Single(report.Content.Findings).LevelKey);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            reports.SaveAsync(slug, Save(initial, "Stale overwrite"), Token)
        );
        Assert.Equal("Edited again", (await reports.GetAsync(slug, Token)).Content.Summary);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterviewReport_IndependentAuthorsOverlap_StoresBothDrafts(bool hasSavedDraft)
    {
        var (data, slug) = await PrepareAsync();
        (Guid UserId, string Name)[] authors =
        [
            (data.Data.Owner, "Organizer"),
            (data.Interviewer, "Participant"),
        ];
        var reports = new List<InterviewReportDetail>();
        foreach (var (userId, name) in authors)
        {
            if (hasSavedDraft)
                Assert.True(
                    await SaveDraftAsync(
                        data,
                        userId,
                        slug,
                        await ReadAsync(data, userId, slug),
                        $"{name} first draft"
                    )
                );

            reports.Add(await ReadAsync(data, userId, slug));
        }

        var meeting = new SaveMeeting(authors.Length);
        var accepted = await meeting.OverlapAsync(
            authors
                .Zip(reports, (author, report) =>
                    SaveDraftAsync(
                        data,
                        author.UserId,
                        slug,
                        report,
                        $"{author.Name} overlapping draft",
                        meeting.Join
                    )
                )
                .ToArray()
        );

        Assert.Empty(meeting.RefusalStates);
        Assert.All(accepted, Assert.True);
        foreach (var (userId, name) in authors)
        {
            var report = await ReadAsync(data, userId, slug);
            Assert.Equal(hasSavedDraft ? 2 : 1, report.Version);
            Assert.Equal($"{name} overlapping draft", report.Content.Summary);
            await AssertHistoryAsync(
                data,
                userId,
                slug,
                hasSavedDraft
                    ? [$"{name} first draft", $"{name} overlapping draft"]
                    : [$"{name} overlapping draft"]
            );
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterviewReport_ConcurrentSameAuthorSaves_AcceptsOneDraftVersion(
        bool hasSavedDraft
    )
    {
        var (data, slug) = await PrepareAsync();
        var author = data.Data.Owner;
        var initial = await ReadAsync(data, author, slug);
        if (hasSavedDraft)
        {
            Assert.True(await SaveDraftAsync(data, author, slug, initial, "First draft"));
            initial = await ReadAsync(data, author, slug);
        }

        string[] summaries = ["First tab", "Second tab"];
        var meeting = new SaveMeeting(summaries.Length);
        var accepted = await meeting.OverlapAsync(
            summaries
                .Select(summary =>
                    SaveDraftAsync(data, author, slug, initial, summary, meeting.Join)
                )
                .ToArray()
        );

        Assert.Single(accepted, stored => stored);
        var winner = summaries[Array.IndexOf(accepted, true)];
        var report = await ReadAsync(data, author, slug);
        Assert.Equal(initial.Version + 1, report.Version);
        Assert.Equal(winner, report.Content.Summary);
        await AssertHistoryAsync(
            data,
            author,
            slug,
            hasSavedDraft ? ["First draft", winner] : [winner]
        );
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task InterviewReport_OwnNotesChangeBeforeLocks_RefusesSave(
        bool hasSavedNotes,
        bool afterSessionLock
    )
    {
        var (data, slug) = await PrepareAsync();
        var author = data.Interviewer;
        if (hasSavedNotes)
            await SaveNotesAsync(0, "Notes the author saw");

        var report = await ReadAsync(data, author, slug);
        var change = new ChangeDuringSave(
            afterSessionLock ? DraftSaveMoment.BeforeNotesLock : DraftSaveMoment.BeforeTransaction,
            () => SaveNotesAsync(hasSavedNotes ? 1 : 0, "Notes from another tab")
        );
        var accepted = await SaveDraftAsync(
            data,
            author,
            slug,
            report,
            "Draft from the old notes",
            services => Intercept(services, change)
        );

        Assert.True(change.IsMade);
        Assert.False(accepted);
        var current = await ReadAsync(data, author, slug);
        Assert.Equal(0, current.Version);
        Assert.Equal("Notes from another tab", current.Notes.GeneralNotes);
        await AssertHistoryAsync(data, author, slug, []);

        async Task SaveNotesAsync(int version, string text)
        {
            await using var scope = fixture.Services(author, data.Data.Organization);
            await scope
                .GetRequiredService<IInterviewSessions>()
                .SaveNotesAsync(slug, new(version, text, []), Token);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterviewReport_MethodChangesBeforeLocks_RefusesSave(bool isPersonal)
    {
        var (data, slug) = await PrepareAsync();
        var author = data.Data.Owner;
        await SaveMethodAsync(0, "Method the author saw");
        var report = await ReadAsync(data, author, slug);
        var change = new ChangeDuringSave(DraftSaveMoment.BeforeTransaction, () =>
            SaveMethodAsync(1, "Method from another tab")
        );
        var accepted = await SaveDraftAsync(
            data,
            author,
            slug,
            report,
            "Draft from the old method",
            services => Intercept(services, change)
        );

        Assert.True(change.IsMade);
        Assert.False(accepted);
        Assert.Equal(0, (await ReadAsync(data, author, slug)).Version);

        async Task SaveMethodAsync(int version, string instructions)
        {
            await using var scope = fixture.Services(author, data.Data.Organization);
            var methods = scope.GetRequiredService<IInterviewMethods>();
            if (isPersonal)
                await methods.SavePersonalAsync(new(version, instructions), Token);
            else
                await methods.SaveOrganizationAsync(new(version, instructions), Token);
        }
    }

    [Fact]
    public async Task InterviewReport_OtherTabRemovesMissingEvidenceDuringSave_RefusesSaveAsConflict()
    {
        var (data, slug) = await PrepareAsync();
        var author = data.Data.Owner;
        var evidenceId = Guid.NewGuid();
        await SaveNotesAsync(0, [new(evidenceId, "tech", null, null, "Selected observation")]);
        var initial = await ReadAsync(data, author, slug);
        Assert.Equal([evidenceId], initial.Sources.EvidenceIds);
        Assert.True(await SaveDraftAsync(data, author, slug, initial, "First draft"));

        // The draft still selects the observation that the notes no longer contain.
        await SaveNotesAsync(1, []);
        var report = await ReadAsync(data, author, slug);
        var change = new ChangeDuringSave(DraftSaveMoment.AfterReportRead, async () =>
            Assert.True(
                await SaveDraftAsync(
                    data,
                    author,
                    slug,
                    report with
                    {
                        Sources = report.Sources with { EvidenceIds = [] },
                    },
                    "Draft without the observation"
                )
            )
        );
        var accepted = await SaveDraftAsync(
            data,
            author,
            slug,
            report,
            "Draft with the observation",
            services => Intercept(services, change)
        );

        Assert.True(change.IsMade);
        Assert.False(accepted);
        var current = await ReadAsync(data, author, slug);
        Assert.Equal(report.Version + 1, current.Version);
        Assert.Empty(current.Sources.EvidenceIds);
        await AssertHistoryAsync(
            data,
            author,
            slug,
            ["First draft", "Draft without the observation"]
        );

        async Task SaveNotesAsync(int version, InterviewEvidence[] evidence)
        {
            await using var scope = fixture.Services(author, data.Data.Organization);
            await scope
                .GetRequiredService<IInterviewSessions>()
                .SaveNotesAsync(slug, new(version, "Own notes", evidence), Token);
        }
    }

    [Fact]
    public async Task InterviewReport_UncommittedClockChange_WaitsAndStoresDraft()
    {
        var (data, slug) = await PrepareAsync();
        var report = await ReadAsync(data, data.Interviewer, slug);
        var hold = new CommitHold();
        var clock = StartClockAsync(data, slug, services => Intercept(services, hold));

        var save = await hold.OverlapAsync(fixture.SetupConnectionString, clock, () =>
            SaveDraftAsync(data, data.Interviewer, slug, report, "Draft during the clock")
        );

        Assert.Equal(InterviewClockStatus.Running, (await clock).Timing.Status);
        Assert.True(await save);
        var current = await ReadAsync(data, data.Interviewer, slug);
        Assert.Equal("Draft during the clock", current.Content.Summary);
        Assert.False(current.IsSourceChanged);
        Assert.Equal(InterviewClockStatus.Running, current.Interview.Timing.Status);
    }

    [Fact]
    public async Task InterviewReport_ClockChangeDuringUncommittedSave_WaitsAndStoresBoth()
    {
        var (data, slug) = await PrepareAsync();
        var report = await ReadAsync(data, data.Interviewer, slug);
        var hold = new CommitHold();
        var save = SaveDraftAsync(
            data,
            data.Interviewer,
            slug,
            report,
            "Draft before the clock",
            services => Intercept(services, hold)
        );

        var clock = await hold.OverlapAsync(fixture.SetupConnectionString, save, () =>
            StartClockAsync(data, slug)
        );

        Assert.True(await save);
        Assert.Equal(InterviewClockStatus.Running, (await clock).Timing.Status);
        var current = await ReadAsync(data, data.Interviewer, slug);
        Assert.Equal("Draft before the clock", current.Content.Summary);
        Assert.False(current.IsSourceChanged);
    }

    [Fact]
    public async Task InterviewReport_UncommittedSharingWithdrawal_WaitsAndFindsNoInterview()
    {
        var (data, slug) = await PrepareAsync();
        var report = await ReadAsync(data, data.Interviewer, slug);
        var hold = new CommitHold();
        var withdrawal = ShareAsync(false, services => Intercept(services, hold));

        var save = await hold.OverlapAsync(fixture.SetupConnectionString, withdrawal, () =>
            SaveDraftAsync(data, data.Interviewer, slug, report, "Draft without access")
        );

        await withdrawal;
        await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() => save);

        // Sharing again shows that the refused save stored nothing.
        await ShareAsync(true);
        Assert.Equal(0, (await ReadAsync(data, data.Interviewer, slug)).Version);
        await AssertHistoryAsync(data, data.Interviewer, slug, []);

        async Task ShareAsync(bool isShared, Action<IServiceCollection>? configureServices = null)
        {
            await using var owner = fixture.Services(
                data.Data.Owner,
                data.Data.Organization,
                configureServices: configureServices
            );
            var sessions = owner.GetRequiredService<IInterviewSessions>();
            var session = await sessions.GetAsync(slug, Token);
            await sessions.ShareAsync(slug, new(data.PersonId, isShared, session.Version), Token);
        }
    }

    [Fact]
    public async Task InterviewReport_PublicationDuringSave_RefusesSaveAndKeepsPublishedResult()
    {
        var (data, slug) = await PrepareAsync();
        var author = data.Data.Owner;
        await using var scope = fixture.Services(author, data.Data.Organization);
        var initial = await ReadAsync(data, author, slug);
        var draft = await scope
            .GetRequiredService<IInterviewReports>()
            .SaveAsync(
                slug,
                Save(initial, "Reviewed assessment") with
                {
                    OverallRating = InterviewOverallRating.StrongYes,
                },
                Token
            );
        var meeting = new SaveMeeting(1);
        var save = SaveDraftAsync(data, author, slug, draft, "Late edit", meeting.Join);
        await meeting.WaitForArrivalsAsync();

        var completions = scope.GetRequiredService<IInterviewReportCompletions>();
        var published = await completions.CompleteAsync(
            slug,
            new(draft.Version, draft.SourceVersion),
            Token
        );
        Assert.False(save.IsCompleted);
        meeting.Release();

        Assert.False(await save);
        var current = await ReadAsync(data, author, slug);
        Assert.Equal(InterviewReportState.Completed, current.State);
        Assert.Equal(published.Version, current.Version);
        Assert.Equal("Reviewed assessment", current.Content.Summary);
        var completion = await completions.GetAsync(slug, published.LatestCompletion!.Id, Token);
        Assert.Equal("Reviewed assessment", completion.Content.Summary);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterviewReport_ApplyDuringSave_RefusesOnlyTheSameAuthor(bool isSameAuthor)
    {
        var (data, slug) = await PrepareAsync();
        var applying = data.Data.Owner;
        var saving = isSameAuthor ? applying : data.Interviewer;
        InterviewReportConversation proposal;
        await using (var scope = fixture.Services(applying, data.Data.Organization))
            proposal = await scope
                .GetRequiredService<IInterviewReportConversations>()
                .GenerateProposalAsync(slug, new(0, ""), Token);

        var report = await ReadAsync(data, saving, slug);
        var meeting = new SaveMeeting(2);
        var accepted = await meeting.OverlapAsync(
            SaveDraftAsync(data, saving, slug, report, "Typed draft", meeting.Join),
            ApplyAsync()
        );

        var saved = await ReadAsync(data, saving, slug);
        var applied = await ReadAsync(data, applying, slug);
        if (isSameAuthor)
        {
            Assert.Single(accepted, stored => stored);
            Assert.Equal(
                accepted[0] ? "Typed draft" : proposal.Proposal!.Summary,
                saved.Content.Summary
            );
        }
        else
        {
            Assert.Empty(meeting.RefusalStates);
            Assert.All(accepted, Assert.True);
            Assert.Equal("Typed draft", saved.Content.Summary);
            Assert.Equal(proposal.Proposal!.Summary, applied.Content.Summary);
        }

        Assert.Equal(1, saved.Version);
        Assert.Equal(1, applied.Version);

        async Task<bool> ApplyAsync()
        {
            await using var scope = fixture.Services(
                applying,
                data.Data.Organization,
                configureServices: meeting.Join
            );
            try
            {
                await scope
                    .GetRequiredService<IInterviewReportConversations>()
                    .ApplyProposalAsync(slug, proposal.Id, new(0, proposal.Version), Token);
                return true;
            }
            catch (HiringConflictException)
            {
                return false;
            }
        }
    }

    private async Task<InterviewReportDetail> ReadAsync(
        InterviewSessionTests.Workspace data,
        Guid author,
        string slug
    )
    {
        await using var scope = fixture.Services(author, data.Data.Organization);
        return await scope.GetRequiredService<IInterviewReports>().GetAsync(slug, Token);
    }

    private async Task<bool> SaveDraftAsync(
        InterviewSessionTests.Workspace data,
        Guid author,
        string slug,
        InterviewReportDetail report,
        string summary,
        Action<IServiceCollection>? configureServices = null
    )
    {
        await using var scope = fixture.Services(
            author,
            data.Data.Organization,
            configureServices: configureServices
        );
        try
        {
            await scope
                .GetRequiredService<IInterviewReports>()
                .SaveAsync(slug, Save(report, summary), Token);
            return true;
        }
        catch (HiringConflictException)
        {
            return false;
        }
    }

    private async Task<InterviewSessionDetail> StartClockAsync(
        InterviewSessionTests.Workspace data,
        string slug,
        Action<IServiceCollection>? configureServices = null
    )
    {
        await using var owner = fixture.Services(
            data.Data.Owner,
            data.Data.Organization,
            configureServices: configureServices
        );
        var session = await owner.GetRequiredService<IInterviewSessions>().GetAsync(slug, Token);
        return await owner
            .GetRequiredService<IInterviewSessionConduct>()
            .ChangeClockAsync(
                slug,
                new(session.Version, InterviewClockAction.Start, "intro", null),
                Token
            );
    }

    /// <summary>Requires exactly one history entry for each accepted save, with its summary.</summary>
    private async Task AssertHistoryAsync(
        InterviewSessionTests.Workspace data,
        Guid author,
        string slug,
        string[] acceptedSummaries
    )
    {
        await using var scope = fixture.Services(author, data.Data.Organization);
        var history = await scope
            .GetRequiredService<IInterviewReports>()
            .GetHistoryAsync(slug, new(), Token);
        Assert.Equal(acceptedSummaries.Length, history.TotalCount);
        Assert.Equal(
            acceptedSummaries,
            history
                .Items.OrderBy(entry => entry.Details.GetProperty("Version").GetInt64())
                .Select(entry =>
                    entry.Details.GetProperty("Content").GetProperty("Summary").GetString()
                )
        );
    }

    private static void Intercept(IServiceCollection services, IInterceptor interceptor) =>
        services.ConfigureDbContext<HiringDbContext>(options =>
            options.AddInterceptors(interceptor)
        );

    private enum DraftSaveMoment
    {
        BeforeTransaction = 1,
        BeforeNotesLock = 2,
        AfterReportRead = 3,
    }

    /// <summary>Commits another change once, at a chosen moment of a draft save.</summary>
    private sealed class ChangeDuringSave(DraftSaveMoment moment, Func<Task> change)
        : DbCommandInterceptor,
            IDbTransactionInterceptor
    {
        internal bool IsMade { get; private set; }

        public async ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(
            DbConnection connection,
            TransactionStartingEventData eventData,
            InterceptionResult<DbTransaction> result,
            CancellationToken cancellationToken = default
        )
        {
            await MakeAtAsync(DraftSaveMoment.BeforeTransaction);
            return result;
        }

        public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default
        )
        {
            if (
                command.CommandText.Contains("hiring.interview_notes", StringComparison.Ordinal)
                && command.CommandText.EndsWith("FOR SHARE", StringComparison.Ordinal)
            )
                await MakeAtAsync(DraftSaveMoment.BeforeNotesLock);

            return result;
        }

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default
        )
        {
            // The save reads the author's method after the current report, and before it loads the
            // report again to change it.
            if (
                eventData.Context?.Database.CurrentTransaction is not null
                && command.CommandText.Contains(
                    "hiring.personal_interview_methods",
                    StringComparison.Ordinal
                )
            )
                await MakeAtAsync(DraftSaveMoment.AfterReportRead);

            return result;
        }

        private async Task MakeAtAsync(DraftSaveMoment current)
        {
            if (current != moment || IsMade)
                return;

            await change();
            IsMade = true;
        }
    }

    /// <summary>Holds a change that is written but not committed until another operation waits for it.</summary>
    private sealed class CommitHold : DbTransactionInterceptor
    {
        private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);
        private readonly TaskCompletionSource<int> written = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        private readonly TaskCompletionSource released = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        public override async ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default
        )
        {
            written.TrySetResult(((NpgsqlConnection)transaction.Connection!).ProcessID);
            await released.Task.WaitAsync(Limit, cancellationToken);
            return result;
        }

        /// <summary>Starts the second operation and returns it after both have ended.</summary>
        internal async Task<Task<T>> OverlapAsync<T>(
            string setupConnectionString,
            Task held,
            Func<Task<T>> startSecond
        )
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(Token);
            deadline.CancelAfter(Limit);
            await using var monitor = new NpgsqlConnection(setupConnectionString);
            await monitor.OpenAsync(deadline.Token);
            await using var query = new NpgsqlCommand(
                """
                SELECT EXISTS (
                    SELECT FROM pg_stat_activity
                    WHERE datname = current_database() AND @blocker = ANY(pg_blocking_pids(pid))
                )
                """,
                monitor
            );
            query.Parameters.AddWithValue("blocker", await written.Task.WaitAsync(deadline.Token));

            var second = startSecond();
            try
            {
                while (await query.ExecuteScalarAsync(deadline.Token) is not true)
                {
                    Assert.False(second.IsCompleted, "The second operation did not wait.");
                    await Task.Delay(TimeSpan.FromMilliseconds(25), deadline.Token);
                }
            }
            finally
            {
                released.TrySetResult();
            }

            await Task.WhenAny(Task.WhenAll(held, second)).WaitAsync(deadline.Token);
            return second;
        }
    }

    [Fact]
    public async Task Unit_SharingRevokedDuringInference_RetainsOnlyAuthorizedPreparation()
    {
        var (data, slug) = await PrepareAsync();
        await using var scope = fixture.Services(data.Data.Owner, data.Data.Organization);
        var db = scope.GetRequiredService<HiringDbContext>();
        var snapshots = await db.Set<AgentHistorySnapshot>().CountAsync(Token);
        var checkpoints = await db.Set<AgentCheckpoint>().CountAsync(Token);
        const string instruction = "Draft my private report.";
        fixture.InferenceClients.BeforeResponse = async _ =>
        {
            await using var owner = fixture.Services(data.Data.Owner, data.Data.Organization);
            var sessions = owner.GetRequiredService<IInterviewSessions>();
            var session = await sessions.GetAsync(slug, Token);
            await sessions.ShareAsync(slug, new(data.PersonId, false, session.Version), Token);
        };
        try
        {
            await using var participant = fixture.Services(
                data.Interviewer,
                data.Data.Organization
            );
            await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
                participant
                    .GetRequiredService<IInterviewReportConversations>()
                    .GenerateProposalAsync(slug, new(0, instruction), Token)
            );
        }
        finally
        {
            fixture.InferenceClients.BeforeResponse = null;
        }

        var retained = await db
            .Database.SqlQuery<string>(
                $"""SELECT json_build_object('id', "Id", 'status', "Status", 'proposal', "ProposalJson", 'checkpoint', "CheckpointId", 'session', "NativeSessionId", 'request', "RequestId")::text AS "Value" FROM hiring.interview_report_conversations WHERE "OrganizationId" = {data.Data.Organization} AND "OwnerId" = {data.Interviewer}"""
            )
            .SingleAsync(Token);
        using var state = JsonDocument.Parse(retained);
        var retainedId = state.RootElement.GetProperty("id").GetGuid();
        Assert.Equal("preparing", state.RootElement.GetProperty("status").GetString());
        foreach (var field in new[] { "proposal", "checkpoint", "session", "request" })
            Assert.Equal(JsonValueKind.Null, state.RootElement.GetProperty(field).ValueKind);
        Assert.Equal(snapshots, await db.Set<AgentHistorySnapshot>().CountAsync(Token));
        Assert.Equal(checkpoints, await db.Set<AgentCheckpoint>().CountAsync(Token));
        var messages = await new EfConversationTranscript<HiringDbContext>(
            db,
            scope.GetRequiredService<IDbContextFactory<HiringDbContext>>(),
            data.Data.Organization.ToString("D"),
            retainedId.ToString("D")
        ).ReadAsync(cancellationToken: Token);
        Assert.Equal(2, messages.Count);
        Assert.Equal("instruction", messages[0].Type);
        using var submitted = JsonDocument.Parse(messages[0].Payload);
        Assert.Equal(instruction, submitted.RootElement.GetProperty("text").GetString());
        Assert.Equal(JsonValueKind.Null, submitted.RootElement.GetProperty("proposal").ValueKind);
        Assert.Equal("activity", messages[1].Type);
        using var preparing = JsonDocument.Parse(messages[1].Payload);
        Assert.Equal("preparing", preparing.RootElement.GetProperty("text").GetString());
        Assert.Equal(JsonValueKind.Null, preparing.RootElement.GetProperty("proposal").ValueKind);
        await using var revoked = fixture.Services(data.Interviewer, data.Data.Organization);
        await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
            revoked
                .GetRequiredService<IInterviewReportConversations>()
                .GetLatestConversationAsync(slug, Token)
        );
        Assert.Null(
            await scope
                .GetRequiredService<IInterviewReportConversations>()
                .GetLatestConversationAsync(slug, Token)
        );
    }

    [Fact]
    public async Task InterviewReportConversation_FailedRefinement_PreservesPreviousProposalAndResumesInFreshScope()
    {
        var (data, slug) = await PrepareAsync();
        InterviewReportConversation conversation;
        await using (var scope = fixture.Services(data.Data.Owner, data.Data.Organization))
        {
            var conversations = scope.GetRequiredService<IInterviewReportConversations>();
            conversation = await conversations.GenerateProposalAsync(slug, new(0, ""), Token);
            var previous = JsonSerializer.Serialize(conversation.Proposal);
            fixture.InferenceClients.BeforeResponse = _ =>
                throw new InvalidOperationException("Injected model failure");
            try
            {
                await Assert.ThrowsAsync<AuthoringUnavailableException>(() =>
                    conversations.RefineProposalAsync(
                        slug,
                        conversation.Id,
                        new(0, conversation.Version, "Refine my summary"),
                        Token
                    )
                );
            }
            finally
            {
                fixture.InferenceClients.BeforeResponse = null;
            }

            conversation = (await conversations.GetLatestConversationAsync(slug, Token))!;
            Assert.Equal(previous, JsonSerializer.Serialize(conversation.Proposal));
            Assert.Contains(conversation.Messages, message => message.Text == "failed");
        }

        await using var fresh = fixture.Services(data.Data.Owner, data.Data.Organization);
        var service = fresh.GetRequiredService<IInterviewReportConversations>();
        conversation = await service.RefineProposalAsync(
            slug,
            conversation.Id,
            new(0, conversation.Version, "Retry using retained context"),
            Token
        );
        Assert.Equal("review", conversation.Status);
        await service.ApplyProposalAsync(
            slug,
            conversation.Id,
            new(0, conversation.Version),
            Token
        );
    }

    [Fact]
    public async Task InterviewReportConversation_RepeatedDeniedInitialAttempts_KeepsOneFailedConversationPerOwnerAndSession()
    {
        var (data, slug) = await PrepareAsync();
        var organization = data.Data.Organization;
        var limitScope = organization.ToString("D");
        await using var owner = fixture.Services(data.Data.Owner, organization);
        var db = owner.GetRequiredService<HiringDbContext>();
        var conversations = owner.GetRequiredService<IInterviewReportConversations>();

        await using var second = fixture.Services(data.Data.Owner, organization);
        var secondSession = await second
            .GetRequiredService<IInterviewSessions>()
            .StartAsync(data.Data.CaseSlug, InterviewSessionTests.Request(data), Token);
        await second
            .GetRequiredService<IInterviewSessions>()
            .ShareAsync(secondSession.Slug, new(data.PersonId, true, secondSession.Version), Token);

        await fixture.SetInferenceLimit(limitScope, 1000, 100000000);
        var successful = await conversations.GenerateProposalAsync(
            slug,
            new(0, "Kept draft"),
            Token
        );
        Assert.Equal("review", successful.Status);

        await fixture.SetInferenceLimit(limitScope, 0, 0);
        try
        {
            await DenyAsync(owner, slug, "First denied attempt");
            await DenyAsync(owner, secondSession.Slug, "Other session attempt");
            await using (var participant = fixture.Services(data.Interviewer, organization))
                await DenyAsync(participant, slug, "Other owner attempt");

            var afterFirst = await ListConversationsAsync(db, organization);
            Assert.Single(afterFirst, x =>
                x.Owner == data.Data.Owner && x.Status == "failed" && x.SessionSlug == slug
            );

            await DenyAsync(owner, slug, "Second denied attempt");
        }
        finally
        {
            await fixture.SetInferenceLimit(limitScope, 1000, 100000000);
        }

        var rows = await ListConversationsAsync(db, organization);
        var failed = Assert.Single(rows, x =>
            x.Owner == data.Data.Owner && x.SessionSlug == slug && x.Status == "failed"
        );
        var earlier = Assert.Single(rows, x =>
            x.Owner == data.Data.Owner && x.SessionSlug == slug && x.Status == "discarded"
        );
        Assert.NotEqual(failed.Id, earlier.Id);
        Assert.Equal("review", Assert.Single(rows, x => x.Id == successful.Id).Status);
        Assert.Single(rows, x =>
            x.Owner == data.Data.Owner
            && x.SessionSlug == secondSession.Slug
            && x.Status == "failed"
        );
        Assert.Single(rows, x =>
            x.Owner == data.Interviewer && x.SessionSlug == slug && x.Status == "failed"
        );

        var retained = await new EfConversationTranscript<HiringDbContext>(
            db,
            owner.GetRequiredService<IDbContextFactory<HiringDbContext>>(),
            organization.ToString("D"),
            failed.Id.ToString("D")
        ).ReadAsync(cancellationToken: Token);
        Assert.Contains(retained, x =>
            x.Payload.Contains("Second denied attempt", StringComparison.Ordinal)
        );
        Assert.DoesNotContain(retained, x =>
            x.Payload.Contains("First denied attempt", StringComparison.Ordinal)
        );

        static async Task DenyAsync(
            IServiceProvider scope,
            string interviewSlug,
            string instruction
        ) =>
            await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
                scope
                    .GetRequiredService<IInterviewReportConversations>()
                    .GenerateProposalAsync(interviewSlug, new(0, instruction), Token)
            );
    }

    [Fact]
    public async Task Unit_FailedRefinement_SurvivesALaterDeniedInitialGenerate()
    {
        var (data, slug) = await PrepareAsync();
        var organization = data.Data.Organization;
        var limitScope = organization.ToString("D");
        await using var owner = fixture.Services(data.Data.Owner, organization);
        var db = owner.GetRequiredService<HiringDbContext>();
        var conversations = owner.GetRequiredService<IInterviewReportConversations>();

        await fixture.SetInferenceLimit(limitScope, 1000, 100000000);
        var kept = await conversations.GenerateProposalAsync(slug, new(0, "Kept draft"), Token);
        await fixture.SetInferenceLimit(limitScope, 0, 0);
        try
        {
            await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
                conversations.RefineProposalAsync(
                    slug,
                    kept.Id,
                    new(0, kept.Version, "Refinement denied by allowance"),
                    Token
                )
            );
            await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
                conversations.GenerateProposalAsync(
                    slug,
                    new(0, "Initial denied by allowance"),
                    Token
                )
            );
        }
        finally
        {
            await fixture.SetInferenceLimit(limitScope, 1000, 100000000);
        }

        var rows = await ListConversationsAsync(db, organization);
        Assert.Equal("review", Assert.Single(rows, x => x.Id == kept.Id).Status);
        Assert.Single(rows, x => x.Status == "failed");
        Assert.DoesNotContain(rows, x => x.Status == "discarded");
        var transcript = await new EfConversationTranscript<HiringDbContext>(
            db,
            owner.GetRequiredService<IDbContextFactory<HiringDbContext>>(),
            organization.ToString("D"),
            kept.Id.ToString("D")
        ).ReadAsync(cancellationToken: Token);
        Assert.Contains(transcript, x =>
            x.Payload.Contains("Refinement denied by allowance", StringComparison.Ordinal)
        );
    }

    private static async Task<List<ConversationRecord>> ListConversationsAsync(
        HiringDbContext db,
        Guid organization
    )
    {
        var rows = await db
            .Database.SqlQuery<string>(
                $"""SELECT c."Id"::text || '|' || c."Status" || '|' || c."OwnerId"::text || '|' || s."Slug" AS "Value" FROM hiring.interview_report_conversations c JOIN hiring.interview_sessions s ON s."OrganizationId" = c."OrganizationId" AND s."Id" = c."SessionId" WHERE c."OrganizationId" = {organization}"""
            )
            .ToListAsync(Token);
        return rows.Select(row => row.Split('|'))
            .Select(x => new ConversationRecord(Guid.Parse(x[0]), x[1], Guid.Parse(x[2]), x[3]))
            .ToList();
    }

    private sealed record ConversationRecord(
        Guid Id,
        string Status,
        Guid Owner,
        string SessionSlug
    );

    [Fact]
    public async Task InterviewReport_FreshScopesAndConcurrentReads_PreservesEvidenceWhenClearingLevel()
    {
        var (data, slug) = await PrepareAsync();
        for (var edit = 0; edit < 3; edit++)
        {
            await using var scope = fixture.Services(data.Interviewer, data.Data.Organization);
            var service = scope.GetRequiredService<IInterviewReports>();
            var report = await service.GetAsync(slug, Token);
            var criterion = report.Interview.Criteria[0];
            var finding = report.Content.Findings[0] with
            {
                LevelKey = edit == 1 ? criterion.Content.Levels[0].Key : null,
                Evidence =
                    edit == 2 ? "Observed a concrete discussion example; limits remain." : "",
            };
            var saved = await service
                .SaveAsync(
                    slug,
                    Save(report, "My independent summary") with
                    {
                        Content = new("My independent summary", [finding]),
                        ImpressionComment = "Human recommendation",
                    },
                    Token
                )
                .WaitAsync(TimeSpan.FromSeconds(10), Token);
            Assert.Equal(edit + 1, saved.Version);
        }

        async Task ReadAsync()
        {
            await using var scope = fixture.Services(data.Interviewer, data.Data.Organization);
            var report = await scope.GetRequiredService<IInterviewReports>().GetAsync(slug, Token);
            Assert.Null(report.Content.Findings[0].LevelKey);
            Assert.Contains(
                "concrete discussion",
                report.Content.Findings[0].Evidence,
                StringComparison.Ordinal
            );
        }

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => ReadAsync()));
    }

    [Fact]
    public async Task InterviewReport_MethodChanges_RequiresRefinementAndKeepsHumanImpression()
    {
        var (data, slug) = await PrepareAsync();
        await using var scope = fixture.Services(data.Data.Owner, data.Data.Organization);
        var methods = scope.GetRequiredService<IInterviewMethods>();
        await methods.SaveOrganizationAsync(
            new(0, "Assessment summaries use Observations and Gaps sections."),
            Token
        );
        await methods.SavePersonalAsync(new(0, "My private method uses concise bullets."), Token);
        var reports = scope.GetRequiredService<IInterviewReports>();
        var report = await reports.GetAsync(slug, Token);
        Assert.Contains(
            "Observations",
            report.Methods.OrganizationInstructions,
            StringComparison.Ordinal
        );
        report = await reports.SaveAsync(
            slug,
            Save(report, "My initial summary") with
            {
                OverallRating = InterviewOverallRating.StrongYes,
                ImpressionComment = "I value the reasoning, but need gaps to remain visible.",
            },
            Token
        );
        var conversations = scope.GetRequiredService<IInterviewReportConversations>();
        var proposal = await conversations.GenerateProposalAsync(
            slug,
            new(report.Version, ""),
            Token
        );
        var input = JsonSerializer.Deserialize<InterviewReportDraftInput>(
            fixture
                .InferenceClients.Requests.Last()
                .Last(message => message.Role == Microsoft.Extensions.AI.ChatRole.User)
                .Text!,
            JsonSerializerOptions.Web
        )!;
        Assert.Equal(InterviewOverallRating.StrongYes, input.OverallRating);
        Assert.Equal(report.ImpressionComment, input.ImpressionComment);
        Assert.Contains(
            "private method",
            input.Methods.PersonalInstructions,
            StringComparison.Ordinal
        );
        await methods.SavePersonalAsync(
            new(1, "Use a short narrative and an explicit gaps section."),
            Token
        );
        Assert.True((await conversations.GetLatestConversationAsync(slug, Token))!.IsStale);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            conversations.ApplyProposalAsync(
                slug,
                proposal.Id,
                new(report.Version, proposal.Version),
                Token
            )
        );
        proposal = await conversations.RefineProposalAsync(
            slug,
            proposal.Id,
            new(report.Version, proposal.Version, "Use the updated summary method."),
            Token
        );
        var result = await conversations.ApplyProposalAsync(
            slug,
            proposal.Id,
            new(report.Version, proposal.Version),
            Token
        );
        Assert.Equal(InterviewOverallRating.StrongYes, result.OverallRating);
        Assert.Equal(report.ImpressionComment, result.ImpressionComment);

        await using var participant = fixture.Services(data.Interviewer, data.Data.Organization);
        var independent = await participant
            .GetRequiredService<IInterviewReports>()
            .GetAsync(slug, Token);
        Assert.Contains(
            "Observations",
            independent.Methods.OrganizationInstructions,
            StringComparison.Ordinal
        );
        Assert.Equal("", independent.Methods.PersonalInstructions);
    }
}

using System.Text.Json;
using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InterviewReportCompletionTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<(
        InterviewSessionTests.Workspace Data,
        string Slug,
        InterviewReportDetail Report
    )> PrepareAsync()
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
        await sessions.SaveNotesAsync(session.Slug, new(0, "Original private source", []), Token);
        var reports = scope.GetRequiredService<IInterviewReports>();
        var draft = await reports.GetAsync(session.Slug, Token);
        var saved = await reports.SaveAsync(
            session.Slug,
            new(
                draft.Version,
                draft.SourceVersion,
                draft.Content with
                {
                    Summary = "My completed assessment summary",
                    Findings = draft
                        .Content.Findings.Select(finding => new InterviewReportFinding(
                            finding.CriterionSlug,
                            finding.LevelKey,
                            finding.Evidence,
                            finding.Comment,
                            ["general-notes"]
                        )
                        {
                            RequirementGap = finding.RequirementGap,
                        })
                        .ToArray(),
                },
                "Private impression",
                draft.Sources with
                {
                    TranscriptText = "Private transcript",
                },
                InterviewOverallRating.StrongYes
            ),
            Token
        );
        return (data, session.Slug, saved);
    }

    [Fact]
    public async Task InterviewReportCompletion_RevisionAndLaterSourceChanges_PreservesImmutablePublishedResults()
    {
        var (data, slug, draft) = await PrepareAsync();
        await using var owner = fixture.Services(data.Data.Owner, data.Data.Organization);
        var reports = owner.GetRequiredService<IInterviewReports>();
        var completions = owner.GetRequiredService<IInterviewReportCompletions>();
        var conversations = owner.GetRequiredService<IInterviewReportConversations>();
        var pending = await conversations.GenerateProposalAsync(
            slug,
            new(draft.Version, ""),
            Token
        );
        var completed = await completions.CompleteAsync(
            slug,
            new(draft.Version, draft.SourceVersion),
            Token
        );
        Assert.Equal(InterviewReportState.Completed, completed.State);
        Assert.Equal(1, completed.Revision);
        Assert.All(completed.Content.Findings, finding => Assert.Null(finding.LevelKey));
        var firstId = completed.LatestCompletion!.Id;
        var first = await completions.GetAsync(slug, firstId, Token);
        Assert.Equal("My completed assessment summary", first.Content.Summary);
        Assert.Contains(
            first.Content.Findings,
            finding => finding.SourceKeys.Contains("general-notes")
        );
        Assert.Equal(InterviewOverallRating.StrongYes, first.OverallRating);
        Assert.Contains(first.Sources, source => source.Text == "Original private source");
        var saveError = await Assert.ThrowsAsync<HiringValidationException>(() =>
            reports.SaveAsync(
                slug,
                new(
                    completed.Version,
                    completed.SourceVersion,
                    completed.Content,
                    completed.ImpressionComment,
                    completed.Sources,
                    completed.OverallRating
                ),
                Token
            )
        );
        Assert.Equal("hiring.report.completed", saveError.Code);
        var calls = fixture.InferenceClients.Calls;
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            conversations.GenerateProposalAsync(slug, new(completed.Version, ""), Token)
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            conversations.ApplyProposalAsync(
                slug,
                pending.Id,
                new(completed.Version, pending.Version),
                Token
            )
        );
        await conversations.DiscardProposalAsync(slug, pending.Id, new(pending.Version), Token);
        await owner
            .GetRequiredService<IInterviewSessions>()
            .SaveNotesAsync(slug, new(1, "Changed private source", []), Token);
        Assert.True((await reports.GetAsync(slug, Token)).IsSourceChanged);
        Assert.Contains(
            (await completions.GetAsync(slug, firstId, Token)).Sources,
            source => source.Text == "Original private source"
        );
        var revision = await completions.StartRevisionAsync(slug, new(completed.Version), Token);
        Assert.Equal(InterviewReportState.Draft, revision.State);
        Assert.Equal(2, revision.Revision);
        Assert.Equal(
            JsonSerializer.Serialize(first.Content),
            JsonSerializer.Serialize(revision.Content)
        );
        revision = await reports.SaveAsync(
            slug,
            new(
                revision.Version,
                revision.SourceVersion,
                revision.Content with
                {
                    Summary = "Revised assessment",
                },
                revision.ImpressionComment,
                revision.Sources,
                InterviewOverallRating.No
            ),
            Token
        );
        var second = await completions.CompleteAsync(
            slug,
            new(revision.Version, revision.SourceVersion),
            Token
        );
        Assert.NotEqual(firstId, second.LatestCompletion!.Id);
        var original = await completions.GetAsync(slug, firstId, Token);
        Assert.Equal(
            JsonSerializer.Serialize(first.Content),
            JsonSerializer.Serialize(original.Content)
        );
        Assert.Equal(InterviewOverallRating.StrongYes, original.OverallRating);
        var list = await completions.ListAsync(slug, new(0, 1), Token);
        Assert.Equal(2, list.TotalCount);
        Assert.Equal(2, Assert.Single(list.Items).Revision);
        Assert.Equal(
            firstId,
            Assert.Single((await completions.ListAsync(slug, new(1, 1), Token)).Items).Id
        );
        Assert.Contains(
            (await reports.GetHistoryAsync(slug, new(), Token)).Items,
            entry => entry.Action == "interview.report-completed"
        );
        await using var participant = fixture.Services(data.Interviewer, data.Data.Organization);
        var privateCompletions = participant.GetRequiredService<IInterviewReportCompletions>();
        Assert.Empty((await privateCompletions.ListAsync(slug, new(), Token)).Items);
        await Assert.ThrowsAsync<InterviewReportCompletionNotFoundException>(() =>
            privateCompletions.GetAsync(slug, firstId, Token)
        );
        var published = participant.GetRequiredService<IInterviewPublishedReports>();
        var shared = await published.GetAsync(slug, firstId, Token);
        Assert.Equal(first.Content.Summary, shared.Content.Summary);
        Assert.Equal(data.Data.Owner, shared.AuthorId);
        Assert.False(string.IsNullOrWhiteSpace(shared.AuthorName));
        Assert.Equal(InterviewOverallRating.StrongYes, shared.OverallRating);
        Assert.All(shared.Content.Findings, finding => Assert.Empty(finding.SourceKeys));
        var sharedJson = JsonSerializer.Serialize(shared);
        Assert.DoesNotContain("Private impression", sharedJson);
        Assert.DoesNotContain("Private transcript", sharedJson);
        Assert.DoesNotContain("Original private source", sharedJson);
        Assert.DoesNotContain("ImpressionComment", sharedJson);
        Assert.DoesNotContain("Methods", sharedJson);
        Assert.DoesNotContain("SourceVersion", sharedJson);
        var publishedVersions = await published.ListAsync(slug, new(0, 1), Token);
        Assert.Equal(2, publishedVersions.TotalCount);
        Assert.Equal(2, Assert.Single(publishedVersions.Items).Revision);
        Assert.Empty(
            (await participant.GetRequiredService<IInterviewReports>().GetAsync(slug, Token))
                .Content
                .Summary
        );

        await completions.StartRevisionAsync(slug, new(second.Version), Token);
        Assert.Equal(2, (await published.ListAsync(slug, new(), Token)).TotalCount);
        Assert.Equal(
            "Revised assessment",
            (await published.GetAsync(slug, second.LatestCompletion.Id, Token)).Content.Summary
        );

        var otherData = await new InterviewSessionTests(fixture).PrepareAsync();
        var outsiderAccount = await fixture.Account(Guid.NewGuid().ToString());
        var outsiderEmail = $"{Guid.NewGuid():N}@example.test";
        var invite = await owner
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(outsiderEmail, Token);
        await using (var recipient = fixture.Services(outsiderAccount.Id, null, outsiderEmail))
        {
            await recipient
                .GetRequiredService<IOrganizationInvitations>()
                .AcceptAsync(invite.Token, Token);
        }

        await using var outsider = fixture.Services(outsiderAccount.Id, data.Data.Organization);
        await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
            outsider.GetRequiredService<IInterviewPublishedReports>().ListAsync(slug, new(), Token)
        );
        await using var otherOrganization = fixture.Services(
            otherData.Data.Owner,
            otherData.Data.Organization
        );
        await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
            otherOrganization
                .GetRequiredService<IInterviewPublishedReports>()
                .GetAsync(slug, firstId, Token)
        );

        var sessions = owner.GetRequiredService<IInterviewSessions>();
        var unrelatedSession = await sessions.StartAsync(
            data.Data.CaseSlug,
            InterviewSessionTests.Request(data),
            Token
        );
        await Assert.ThrowsAsync<InterviewReportCompletionNotFoundException>(() =>
            owner
                .GetRequiredService<IInterviewPublishedReports>()
                .GetAsync(unrelatedSession.Slug, firstId, Token)
        );
        var session = await sessions.GetAsync(slug, Token);
        await sessions.ShareAsync(slug, new(data.PersonId, false, session.Version), Token);
        await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
            published.ListAsync(slug, new(), Token)
        );
        await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
            published.GetAsync(slug, firstId, Token)
        );
        var database = owner.GetRequiredService<HiringDbContext>();
        var denied = await Assert.ThrowsAsync<PostgresException>(() =>
            database.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE hiring.interview_report_completions SET \"Summary\" = 'tampered' WHERE \"Id\" = {firstId}",
                Token
            )
        );
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, denied.SqlState);
    }

    [Fact]
    public async Task InterviewReportCompletion_ConcurrentCompletion_RecordsExactlyOneVersion()
    {
        var (data, slug, draft) = await PrepareAsync();
        async Task<bool> Complete()
        {
            await using var scope = fixture.Services(data.Data.Owner, data.Data.Organization);
            try
            {
                await scope
                    .GetRequiredService<IInterviewReportCompletions>()
                    .CompleteAsync(slug, new(draft.Version, draft.SourceVersion), Token);
                return true;
            }
            catch (HiringConflictException)
            {
                return false;
            }
        }

        var outcomes = await Task.WhenAll(Complete(), Complete());
        Assert.Single(outcomes, outcome => outcome);
        await using var verify = fixture.Services(data.Data.Owner, data.Data.Organization);
        Assert.Single(
            (
                await verify
                    .GetRequiredService<IInterviewReportCompletions>()
                    .ListAsync(slug, new(), Token)
            ).Items
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Unit_InferenceFinishesAfterReportCompletion_RetainsFailedTurnWithoutNewProposalOrNativeState(
        bool refinement
    )
    {
        var (data, slug, draft) = await PrepareAsync();
        await using var inference = fixture.Services(data.Data.Owner, data.Data.Organization);
        var conversations = inference.GetRequiredService<IInterviewReportConversations>();
        var original = refinement
            ? await conversations.GenerateProposalAsync(slug, new(draft.Version, ""), Token)
            : null;
        var db = inference.GetRequiredService<HiringDbContext>();
        var snapshots = await db.Set<AgentHistorySnapshot>().CountAsync(Token);
        var checkpoints = await db.Set<AgentCheckpoint>().CountAsync(Token);
        var priorHead = original is null
            ? null
            : await db
                .Database.SqlQuery<string>(
                    $"""SELECT json_build_array("CheckpointId", "NativeSessionId", "RequestId")::text AS "Value" FROM hiring.interview_report_conversations WHERE "OrganizationId" = {data.Data.Organization} AND "Id" = {original.Id} AND "OwnerId" = {data.Data.Owner}"""
                )
                .SingleAsync(Token);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.InferenceClients.BeforeResponse = async token =>
        {
            entered.TrySetResult();
            await release.Task.WaitAsync(token);
        };
        try
        {
            const string instruction = "Help draft my report before completion.";
            var generation = original is null
                ? conversations.GenerateProposalAsync(slug, new(draft.Version, instruction), Token)
                : conversations.RefineProposalAsync(
                    slug,
                    original.Id,
                    new(draft.Version, original.Version, instruction),
                    Token
                );
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(20), Token);
            await using var completing = fixture.Services(data.Data.Owner, data.Data.Organization);
            var completed = await completing
                .GetRequiredService<IInterviewReportCompletions>()
                .CompleteAsync(slug, new(draft.Version, draft.SourceVersion), Token);
            release.TrySetResult();
            var error = await Assert.ThrowsAsync<HiringValidationException>(() => generation);
            Assert.Equal("hiring.report.completed", error.Code);
            var retained = await completing
                .GetRequiredService<IInterviewReportConversations>()
                .GetLatestConversationAsync(slug, Token);
            Assert.NotNull(retained);
            Assert.Single(
                retained.Messages,
                message => message.Role == "user" && message.Text == instruction
            );
            Assert.Equal("failed", retained.Messages[^1].Text);
            Assert.Equal(original is null ? "failed" : "review", retained.Status);
            Assert.Equal(
                JsonSerializer.Serialize(original?.Proposal),
                JsonSerializer.Serialize(retained.Proposal)
            );
            Assert.Equal(
                original is null ? 0 : 1,
                retained.Messages.Count(message => message.Proposal is not null)
            );
            var persisted = completing.GetRequiredService<HiringDbContext>();
            Assert.Equal(snapshots, await persisted.Set<AgentHistorySnapshot>().CountAsync(Token));
            Assert.Equal(checkpoints, await persisted.Set<AgentCheckpoint>().CountAsync(Token));
            var retainedHead = await persisted
                .Database.SqlQuery<string>(
                    $"""SELECT json_build_array("CheckpointId", "NativeSessionId", "RequestId")::text AS "Value" FROM hiring.interview_report_conversations WHERE "OrganizationId" = {data.Data.Organization} AND "Id" = {retained.Id} AND "OwnerId" = {data.Data.Owner}"""
                )
                .SingleAsync(Token);
            if (priorHead is null)
            {
                using var head = JsonDocument.Parse(retainedHead);
                Assert.All(
                    head.RootElement.EnumerateArray(),
                    value => Assert.Equal(JsonValueKind.Null, value.ValueKind)
                );
            }
            else
                Assert.Equal(priorHead, retainedHead);
            if (original is not null)
                Assert.Equal(original.Id, retained.Id);
            Assert.Equal(
                JsonSerializer.Serialize(draft.Content),
                JsonSerializer.Serialize(completed.Content)
            );
        }
        finally
        {
            release.TrySetResult();
            fixture.InferenceClients.BeforeResponse = null;
        }
    }

    [Fact]
    public async Task InterviewReportCompletion_UnreviewedChangedSources_RefusesCompletion()
    {
        var (data, slug, draft) = await PrepareAsync();
        await using var scope = fixture.Services(data.Data.Owner, data.Data.Organization);
        await scope
            .GetRequiredService<IInterviewSessions>()
            .SaveNotesAsync(slug, new(1, "Changed source", []), Token);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            scope
                .GetRequiredService<IInterviewReportCompletions>()
                .CompleteAsync(slug, new(draft.Version, draft.SourceVersion), Token)
        );
        var current = await scope.GetRequiredService<IInterviewReports>().GetAsync(slug, Token);
        var completed = await scope
            .GetRequiredService<IInterviewReportCompletions>()
            .CompleteAsync(slug, new(current.Version, current.SourceVersion), Token);
        Assert.Equal(InterviewReportState.Completed, completed.State);
    }
}

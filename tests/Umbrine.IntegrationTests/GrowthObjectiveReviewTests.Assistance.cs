using System.Data.Common;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.ObjectiveAssistance;
using Umbrine.Growth.Persistence;
using Umbrine.Inference.Allowance;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthObjectiveReviewTests
{
    [Fact]
    public async Task ObjectiveAssistance_RefineAndSelectApply_RestoresNativeHistoryAndPreservesOtherFields()
    {
        using var modelCalls = new ModelCallTransactions(fixture);
        var setup = await AssistanceSetupAsync();
        ObjectiveAssistanceConversation conversation;
        await using (var scope = fixture.Services(setup.Owner, setup.Organization.Id))
            conversation = await scope
                .GetRequiredService<IMyObjectiveAssistance>()
                .GenerateAsync(
                    setup.Objective.Slug,
                    ObjectiveAssistanceKind.Objective,
                    new("Private drafting instruction", setup.Objective.Version),
                    Token
                );
        var calls = fixture.InferenceClients.Calls;
        modelCalls.AssertOnlyTheAssistantsOwnOpen();
        await using var fresh = fixture.Services(setup.Owner, setup.Organization.Id);
        var service = fresh.GetRequiredService<IMyObjectiveAssistance>();
        var restored = await service.LatestAsync(
            setup.Objective.Slug,
            ObjectiveAssistanceKind.Objective,
            Token
        );
        Assert.Equal(conversation.Id, restored!.Id);
        conversation = await service.RefineAsync(
            setup.Objective.Slug,
            conversation.Id,
            new(
                "Refine only the practical activity",
                conversation.Version,
                setup.Objective.Version
            ),
            Token
        );
        modelCalls.AssertOnlyTheAssistantsOwnOpen();
        Assert.Equal(2, conversation.Messages.Count(x => x.Role == "user"));
        Assert.Contains("rollback", conversation.Proposal!.Objective!.Activities);
        await service.ApplyAsync(
            setup.Objective.Slug,
            conversation.Id,
            new(
                conversation.Version,
                conversation.SourceKey,
                [ObjectiveAssistanceField.Activities],
                false
            ),
            Token
        );
        var objective = await fresh
            .GetRequiredService<IMyRoadmap>()
            .GetObjectiveAsync(setup.Objective.Slug, Token);
        Assert.Equal(setup.Objective.Content.Title, objective.Content.Title);
        Assert.Equal(
            setup.Objective.Content.EvidenceExpectations,
            objective.Content.EvidenceExpectations
        );
        Assert.Equal(
            JsonSerializer.Serialize(setup.Objective.Content.Progress),
            JsonSerializer.Serialize(objective.Content.Progress)
        );
        Assert.Equal(setup.Objective.Content.Requirements, objective.Content.Requirements);
        Assert.Equal(calls + 1, fixture.InferenceClients.Calls); // Apply must never invoke inference.
        await using var reviewer = fixture.Services(setup.Reviewer, setup.Organization.Id);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            reviewer
                .GetRequiredService<IMyObjectiveAssistance>()
                .LatestAsync(objective.Slug, ObjectiveAssistanceKind.Objective, Token)
        );
        Assert.Empty(
            await reviewer
                .GetRequiredService<IAssignedObjectiveAssistance>()
                .ResultsAsync(objective.Slug, Token)
        );
    }

    [Fact]
    public async Task ObjectiveAssistance_CompletionAndSubmittedCoverage_RetainsExactSourcesAndNoHumanDecision()
    {
        var setup = await AssistanceSetupAsync();
        var agreed = await AgreeAsync(setup);
        await using var own = fixture.Services(setup.Owner, setup.Organization.Id);
        var reviews = own.GetRequiredService<IMyObjectiveReviews>();
        var draft = await reviews.SaveClaimDraftAsync(
            setup.Objective.Slug,
            new("Theory only", ["note"], 0),
            Token
        );
        var service = own.GetRequiredService<IMyObjectiveAssistance>();
        var conversation = await service.GenerateAsync(
            setup.Objective.Slug,
            ObjectiveAssistanceKind.Completion,
            new("Private coverage request", setup.Objective.Version),
            Token
        );
        Assert.All(conversation.Proposal!.Coverage, item =>
            Assert.NotEqual(CoverageOutcome.Supported, item.Outcome)
        );
        await service.ApplyAsync(
            setup.Objective.Slug,
            conversation.Id,
            new(conversation.Version, conversation.SourceKey, [], true),
            Token
        );
        var unchanged = await reviews.GetAsync(setup.Objective.Slug, Token);
        Assert.Equal(ObjectiveReviewStatus.Agreed, unchanged.Status);
        Assert.Empty(unchanged.Submissions);
        var report = Assert.Single(await service.ResultsAsync(setup.Objective.Slug, Token));
        Assert.Equal("Theory only", report.Source.Description);
        Assert.Empty(report.Result.Narrative);
        Assert.NotEmpty(conversation.Proposal!.Narrative);
        Assert.DoesNotContain("Private coverage request", JsonSerializer.Serialize(report));
        Assert.False(report.IsOutdated);
        conversation = await service.GenerateAsync(
            setup.Objective.Slug,
            ObjectiveAssistanceKind.Completion,
            new("Help describe progress", setup.Objective.Version),
            Token
        );
        await service.ApplyAsync(
            setup.Objective.Slug,
            conversation.Id,
            new(
                conversation.Version,
                conversation.SourceKey,
                [ObjectiveAssistanceField.Narrative],
                false
            ),
            Token
        );
        var prepared = await reviews.GetAsync(setup.Objective.Slug, Token);
        Assert.Contains("human verification", prepared.ClaimDraft.Description);
        Assert.Empty(prepared.Submissions);
        var preparedCheck = await service.GenerateAsync(
            setup.Objective.Slug,
            ObjectiveAssistanceKind.Completion,
            new("Check the prepared description", setup.Objective.Version),
            Token
        );
        await service.ApplyAsync(
            setup.Objective.Slug,
            preparedCheck.Id,
            new(preparedCheck.Version, preparedCheck.SourceKey, [], true),
            Token
        );
        var submitted = await reviews.SubmitClaimAsync(
            setup.Objective.Slug,
            new(prepared.Version, prepared.ClaimDraft.Version, setup.Objective.Version),
            Token
        );
        Assert.False(
            (await service.ResultsAsync(setup.Objective.Slug, Token))
                .Single(x => x.Source.Description == prepared.ClaimDraft.Description)
                .IsOutdated
        );
        await using var reviewer = fixture.Services(setup.Reviewer, setup.Organization.Id);
        var checks = reviewer.GetRequiredService<IAssignedObjectiveAssistance>();
        conversation = await checks.GenerateAsync(
            setup.Objective.Slug,
            new("Review submitted claim", setup.Objective.Version),
            Token
        );
        // Current, unsubmitted employee edits must not enter the specialist's source dependencies.
        await reviews.SaveClaimDraftAsync(
            setup.Objective.Slug,
            new("Unsubmitted private revision", ["note"], prepared.ClaimDraft.Version),
            Token
        );
        var roadmap = own.GetRequiredService<IMyRoadmap>();
        await roadmap.SaveObjectiveAsync(
            setup.Objective.Slug,
            new(
                setup.Objective.Content with
                {
                    Progress =
                    [
                        new(
                            "note",
                            new(2026, 11, 1),
                            "Later corrected note",
                            [new("Changed", null, "Later evidence")]
                        ),
                    ],
                },
                setup.Objective.Version
            ),
            Token
        );
        var latest = await checks.LatestAsync(setup.Objective.Slug, Token);
        Assert.False(latest!.IsOutdated);
        // Refinement also depends on the immutable submission, not the newer employee draft version.
        conversation = await checks.RefineAsync(
            setup.Objective.Slug,
            conversation.Id,
            new("Refine the submitted-claim check", conversation.Version, setup.Objective.Version),
            Token
        );
        var applied = await checks.ApplyAsync(
            setup.Objective.Slug,
            conversation.Id,
            new(
                conversation.Version,
                conversation.SourceKey,
                [ObjectiveAssistanceField.Narrative],
                true
            ),
            Token
        );
        Assert.NotNull(applied.ReviewComment);
        var assignedReport = (await checks.ResultsAsync(setup.Objective.Slug, Token)).Single(x =>
            x.Kind == ObjectiveAssistanceKind.SubmittedClaim
        );
        Assert.Equal(submitted.CurrentSubmissionId, assignedReport.Source.SubmissionId);
        Assert.Empty(assignedReport.Result.Narrative);
        Assert.Equal(
            "original evidence",
            assignedReport.Source.Progress[0].Evidence[0].SuppliedText
        );
        var pending = await reviews.GetAsync(setup.Objective.Slug, Token);
        Assert.Equal(ObjectiveReviewStatus.ClaimPending, pending.Status);
        Assert.Empty(pending.Decisions);
        Assert.Equal(3, (await service.ResultsAsync(setup.Objective.Slug, Token)).Count);
        await DecideAsync(setup, setup.Reviewer, pending, false, [], []);
        Assert.False(
            (await checks.ResultsAsync(setup.Objective.Slug, Token))
                .Single(x => x.Kind == ObjectiveAssistanceKind.SubmittedClaim)
                .IsOutdated
        );
    }

    [Fact]
    public async Task ObjectiveAssistance_AttachAfterFailedRefinement_PreservesCommittedProposalPromptVersion()
    {
        const string proposalPromptVersion = "coverage-test-retained-revision";
        var setup = await AssistanceSetupAsync();
        await AgreeAsync(setup);
        var slug = setup.Objective.Slug;
        var organizationId = setup.Organization.Id;
        ObjectiveAssistanceConversation proposal;
        await using (var author = fixture.Services(setup.Owner, organizationId))
        {
            await author
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(
                    setup.Replacement,
                    new(GrowthPermissions.ViewAssignedRoadmaps, true, 0),
                    Token
                );
            await author
                .GetRequiredService<IMentoringAssignments>()
                .ChangeAsync(
                    setup.Person.Slug,
                    new(setup.Replacement, RoadmapParticipantKind.Reader, true, 0),
                    Token
                );

            var service = author.GetRequiredService<IMyObjectiveAssistance>();
            var initial = await service.GenerateAsync(
                slug,
                ObjectiveAssistanceKind.Completion,
                new("Check completion", setup.Objective.Version),
                Token
            );
            proposal = await service.RefineAsync(
                slug,
                initial.Id,
                new("Refine the coverage check", initial.Version, setup.Objective.Version),
                Token
            );
        }

        // Model an already-committed proposal from a different prompt revision, not a different schema.
        await using (var connection = new Npgsql.NpgsqlConnection(fixture.SetupConnectionString))
        {
            await connection.OpenAsync(Token);
            await using var command = new Npgsql.NpgsqlCommand(
                """
                UPDATE growth.conversation_entries
                SET payload = jsonb_set(payload::jsonb, '{promptVersion}', to_jsonb(@version::text), false)::text
                WHERE partition_key = @organization AND conversation_key = @conversation
                  AND id = @id AND type = 'proposal' AND schema_version = 1
                  AND payload::jsonb ? 'promptVersion'
                """,
                connection
            );
            command.Parameters.AddWithValue("version", proposalPromptVersion);
            command.Parameters.AddWithValue("organization", organizationId.ToString("D"));
            command.Parameters.AddWithValue("conversation", proposal.Id.ToString("D"));
            command.Parameters.AddWithValue(
                "id",
                proposal.Messages.Last(x => x.Role == "assistant").Id
            );
            Assert.Equal(1, await command.ExecuteNonQueryAsync(Token));
        }

        fixture.InferenceClients.BeforeResponse = _ =>
            throw new Umbrine.Inference.InferenceException(
                Umbrine.Inference.InferenceFailure.Provider
            );
        try
        {
            await using var author = fixture.Services(setup.Owner, organizationId);
            await Assert.ThrowsAsync<ObjectiveAssistanceUnavailableException>(() =>
                author
                    .GetRequiredService<IMyObjectiveAssistance>()
                    .RefineAsync(
                        slug,
                        proposal.Id,
                        new("Later failed attempt", proposal.Version, setup.Objective.Version),
                        Token
                    )
            );
        }
        finally
        {
            fixture.InferenceClients.BeforeResponse = null;
        }

        await using var fresh = fixture.Services(setup.Owner, organizationId);
        var assistance = fresh.GetRequiredService<IMyObjectiveAssistance>();
        var retained = await assistance.LatestAsync(
            slug,
            ObjectiveAssistanceKind.Completion,
            Token
        );
        Assert.NotNull(retained);
        Assert.Equal(
            ("activity", "failed"),
            (retained.Messages[^1].Role, retained.Messages[^1].Text)
        );
        Assert.Equal(2, retained.Messages.Count(x => x.Role == "assistant"));
        var calls = fixture.InferenceClients.Calls;
        await assistance.ApplyAsync(
            slug,
            retained.Id,
            new(retained.Version, retained.SourceKey, [], true),
            Token
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);

        await using var reader = fixture.Services(setup.Replacement, organizationId);
        var report = Assert.Single(
            await reader
                .GetRequiredService<ISharedObjectiveAssistance>()
                .ResultsAsync(setup.Person.Slug, slug, Token)
        );
        Assert.Equal(proposalPromptVersion, report.PromptVersion);
    }

    [Fact]
    public async Task ObjectiveAssistance_SourceChangesAndHandover_RejectStaleOrRevokedApplication()
    {
        var setup = await AssistanceSetupAsync();
        await using var own = fixture.Services(setup.Owner, setup.Organization.Id);
        var service = own.GetRequiredService<IMyObjectiveAssistance>();
        var conversation = await service.GenerateAsync(
            setup.Objective.Slug,
            ObjectiveAssistanceKind.Objective,
            new("Draft activities", setup.Objective.Version),
            Token
        );
        var objective = await own.GetRequiredService<IMyRoadmap>()
            .SaveObjectiveAsync(
                setup.Objective.Slug,
                new(
                    setup.Objective.Content with
                    {
                        Title = "Protected manual title",
                    },
                    setup.Objective.Version
                ),
                Token
            );
        Assert.True(
            (
                await service.LatestAsync(objective.Slug, ObjectiveAssistanceKind.Objective, Token)
            )!.IsOutdated
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            service.ApplyAsync(
                objective.Slug,
                conversation.Id,
                new(
                    conversation.Version,
                    conversation.SourceKey,
                    [ObjectiveAssistanceField.Title],
                    false
                ),
                Token
            )
        );
        // Recover in a new scope after the rolled-back application transaction.
        var agreed = await AgreeCurrentAsync(setup, objective);
        var pending = await SubmitAsync(setup, agreed, "Theory only");
        await using var reviewer = fixture.Services(setup.Reviewer, setup.Organization.Id);
        var checks = reviewer.GetRequiredService<IAssignedObjectiveAssistance>();
        conversation = await checks.GenerateAsync(
            objective.Slug,
            new("Check exact submission", objective.Version),
            Token
        );
        await ReplaceAssessorAsync(setup, setup.Replacement);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            checks.LatestAsync(objective.Slug, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            checks.ApplyAsync(
                objective.Slug,
                conversation.Id,
                new(conversation.Version, conversation.SourceKey, [], true),
                Token
            )
        );
    }

    [Fact]
    public async Task ObjectiveAssistance_ProviderTurnAllowsManualWrites_ChangedSourcesPreventApply()
    {
        var setup = await AssistanceSetupAsync();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.InferenceClients.BeforeResponse = async token =>
        {
            entered.TrySetResult();
            await release.Task.WaitAsync(token);
        };
        try
        {
            await using var generating = fixture.Services(setup.Owner, setup.Organization.Id);
            var task = generating
                .GetRequiredService<IMyObjectiveAssistance>()
                .GenerateAsync(
                    setup.Objective.Slug,
                    ObjectiveAssistanceKind.Objective,
                    new("Draft work", setup.Objective.Version),
                    Token
                );
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), Token);
            await using var editing = fixture.Services(setup.Owner, setup.Organization.Id);
            var manual = await editing
                .GetRequiredService<IMyRoadmap>()
                .SaveObjectiveAsync(
                    setup.Objective.Slug,
                    new(
                        setup.Objective.Content with
                        {
                            Activities = "Protected newer work",
                        },
                        setup.Objective.Version
                    ),
                    Token
                )
                .WaitAsync(TimeSpan.FromSeconds(5), Token);
            release.TrySetResult();
            var conversation = await task;
            Assert.True(conversation.IsOutdated);
            await using var fresh = fixture.Services(setup.Owner, setup.Organization.Id);
            await Assert.ThrowsAsync<GrowthConflictException>(() =>
                fresh
                    .GetRequiredService<IMyObjectiveAssistance>()
                    .ApplyAsync(
                        manual.Slug,
                        conversation.Id,
                        new(
                            conversation.Version,
                            conversation.SourceKey,
                            [ObjectiveAssistanceField.Activities],
                            false
                        ),
                        Token
                    )
            );
        }
        finally
        {
            release.TrySetResult();
            fixture.InferenceClients.BeforeResponse = null;
        }
    }

    [Fact]
    public async Task ObjectiveAssistance_ExhaustedAllowance_LeavesManualPlanningAndSubmissionUsable()
    {
        var setup = await AssistanceSetupAsync();
        await fixture.SetInferenceLimit(setup.Organization.Id.ToString("D"), 0, 0);
        await using var own = fixture.Services(setup.Owner, setup.Organization.Id);
        var service = own.GetRequiredService<IMyObjectiveAssistance>();
        Assert.False(
            (
                await service.StatusAsync(
                    setup.Objective.Slug,
                    ObjectiveAssistanceKind.Objective,
                    Token
                )
            ).Available
        );
        await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
            service.GenerateAsync(
                setup.Objective.Slug,
                ObjectiveAssistanceKind.Objective,
                new("Draft work", setup.Objective.Version),
                Token
            )
        );
        await using var fresh = fixture.Services(setup.Owner, setup.Organization.Id);
        var objective = await fresh
            .GetRequiredService<IMyRoadmap>()
            .SaveObjectiveAsync(
                setup.Objective.Slug,
                new(
                    setup.Objective.Content with
                    {
                        Title = "Manual work",
                    },
                    setup.Objective.Version
                ),
                Token
            );
        var agreed = await AgreeCurrentAsync(setup, objective);
        Assert.Equal(
            ObjectiveReviewStatus.ClaimPending,
            (await SubmitAsync(setup, agreed, "Manually prepared claim")).Status
        );
    }

    [Fact]
    public async Task ObjectiveAssistance_AttachedReportsAndClosure_ExposeOnlyAppliedSourcesAndRejectFurtherWrites()
    {
        var setup = await AssistanceSetupAsync();
        await AgreeAsync(setup);
        await using var own = fixture.Services(setup.Owner, setup.Organization.Id);
        await own.GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(
                setup.Replacement,
                new(GrowthPermissions.ViewAssignedRoadmaps, true, 0),
                Token
            );
        await own.GetRequiredService<IMentoringAssignments>()
            .ChangeAsync(
                setup.Person.Slug,
                new(setup.Replacement, RoadmapParticipantKind.Reader, true, 0),
                Token
            );
        var service = own.GetRequiredService<IMyObjectiveAssistance>();
        var conversation = await service.GenerateAsync(
            setup.Objective.Slug,
            ObjectiveAssistanceKind.Completion,
            new("Private instructions must stay private", setup.Objective.Version),
            Token
        );
        await using var reader = fixture.Services(setup.Replacement, setup.Organization.Id);
        var shared = reader.GetRequiredService<ISharedObjectiveAssistance>();
        Assert.Empty(await shared.ResultsAsync(setup.Person.Slug, setup.Objective.Slug, Token));
        await service.ApplyAsync(
            setup.Objective.Slug,
            conversation.Id,
            new(conversation.Version, conversation.SourceKey, [], true),
            Token
        );
        var report = Assert.Single(
            await shared.ResultsAsync(setup.Person.Slug, setup.Objective.Slug, Token)
        );
        Assert.DoesNotContain("Private instructions", JsonSerializer.Serialize(report));
        var db = own.GetRequiredService<GrowthDbContext>();
        var entry = db
            .ChangeTracker.Entries()
            .Single(x => x.Metadata.ClrType.Name == "ObjectiveAssistanceResultRow");
        entry.Property("SourceKey").CurrentValue = "tampered";
        await using (await db.Database.BeginTransactionAsync(Token))
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(Token));

        entry.State = EntityState.Unchanged;
        var roadmap = own.GetRequiredService<IMyRoadmap>();
        var plan = (await roadmap.GetAsync(Token)).Roadmap!;
        await roadmap.CloseAsync(plan.Id, plan.Version, Token);
        Assert.False(
            (
                await service.StatusAsync(
                    setup.Objective.Slug,
                    ObjectiveAssistanceKind.Completion,
                    Token
                )
            ).CanGenerate
        );
        Assert.Single(await shared.ResultsAsync(setup.Person.Slug, setup.Objective.Slug, Token));
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            service.GenerateAsync(
                setup.Objective.Slug,
                ObjectiveAssistanceKind.Completion,
                new("Late generation", setup.Objective.Version),
                Token
            )
        );
        await using var fresh = fixture.Services(setup.Owner, setup.Organization.Id);
        var retained = await fresh
            .GetRequiredService<IMyObjectiveAssistance>()
            .LatestAsync(setup.Objective.Slug, ObjectiveAssistanceKind.Completion, Token);
        Assert.Equal("applied", retained!.Status);
        await using var connection = new Npgsql.NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new Npgsql.NpgsqlCommand(
            "UPDATE growth.objective_assistance_results SET \"SourceKey\" = 'tampered' WHERE FALSE",
            connection
        );
        var denied = await Assert.ThrowsAsync<Npgsql.PostgresException>(() =>
            command.ExecuteNonQueryAsync(Token)
        );
        Assert.Equal(Npgsql.PostgresErrorCodes.InsufficientPrivilege, denied.SqlState);
    }

    [Fact]
    public async Task ObjectiveAssistance_ConcurrentRefinementAndProviderFailure_PreservesCommittedNativeHead()
    {
        var setup = await AssistanceSetupAsync();
        ObjectiveAssistanceConversation initial;
        await using (var scope = fixture.Services(setup.Owner, setup.Organization.Id))
            initial = await scope
                .GetRequiredService<IMyObjectiveAssistance>()
                .GenerateAsync(
                    setup.Objective.Slug,
                    ObjectiveAssistanceKind.Objective,
                    new("Initial proposal", setup.Objective.Version),
                    Token
                );
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.InferenceClients.BeforeResponse = async token =>
        {
            entered.TrySetResult();
            await release.Task.WaitAsync(token);
            throw new Umbrine.Inference.InferenceException(
                Umbrine.Inference.InferenceFailure.Provider
            );
        };
        try
        {
            await using var first = fixture.Services(setup.Owner, setup.Organization.Id);
            var pending = first
                .GetRequiredService<IMyObjectiveAssistance>()
                .RefineAsync(
                    setup.Objective.Slug,
                    initial.Id,
                    new("Failed refinement", initial.Version, setup.Objective.Version),
                    Token
                );
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), Token);
            await using var second = fixture.Services(setup.Owner, setup.Organization.Id);
            await Assert.ThrowsAsync<GrowthConflictException>(() =>
                second
                    .GetRequiredService<IMyObjectiveAssistance>()
                    .RefineAsync(
                        setup.Objective.Slug,
                        initial.Id,
                        new("Overlapping refinement", initial.Version, setup.Objective.Version),
                        Token
                    )
            );
            release.TrySetResult();
            await Assert.ThrowsAsync<ObjectiveAssistanceUnavailableException>(() => pending);
        }
        finally
        {
            release.TrySetResult();
            fixture.InferenceClients.BeforeResponse = null;
        }

        await using var fresh = fixture.Services(setup.Owner, setup.Organization.Id);
        var service = fresh.GetRequiredService<IMyObjectiveAssistance>();
        var retained = await service.LatestAsync(
            setup.Objective.Slug,
            ObjectiveAssistanceKind.Objective,
            Token
        );
        Assert.Equal(initial.Version + 1, retained!.Version);
        Assert.Equal("review", retained.Status);
        Assert.NotNull(retained.Proposal);
        Assert.Equal(
            ["Initial proposal", "Failed refinement"],
            retained.Messages.Where(x => x.Role == "user").Select(x => x.Text)
        );
        Assert.Equal(
            ("activity", "failed"),
            (retained.Messages[^1].Role, retained.Messages[^1].Text)
        );
        var recovered = await service.RefineAsync(
            setup.Objective.Slug,
            initial.Id,
            new("Refine after recovery", retained.Version, setup.Objective.Version),
            Token
        );
        Assert.Equal(3, recovered.Messages.Count(x => x.Role == "user"));
    }

    [Fact]
    public async Task ObjectiveAssistance_DeniedGeneration_RecordsOneFailedConversation()
    {
        var setup = await AssistanceSetupAsync();
        await fixture.SetInferenceLimit(setup.Organization.Id.ToString("D"), 0, 0);
        await using (var scope = fixture.Services(setup.Owner, setup.Organization.Id))
            await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
                scope
                    .GetRequiredService<IMyObjectiveAssistance>()
                    .GenerateAsync(
                        setup.Objective.Slug,
                        ObjectiveAssistanceKind.Objective,
                        new("Draft work", setup.Objective.Version),
                        Token
                    )
            );

        await using var fresh = fixture.Services(setup.Owner, setup.Organization.Id);
        var failed = (
            await fresh
                .GetRequiredService<IMyObjectiveAssistance>()
                .LatestAsync(setup.Objective.Slug, ObjectiveAssistanceKind.Objective, Token)
        )!;
        Assert.Equal("failed", failed.Status);
        Assert.Null(failed.Proposal);
        Assert.Equal(
            [("user", "Draft work"), ("activity", "failed")],
            failed.Messages.Select(x => (x.Role, x.Text))
        );

        await using var connection = new Npgsql.NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var query = new Npgsql.NpgsqlCommand(
            """
            SELECT count(*) FROM growth.objective_assistance_conversations
            WHERE "OrganizationId" = @organization
            """,
            connection
        );
        query.Parameters.AddWithValue("organization", setup.Organization.Id);
        Assert.Equal(1L, await query.ExecuteScalarAsync(Token));
    }

    [Fact]
    public async Task ObjectiveAssistance_PermissionRevokedDuringFailingGeneration_SkipsFailureWrites()
    {
        var setup = await AssistanceSetupAsync();

        await RevokeDuringFailingTurnAsync<AccessDeniedException>(setup, assistant =>
            assistant.GenerateAsync(
                setup.Objective.Slug,
                ObjectiveAssistanceKind.Objective,
                new("Draft work", setup.Objective.Version),
                Token
            )
        );

        await using var fresh = fixture.Services(setup.Owner, setup.Organization.Id);
        var abandoned = (
            await fresh
                .GetRequiredService<IMyObjectiveAssistance>()
                .LatestAsync(setup.Objective.Slug, ObjectiveAssistanceKind.Objective, Token)
        )!;
        Assert.Equal("preparing", abandoned.Status);
        Assert.Null(abandoned.Proposal);
        Assert.Equal([("user", "Draft work")], abandoned.Messages.Select(x => (x.Role, x.Text)));
    }

    [Fact]
    public async Task ObjectiveAssistance_PermissionRevokedDuringFailingRefinement_SkipsFailureWrites()
    {
        var setup = await AssistanceSetupAsync();
        ObjectiveAssistanceConversation usable;
        await using (var scope = fixture.Services(setup.Owner, setup.Organization.Id))
            usable = await scope
                .GetRequiredService<IMyObjectiveAssistance>()
                .GenerateAsync(
                    setup.Objective.Slug,
                    ObjectiveAssistanceKind.Objective,
                    new("Initial proposal", setup.Objective.Version),
                    Token
                );

        await RevokeDuringFailingTurnAsync<AccessDeniedException>(setup, assistant =>
            assistant.RefineAsync(
                setup.Objective.Slug,
                usable.Id,
                new("Failed refinement", usable.Version, setup.Objective.Version),
                Token
            )
        );

        await using var fresh = fixture.Services(setup.Owner, setup.Organization.Id);
        var retained = (
            await fresh
                .GetRequiredService<IMyObjectiveAssistance>()
                .LatestAsync(setup.Objective.Slug, ObjectiveAssistanceKind.Objective, Token)
        )!;
        Assert.Equal(usable.Id, retained.Id);
        Assert.Equal("review", retained.Status);
        Assert.Equal(usable.Version, retained.Version);
        Assert.Equal(
            usable.Messages.Select(x => (x.Role, x.Text)),
            retained.Messages.Select(x => (x.Role, x.Text))
        );
    }

    [Fact]
    public async Task ObjectiveAssistance_LockedAndPermissionRevokedDuringFailingRefinement_ReportsConflictWithoutWrites()
    {
        var setup = await AssistanceSetupAsync();
        ObjectiveAssistanceConversation usable;
        await using (var scope = fixture.Services(setup.Owner, setup.Organization.Id))
            usable = await scope
                .GetRequiredService<IMyObjectiveAssistance>()
                .GenerateAsync(
                    setup.Objective.Slug,
                    ObjectiveAssistanceKind.Objective,
                    new("Initial proposal", setup.Objective.Version),
                    Token
                );

        await using (var competing = new Npgsql.NpgsqlConnection(fixture.SetupConnectionString))
        {
            await competing.OpenAsync(Token);
            await using var competingTransaction = await competing.BeginTransactionAsync(Token);
            await using var rowLock = new Npgsql.NpgsqlCommand(
                """
                SELECT "Id" FROM growth.objective_assistance_conversations
                WHERE "Id" = @conversation FOR UPDATE
                """,
                competing,
                competingTransaction
            );
            rowLock.Parameters.AddWithValue("conversation", usable.Id);

            await RevokeDuringFailingTurnAsync<GrowthConflictException>(
                setup,
                assistant =>
                    assistant.RefineAsync(
                        setup.Objective.Slug,
                        usable.Id,
                        new("Failed refinement", usable.Version, setup.Objective.Version),
                        Token
                    ),
                new AfterRollback(async token =>
                    Assert.Equal(usable.Id, await rowLock.ExecuteScalarAsync(token))
                )
            );
        }

        await using var fresh = fixture.Services(setup.Owner, setup.Organization.Id);
        var retained = (
            await fresh
                .GetRequiredService<IMyObjectiveAssistance>()
                .LatestAsync(setup.Objective.Slug, ObjectiveAssistanceKind.Objective, Token)
        )!;
        Assert.Equal(usable.Id, retained.Id);
        Assert.Equal("review", retained.Status);
        Assert.Equal(usable.Version, retained.Version);
        Assert.Equal(
            usable.Messages.Select(x => (x.Role, x.Text)),
            retained.Messages.Select(x => (x.Role, x.Text))
        );
    }

    // Lets a competing request act after the failed turn releases its row lock, before the failure is recorded.
    private sealed class AfterRollback(Func<CancellationToken, Task> action)
        : DbTransactionInterceptor
    {
        public override Task TransactionRolledBackAsync(
            DbTransaction transaction,
            TransactionEndEventData eventData,
            CancellationToken cancellationToken = default
        ) => action(cancellationToken);
    }

    // Revokes own-roadmap access before the provider fails, then restores it for inspection.
    private async Task RevokeDuringFailingTurnAsync<TError>(
        Setup setup,
        Func<IMyObjectiveAssistance, Task> operation,
        params IInterceptor[] interceptors
    )
        where TError : Exception
    {
        await using var administrator = fixture.Services(setup.Owner, setup.Organization.Id);
        var grants = administrator.GetRequiredService<IBusinessPermissions>();
        fixture.InferenceClients.BeforeResponse = async token =>
        {
            await grants.ChangeAsync(
                setup.Owner,
                new(GrowthPermissions.ManageOwnRoadmap, false, 1),
                token
            );
            throw new Umbrine.Inference.InferenceException(
                Umbrine.Inference.InferenceFailure.Provider
            );
        };
        try
        {
            await using var scope = fixture.Services(
                setup.Owner,
                setup.Organization.Id,
                configureServices: services =>
                    services.AddDbContext<GrowthDbContext>(options =>
                        options.AddInterceptors(interceptors)
                    )
            );
            await Assert.ThrowsAsync<TError>(() =>
                operation(scope.GetRequiredService<IMyObjectiveAssistance>())
            );
        }
        finally
        {
            fixture.InferenceClients.BeforeResponse = null;
        }

        await grants.ChangeAsync(
            setup.Owner,
            new(GrowthPermissions.ManageOwnRoadmap, true, 2),
            Token
        );
    }

    private async Task<Setup> AssistanceSetupAsync()
    {
        var setup = await SetupAsync();
        await fixture.SetInferenceLimit(setup.Organization.Id.ToString("D"), 1000, 100000000);
        return setup;
    }

    private Task<ObjectiveReviewDetail> AgreeCurrentAsync(
        Setup setup,
        RoadmapObjectiveDetail objective
    ) => AgreeAsync(setup with { Objective = objective });
}

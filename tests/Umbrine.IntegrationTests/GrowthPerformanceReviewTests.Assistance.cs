using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Inference.Allowance;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task ReviewAssistance_Consolidation_DraftsCompleteHumanFindingsWithoutConfirmingLevels()
    {
        var s = await SetupAsync();
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var review = await StartAsync(s);
        await AssessAsync(s, review.Id, Content(s, "Observed the full practical exercise"));
        await using var scope = fixture.Services(s.Hr, s.Organization);
        var reviews = scope.GetRequiredService<IPerformanceReviews>();
        review = await reviews.GetAsync(review.Id, Token);
        var assistant = scope.GetRequiredService<IPerformanceReviewAssistance>();
        var draft = await assistant.GenerateAsync(
            review.Id,
            new(
                ReviewAssistanceKind.Consolidation,
                null,
                "Draft the complete result from the submitted observations",
                review.Version
            ),
            Token
        );
        var proposal = draft.Proposal!;
        Assert.Equal(review.Skills.Count, proposal.Contribution!.Skills.Count);
        Assert.Contains(
            "Observed the full practical exercise",
            proposal.Contribution.Skills[0].Narrative
        );
        Assert.All(proposal.Contribution.Skills, finding =>
            Assert.Equal(ReviewLevelDecision.Retain, finding.LevelDecision)
        );
        Assert.Throws<InvalidOperationException>(() =>
            Umbrine.Growth.PerformanceReviews.Assistance.ReviewDraftAgent.Validate(
                proposal with
                {
                    Contribution = proposal.Contribution with { Skills = [] },
                },
                new(ReviewAssistanceKind.Consolidation, null, "Complete result", review, [], [])
            )
        );
        review = await assistant.AdoptAsync(
            review.Id,
            draft.Id,
            new(draft.Version, review.Version),
            Token
        );
        Assert.Equal(PerformanceReviewState.Consolidating, review.State);
        Assert.Equal(review.Skills.Count, review.Consolidation!.Content.Skills.Count);
        Assert.Empty(
            await scope.GetRequiredService<IConfirmedSkillLevels>().ListAsync(s.Person.Id, Token)
        );
    }

    [Fact]
    public async Task ReviewAssistance_RepeatedDeniedGeneration_SupersedesOnlyMatchingFailures()
    {
        var s = await SetupAsync();
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var review = await StartAsync(s);
        var p = review.Participants.Single(x => x.Person.UserId == s.First);
        var peer = review.Participants.Single(x => x.Person.UserId == s.Second);
        await SaveAsync(s, s.First, review.Id, p.Id, Content(s, "Saved human assessment"));
        await using var scope = fixture.Services(s.First, s.Organization);
        var assistant = scope.GetRequiredService<IPerformanceReviewAssistance>();
        var request = new GenerateReviewDraft(
            ReviewAssistanceKind.Contribution,
            p.Id,
            "Draft my assessment",
            review.Version
        );
        var usable = await assistant.GenerateAsync(review.Id, request, Token);
        var calls = fixture.InferenceClients.Calls;

        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 0, 0);
        await DenyAsync(
            s.Second,
            request with
            {
                ParticipantId = peer.Id,
                Instruction = "Peer's private request",
            }
        );
        var instructions = new[] { "First retry", "Second retry", "Third retry" };
        foreach (var instruction in instructions)
            await DenyAsync(s.First, request with { Instruction = instruction });

        Assert.Equal(calls, fixture.InferenceClients.Calls);
        await using var fresh = fixture.Services(s.First, s.Organization);
        var restored = fresh.GetRequiredService<IPerformanceReviewAssistance>();
        var latest = await restored.LatestAsync(review.Id, request.Kind, p.Id, Token);
        Assert.Equal(usable.Id, latest!.Id);
        Assert.Equal("review", latest.Status);
        Assert.NotNull(latest.Proposal);

        var failures = await ReadReviewFailuresAsync(s.Organization, review.Id);
        Assert.Equal(4, failures.Count);
        Assert.Equal("discarded", failures[instructions[0]].Status);
        Assert.Equal("discarded", failures[instructions[1]].Status);
        Assert.Equal("failed", failures[instructions[2]].Status);
        Assert.Equal("failed", failures["Peer's private request"].Status);

        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var retry = await restored.GenerateAsync(review.Id, request, Token);
        Assert.Equal("review", retry.Status);
        Assert.Equal(
            retry.Id,
            (await restored.LatestAsync(review.Id, request.Kind, p.Id, Token))!.Id
        );

        async Task DenyAsync(Guid owner, GenerateReviewDraft attempt)
        {
            await using var attemptScope = fixture.Services(owner, s.Organization);
            await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
                attemptScope
                    .GetRequiredService<IPerformanceReviewAssistance>()
                    .GenerateAsync(review.Id, attempt, Token)
            );
        }
    }

    [Fact]
    public async Task ReviewAssistance_OverlappingDeniedGenerations_KeepsOneFailedAttempt()
    {
        var s = await SetupAsync();
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var started = await StartAsync(s);
        var content = Content(s, "Observed practical work");
        await AssessAsync(s, started.Id, content);
        await using var scope = fixture.Services(s.Hr, s.Organization);
        var reviews = scope.GetRequiredService<IPerformanceReviews>();
        var review = await reviews.GetAsync(started.Id, Token);
        review = await reviews.SaveConsolidationAsync(
            review.Id,
            new(review.Version, review.Consolidation!.Version, content),
            Token
        );
        var request = new GenerateReviewDraft(
            ReviewAssistanceKind.Consolidation,
            null,
            "Summarize the submitted findings.",
            review.Version
        );
        var assistant = scope.GetRequiredService<IPerformanceReviewAssistance>();
        var usable = await assistant.GenerateAsync(review.Id, request, Token);
        var calls = fixture.InferenceClients.Calls;
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1, 100000000);

        const string coverageInstruction = "Check coverage of practical work.";
        await DenyAsync(
            request with
            {
                Kind = ReviewAssistanceKind.ConsolidationCoverage,
                Instruction = coverageInstruction,
            },
            null,
            Token
        );

        const string firstInstruction = "Draft the combined findings.";
        const string secondInstruction = "Draft findings for each skill.";
        var gate = new FailedDraftCommitGate();
        await gate.OverlapAsync(
            fixture.SetupConnectionString,
            token => DenyAsync(request with { Instruction = firstInstruction }, gate, token),
            token => DenyAsync(request with { Instruction = secondInstruction }, null, token),
            Token
        );

        Assert.Equal(calls, fixture.InferenceClients.Calls);
        var failures = await ReadReviewFailuresAsync(s.Organization, review.Id);
        Assert.Equal(3, failures.Count);
        Assert.Equal("discarded", failures[firstInstruction].Status);
        Assert.Equal("failed", failures[secondInstruction].Status);
        Assert.Equal("failed", failures[coverageInstruction].Status);

        await using var fresh = fixture.Services(s.Hr, s.Organization);
        var restored = fresh.GetRequiredService<IPerformanceReviewAssistance>();
        var latest = await restored.LatestAsync(review.Id, request.Kind, null, Token);
        Assert.NotNull(latest);
        Assert.Equal(usable.Id, latest.Id);
        Assert.Equal("review", latest.Status);
        Assert.NotNull(latest.Proposal);

        async Task DenyAsync(
            GenerateReviewDraft draft,
            FailedDraftCommitGate? commitGate,
            CancellationToken cancellationToken
        )
        {
            await using var attempt = fixture.Services(
                s.Hr,
                s.Organization,
                configureServices: services =>
                {
                    if (commitGate is not null)
                        services.AddDbContext<GrowthDbContext>(options =>
                            options.AddInterceptors(commitGate)
                        );
                }
            );
            var refusal = await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
                attempt
                    .GetRequiredService<IPerformanceReviewAssistance>()
                    .GenerateAsync(review.Id, draft, cancellationToken)
            );
            Assert.Equal("inference.organization-call-limit", refusal.Code);
        }
    }

    [Fact]
    public async Task ReviewAssistance_PermissionRevokedDuringFailureWait_SkipsFailureWrites()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s);
        var participant = review.Participants.Single(x => x.Person.UserId == s.First);
        await SaveAsync(
            s,
            s.First,
            review.Id,
            participant.Id,
            Content(s, "Saved human assessment")
        );
        const string firstInstruction = "Draft my assessment.";
        const string secondInstruction = "Draft findings for each skill.";
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 0, 0);

        var gate = new FailedDraftCommitGate();
        Exception? secondError = null;
        await gate.OverlapAsync(
            fixture.SetupConnectionString,
            async token =>
            {
                await using var attempt = fixture.Services(
                    s.First,
                    s.Organization,
                    configureServices: services =>
                        services.AddDbContext<GrowthDbContext>(options =>
                            options.AddInterceptors(gate)
                        )
                );
                await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
                    GenerateAsync(attempt, firstInstruction, token)
                );
            },
            async token =>
            {
                await using var attempt = fixture.Services(s.First, s.Organization);
                secondError = await Record.ExceptionAsync(() =>
                    GenerateAsync(attempt, secondInstruction, token)
                );
            },
            Token,
            whileSecondWaits: async token =>
            {
                await using var administrator = fixture.Services(s.Hr, s.Organization);
                await administrator
                    .GetRequiredService<IBusinessPermissions>()
                    .ChangeAsync(
                        s.First,
                        new(PerformanceReviewPermissions.Contribute, false, 1),
                        token
                    );
            }
        );

        var attempts = await ReadReviewFailuresAsync(s.Organization, review.Id);
        Assert.Equal(2, attempts.Count);
        Assert.Multiple(
            () => Assert.Equal(("failed", true), attempts[firstInstruction]),
            () => Assert.Equal(("preparing", false), attempts[secondInstruction]),
            () => Assert.IsType<AccessDeniedException>(secondError)
        );

        Task<ReviewAssistantConversation> GenerateAsync(
            IServiceProvider services,
            string instruction,
            CancellationToken cancellationToken
        ) =>
            services
                .GetRequiredService<IPerformanceReviewAssistance>()
                .GenerateAsync(
                    review.Id,
                    new(
                        ReviewAssistanceKind.Contribution,
                        participant.Id,
                        instruction,
                        review.Version
                    ),
                    cancellationToken
                );
    }

    private async Task<
        Dictionary<string, (string Status, bool HasFailedActivity)>
    > ReadReviewFailuresAsync(Guid organization, Guid reviewId)
    {
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var query = new NpgsqlCommand(
            """
            SELECT c."Status", t."Payload"::jsonb->>'text', EXISTS (
                SELECT FROM growth.conversation_entries activity
                WHERE activity."PartitionKey" = t."PartitionKey"
                    AND activity."ConversationKey" = t."ConversationKey"
                    AND activity."Type" = 'activity' AND activity."Payload"::jsonb->>'text' = 'failed'
            )
            FROM growth.review_draft_conversations c
            LEFT JOIN growth.conversation_entries t ON t."PartitionKey" = c."OrganizationId"::text
                AND t."ConversationKey" = c."Id"::text AND t."Type" = 'instruction'
            WHERE c."OrganizationId" = @organization AND c."ReviewId" = @review AND c."Proposal" IS NULL
            """,
            connection
        );
        query.Parameters.AddWithValue("organization", organization);
        query.Parameters.AddWithValue("review", reviewId);
        await using var reader = await query.ExecuteReaderAsync(Token);
        var failures = new Dictionary<string, (string Status, bool HasFailedActivity)>();
        while (await reader.ReadAsync(Token))
            failures.Add(reader.GetString(1), (reader.GetString(0), reader.GetBoolean(2)));

        return failures;
    }

    [Fact]
    public async Task ReviewAssistance_DeniedRefinement_KeepsTheProposalAndRecordsTheFailure()
    {
        var s = await SetupAsync();
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var review = await StartAsync(s);
        var p = review.Participants.Single(x => x.Person.UserId == s.First);
        await SaveAsync(s, s.First, review.Id, p.Id, Content(s, "Saved human assessment"));
        await using var scope = fixture.Services(s.First, s.Organization);
        var assistant = scope.GetRequiredService<IPerformanceReviewAssistance>();
        var usable = await assistant.GenerateAsync(
            review.Id,
            new(ReviewAssistanceKind.Contribution, p.Id, "First private request", review.Version),
            Token
        );

        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 0, 0);
        await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
            assistant.RefineAsync(
                review.Id,
                usable.Id,
                new("Second private request", usable.Version),
                Token
            )
        );

        await using var fresh = fixture.Services(s.First, s.Organization);
        var latest = (
            await fresh
                .GetRequiredService<IPerformanceReviewAssistance>()
                .LatestAsync(review.Id, ReviewAssistanceKind.Contribution, p.Id, Token)
        )!;
        Assert.Equal(usable.Id, latest.Id);
        Assert.Equal("review", latest.Status);
        Assert.Equal(usable.Version + 1, latest.Version);
        Assert.NotNull(latest.Proposal);
        Assert.Equal(usable.Messages.Count + 2, latest.Messages.Count);
        Assert.Equal(
            ("user", "Second private request"),
            (latest.Messages[^2].Role, latest.Messages[^2].Text)
        );
        Assert.Equal(("activity", "failed"), (latest.Messages[^1].Role, latest.Messages[^1].Text));

        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var retry = await fresh
            .GetRequiredService<IPerformanceReviewAssistance>()
            .RefineAsync(review.Id, latest.Id, new("Third private request", latest.Version), Token);
        Assert.Equal("review", retry.Status);
        Assert.Equal(latest.Version + 1, retry.Version);
    }

    [Fact]
    public async Task ReviewAssistance_RestoreRefineAndAdopt_ChangesOnlyDraftAndRetainsPrivateHistory()
    {
        var s = await SetupAsync();
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var review = await StartAsync(s);
        var p = review.Participants.Single(x => x.Person.UserId == s.First);
        await SaveAsync(s, s.First, review.Id, p.Id, Content(s, "Saved human assessment"));
        ReviewAssistantConversation conversation;
        await using (var scope = fixture.Services(s.First, s.Organization))
            conversation = await scope
                .GetRequiredService<IPerformanceReviewAssistance>()
                .GenerateAsync(
                    review.Id,
                    new(
                        ReviewAssistanceKind.Contribution,
                        p.Id,
                        "Private wording request",
                        review.Version
                    ),
                    Token
                );
        var calls = fixture.InferenceClients.Calls;
        await using var fresh = fixture.Services(s.First, s.Organization);
        var assistant = fresh.GetRequiredService<IPerformanceReviewAssistance>();
        var retained = await assistant.LatestAsync(
            review.Id,
            ReviewAssistanceKind.Contribution,
            p.Id,
            Token
        );
        Assert.Equal(conversation.Id, retained!.Id);
        conversation = await assistant.RefineAsync(
            review.Id,
            conversation.Id,
            new("Refine my conclusion", conversation.Version),
            Token
        );
        Assert.Equal(2, conversation.Messages.Count(x => x.Role == "user"));
        review = await assistant.AdoptAsync(
            review.Id,
            conversation.Id,
            new(conversation.Version, review.Version),
            Token
        );
        Assert.Equal(calls + 1, fixture.InferenceClients.Calls);
        Assert.Equal(PerformanceReviewState.Assessing, review.State);
        Assert.False(review.Participants.Single(x => x.Id == p.Id).Submitted);
        Assert.Contains(
            "Saved human assessment",
            review
                .Contributions.Single(x => x.ParticipantId == p.Id && x.SubmittedAt == null)
                .Content.OverallConclusion
        );
        Assert.All(review.Contributions.SelectMany(x => x.Content.Skills), x =>
            Assert.Equal(ReviewLevelDecision.Retain, x.LevelDecision)
        );
        await using var other = fixture.Services(s.Second, s.Organization);
        Assert.Null(
            await other
                .GetRequiredService<IPerformanceReviewAssistance>()
                .LatestAsync(
                    review.Id,
                    ReviewAssistanceKind.Contribution,
                    review.Participants.Single(x => x.Person.UserId == s.Second).Id,
                    Token
                )
        );
        var peers = await GetAsync(s, s.Second, review.Id);
        Assert.DoesNotContain("Private wording request", JsonSerializer.Serialize(peers));
        Assert.DoesNotContain("Saved human assessment", JsonSerializer.Serialize(peers));
    }

    [Fact]
    public async Task ReviewAssistance_ChangedDraftOrRevokedAssignment_RejectsStaleAdoptionWithoutInference()
    {
        var s = await SetupAsync();
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var review = await StartAsync(s);
        var p = review.Participants.Single(x => x.Person.UserId == s.First);
        await using var scope = fixture.Services(s.First, s.Organization);
        var assistant = scope.GetRequiredService<IPerformanceReviewAssistance>();
        var conversation = await assistant.GenerateAsync(
            review.Id,
            new(ReviewAssistanceKind.Contribution, p.Id, "Draft assessment", review.Version),
            Token
        );
        await SaveAsync(s, s.First, review.Id, p.Id, Content(s, "New saved observations"));
        var calls = fixture.InferenceClients.Calls;
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            assistant.AdoptAsync(
                review.Id,
                conversation.Id,
                new(conversation.Version, review.Version),
                Token
            )
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
        await using var coordinator = fixture.Services(s.Hr, s.Organization);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            coordinator
                .GetRequiredService<IPerformanceReviews>()
                .ReplaceParticipantAsync(
                    review.Id,
                    new(review.Version, p.Id, s.Hr, "Replacement requires contributing permission"),
                    Token
                )
        );
        await coordinator
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(s.First, new(PerformanceReviewPermissions.Contribute, false, 1), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            assistant.LatestAsync(review.Id, ReviewAssistanceKind.Contribution, p.Id, Token)
        );
    }

    [Fact]
    public async Task ReviewAssistance_CurrentStageContext_ExcludesPeerDraftsAndSubmittedFeedback()
    {
        var s = await SetupAsync();
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var review = await StartAsync(s);
        var first = review.Participants.Single(x => x.Person.UserId == s.First);
        var second = review.Participants.Single(x => x.Person.UserId == s.Second);
        await SaveAsync(s, s.First, review.Id, first.Id, Content(s, "Peer-only-secret-194"));
        await SubmitAsync(s, s.First, await GetAsync(s, s.First, review.Id), first.Id);
        await using var scope = fixture.Services(s.Second, s.Organization);
        await scope
            .GetRequiredService<IPerformanceReviewAssistance>()
            .GenerateAsync(
                review.Id,
                new(
                    ReviewAssistanceKind.Contribution,
                    second.Id,
                    "Help with my draft",
                    review.Version
                ),
                Token
            );
        var request = fixture.InferenceClients.Requests.Last();
        Assert.DoesNotContain(
            "Peer-only-secret-194",
            JsonSerializer.Serialize(request.Select(x => x.Text))
        );
    }

    [Fact]
    public async Task ReviewAssistanceRefinement_RemovedAssessorSubmission_StartsFreshWorkingHistory()
    {
        var s = await SetupAsync();
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var review = await StartAsync(s);
        const string kept = "Kept-assessor-observation-3a1f";
        const string removed = "Removed-assessor-observation-9b4c";
        foreach (var (user, text) in new[] { (s.First, kept), (s.Second, removed) })
        {
            var current = await GetAsync(s, user, review.Id);
            var participant = current.Participants.Single(x => x.Person.UserId == user);
            current = await SaveAsync(s, user, review.Id, participant.Id, Content(s, text));
            await SubmitAsync(s, user, current, participant.Id);
        }

        await using var hr = fixture.Services(s.Hr, s.Organization);
        var reviews = hr.GetRequiredService<IPerformanceReviews>();
        review = await reviews.GetAsync(review.Id, Token);
        Assert.Equal(PerformanceReviewState.Consolidating, review.State);
        const string firstInstruction = "Check coverage of both submitted assessments.";
        var conversation = await hr.GetRequiredService<IPerformanceReviewAssistance>()
            .GenerateAsync(
                review.Id,
                new(
                    ReviewAssistanceKind.ConsolidationCoverage,
                    null,
                    firstInstruction,
                    review.Version
                ),
                Token
            );
        GrowthRefinementContextAssertions.Sends(fixture.InferenceClients.Requests.Last(), removed);
        // Removing the assessor withdraws their submission from the consolidation sources.
        review = await reviews.RemoveParticipantAsync(
            review.Id,
            new(
                review.Version,
                review.Participants.Single(x => x.Person.UserId == s.Second).Id,
                "Assessor left the review"
            ),
            Token
        );
        Assert.Equal(PerformanceReviewState.Consolidating, review.State);

        await using var fresh = fixture.Services(s.Hr, s.Organization);
        var assistant = fresh.GetRequiredService<IPerformanceReviewAssistance>();
        const string restartInstruction = "Check coverage of the current submissions.";
        var before = fixture.InferenceClients.Calls;
        conversation = await assistant.RefineAsync(
            review.Id,
            conversation.Id,
            new(restartInstruction, conversation.Version),
            Token
        );

        var restarted = fixture.InferenceClients.Requests.Skip(before).ToArray();
        GrowthRefinementContextAssertions.StartsFreshTurn(restarted, removed, firstInstruction);
        GrowthRefinementContextAssertions.Sends(restarted[0], kept);
        Assert.Contains(conversation.Messages, message => message.Text == firstInstruction);

        // Unchanged sources keep the conversation's working history and latest proposal.
        before = fixture.InferenceClients.Calls;
        await assistant.RefineAsync(
            review.Id,
            conversation.Id,
            new("List the verification questions first.", conversation.Version),
            Token
        );

        var resumed = fixture.InferenceClients.Requests.Skip(before).ToArray();
        GrowthRefinementContextAssertions.ResumesTurn(resumed, restartInstruction);
        Assert.DoesNotContain(resumed[0], message =>
            message.Text.Contains(removed, StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task ReviewAssistance_AdoptAfterOwnReaffirmationChangedToNewAssessment_RejectsWithoutWriting()
    {
        var s = await SetupAsync();
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var original = await StartAsync(s);
        await AssessAsync(s, original.Id, Content(s, "Observed ability"));
        await CloseAsync(s, original.Id, Content(s, "Approved", ReviewLevelDecision.Confirm));

        var review = await StartAsync(s);
        var p = review.Participants.Single(x => x.Person.UserId == s.First);
        var source = Assert.Single(review.Sources, item => item.Kind == "standing");
        var reaffirmed = Content(s, "I reaffirm the approved level").Skills[0] with
        {
            Basis = ReviewFindingBasis.Reaffirmed,
            PriorSourceId = source.Id,
        };
        review = await SaveAsync(s, s.First, review.Id, p.Id, new([reaffirmed], "Reaffirmed"));
        await using var scope = fixture.Services(s.First, s.Organization);
        var assistant = scope.GetRequiredService<IPerformanceReviewAssistance>();
        var kept = await assistant.GenerateAsync(
            review.Id,
            new(ReviewAssistanceKind.Contribution, p.Id, "Polish my draft", review.Version),
            Token
        );
        var keptFinding = Assert.Single(kept.Proposal!.Contribution!.Skills);
        Assert.Equal(ReviewFindingBasis.Reaffirmed, keptFinding.Basis);
        Assert.Equal(source.Id, keptFinding.PriorSourceId);

        review = await SaveAsync(s, s.First, review.Id, p.Id, Content(s, "Fresh observation"));
        var draft = review.Contributions.Single(x =>
            x.ParticipantId == p.Id && x.SubmittedAt == null
        );
        Assert.Equal(ReviewFindingBasis.NewAssessment, Assert.Single(draft.Content.Skills).Basis);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            assistant.AdoptAsync(review.Id, kept.Id, new(kept.Version, review.Version), Token)
        );

        // The source binding above stops the earlier conversation. Bind the kept proposal to the
        // changed draft, as a proposal retained across a validation-rule change would be, so only
        // the adopt-time revalidation stands between it and the draft.
        var current = await assistant.GenerateAsync(
            review.Id,
            new(ReviewAssistanceKind.Contribution, p.Id, "Polish my draft", review.Version),
            Token
        );
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using (
            var copy = new NpgsqlCommand(
                """
                UPDATE growth.review_draft_conversations SET "Proposal" = kept."Proposal"
                FROM growth.review_draft_conversations kept
                WHERE kept."OrganizationId" = @organization AND kept."Id" = @kept
                    AND growth.review_draft_conversations."OrganizationId" = @organization
                    AND growth.review_draft_conversations."Id" = @current
                """,
                connection
            )
        )
        {
            copy.Parameters.AddWithValue("organization", s.Organization);
            copy.Parameters.AddWithValue("kept", kept.Id);
            copy.Parameters.AddWithValue("current", current.Id);
            Assert.Equal(1, await copy.ExecuteNonQueryAsync(Token));
        }

        var audit = await CountHistoryAsync(connection, s.Organization);
        Assert.True(audit > 0);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            assistant.AdoptAsync(review.Id, current.Id, new(current.Version, review.Version), Token)
        );

        var after = await GetAsync(s, s.First, review.Id);
        Assert.Equal(review.Version, after.Version);
        Assert.Equal(
            review.Participants.Single(x => x.Id == p.Id).Version,
            after.Participants.Single(x => x.Id == p.Id).Version
        );
        var unchanged = after.Contributions.Single(x =>
            x.ParticipantId == p.Id && x.SubmittedAt == null
        );
        Assert.Equal(
            JsonSerializer.Serialize(draft.Content),
            JsonSerializer.Serialize(unchanged.Content)
        );
        Assert.Equal(audit, await CountHistoryAsync(connection, s.Organization));
        await using var fresh = fixture.Services(s.First, s.Organization);
        var latest = await fresh
            .GetRequiredService<IPerformanceReviewAssistance>()
            .LatestAsync(review.Id, ReviewAssistanceKind.Contribution, p.Id, Token);
        Assert.Equal(current.Id, latest!.Id);
        Assert.Equal("review", latest.Status);
        Assert.Equal(current.Version, latest.Version);
    }

    private static async Task<long> CountHistoryAsync(
        NpgsqlConnection connection,
        Guid organization
    )
    {
        await using var count = new NpgsqlCommand(
            "SELECT count(*) FROM growth.history WHERE tenant_key = @tenant",
            connection
        );
        count.Parameters.AddWithValue("tenant", organization.ToString("D"));
        return (long)(await count.ExecuteScalarAsync(Token))!;
    }

    [Fact]
    public async Task ReviewAssistance_ConsolidationCopyingAssessorReaffirmation_RejectsProposal()
    {
        var s = await SetupAsync();
        var original = await StartAsync(s);
        await AssessAsync(s, original.Id, Content(s, "Observed ability"));
        await CloseAsync(s, original.Id, Content(s, "Approved", ReviewLevelDecision.Confirm));

        var review = await StartAsync(s);
        var source = Assert.Single(review.Sources, item => item.Kind == "standing");
        var reaffirmed = Content(s, "Assessor reaffirmed the same level").Skills[0] with
        {
            Basis = ReviewFindingBasis.Reaffirmed,
            PriorSourceId = source.Id,
        };
        await AssessAsync(s, review.Id, new([reaffirmed], "Assessors reaffirmed"));

        await using var scope = fixture.Services(s.Hr, s.Organization);
        var reviews = scope.GetRequiredService<IPerformanceReviews>();
        review = await reviews.GetAsync(review.Id, Token);
        Assert.Contains(review.Contributions, item =>
            item.SubmittedAt != null
            && item.Content.Skills.Any(x => x.Basis == ReviewFindingBasis.Reaffirmed)
        );
        Assert.Empty(review.Consolidation!.Content.Skills);
        var copied = new ReviewDraftProposal(
            null,
            new([reaffirmed with { Narrative = "Model-drafted result" }], "Drafted result"),
            []
        );

        Assert.Throws<InvalidOperationException>(() =>
            Umbrine.Growth.PerformanceReviews.Assistance.ReviewDraftAgent.Validate(
                copied,
                new(ReviewAssistanceKind.Consolidation, null, "Draft the result", review, [], [])
            )
        );

        review = await reviews.SaveConsolidationAsync(
            review.Id,
            new(
                review.Version,
                review.Consolidation!.Version,
                new([reaffirmed], "Consolidator reaffirmed")
            ),
            Token
        );
        Umbrine.Growth.PerformanceReviews.Assistance.ReviewDraftAgent.Validate(
            copied,
            new(ReviewAssistanceKind.Consolidation, null, "Draft the result", review, [], [])
        );
    }
}

using System.Text.Json;
using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Gloaming.Conversations.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class CriterionConversationTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CriterionConversation_ExecutionRevisions_PreservesHistoricalProvenanceAcrossRefinement()
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        await using var scope = fixture.Services(owner, organization);
        var criterion = await scope.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        var conversations = scope.GetRequiredService<ICriterionConversations>();
        var original = await conversations.GenerateProposalAsync(
            criterion.Slug,
            new(criterion.Version, "Create a draft", CriterionProposalScope.WholeCriterion),
            Token
        );
        var db = scope.GetRequiredService<HiringDbContext>();
        var transcript = new EfConversationTranscript<HiringDbContext>(
            db,
            scope.GetRequiredService<IDbContextFactory<HiringDbContext>>(),
            organization.ToString("D"),
            original.Id.ToString("D")
        );
        var initial = await transcript.ReadAsync(cancellationToken: Token);
        var generations = initial
            .Where(entry => entry.Type is "instruction" or "proposal")
            .ToArray();
        Assert.NotEmpty(generations);
        Assert.All(generations, entry =>
        {
            using var payload = JsonDocument.Parse(entry.Payload);
            var revision = payload.RootElement.GetProperty("executionRevision");
            Assert.Equal(
                CriterionAuthoringWorkflow.CheckpointVersion,
                revision.GetProperty("checkpointVersion").GetString()
            );
            Assert.Equal(
                CriterionAuthoringWorkflow.ExecutionRevision.ImplementationRevision,
                revision.GetProperty("implementationRevision").GetInt32()
            );
            Assert.Contains(
                CriterionDraftAgent.PromptVersion,
                revision.GetProperty("promptVersions").EnumerateArray().Select(x => x.GetString())
            );
        });
        var retained = initial.Select(entry => (entry.Id, Payload: entry.Payload)).ToArray();
        await using var fresh = fixture.Services(owner, organization);
        await fresh
            .GetRequiredService<ICriterionConversations>()
            .RefineProposalAsync(
                criterion.Slug,
                original.Id,
                new(
                    criterion.Version,
                    original.Version,
                    "Mention error handling.",
                    CriterionProposalScope.WholeCriterion
                ),
                Token
            );
        var restored = new EfConversationTranscript<HiringDbContext>(
            fresh.GetRequiredService<HiringDbContext>(),
            fresh.GetRequiredService<IDbContextFactory<HiringDbContext>>(),
            organization.ToString("D"),
            original.Id.ToString("D")
        );
        var entries = await restored.ReadAsync(cancellationToken: Token);
        Assert.True(entries.Count > retained.Length);
        foreach (var previous in retained)
            Assert.Equal(
                previous.Payload,
                entries.Single(entry => entry.Id == previous.Id).Payload
            );
    }

    [Fact]
    public async Task CriterionConversation_PagedTranscript_PreservesAllMessagesAndTimestamps()
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        await using var scope = fixture.Services(owner, organization);
        var criterion = await scope.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        var conversations = scope.GetRequiredService<ICriterionConversations>();
        var original = await conversations.GenerateProposalAsync(
            criterion.Slug,
            new(criterion.Version, "Create a draft", CriterionProposalScope.WholeCriterion),
            Token
        );
        var db = scope.GetRequiredService<HiringDbContext>();
        var store = new EfConversationTranscript<HiringDbContext>(
            db,
            scope.GetRequiredService<IDbContextFactory<HiringDbContext>>(),
            organization.ToString("D"),
            original.Id.ToString("D")
        );
        var at = DateTimeOffset.Parse(
            "2026-10-29T12:00:00Z",
            System.Globalization.CultureInfo.InvariantCulture
        );
        await using (var tx = await db.Database.BeginTransactionAsync(Token))
        {
            for (var index = 0; index < 105; index++)
                await store.AppendAsync(
                    Guid.NewGuid(),
                    "activity",
                    1,
                    JsonSerializer.SerializeToElement(new { text = $"entry-{index}" }),
                    at,
                    Token
                );
            await tx.CommitAsync(Token);
        }

        var current = await conversations.GetLatestConversationAsync(criterion.Slug, Token);
        Assert.NotNull(current);
        Assert.Equal(original.Messages.Count + 105, current.Messages.Count);
        Assert.Equal("entry-104", current.Messages[^1].Text);
        Assert.Equal(at, current.Messages[^1].At);
        Assert.Equal(current.Messages.Count, current.Messages.Select(x => x.Id).Distinct().Count());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CriterionConversation_FailedInference_RetainsFailureWithoutAdvancingContext(
        bool refine
    )
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        await using var scope = fixture.Services(owner, organization);
        var criterion = await scope.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        var conversations = scope.GetRequiredService<ICriterionConversations>();
        CriterionConversation? original = refine
            ? await conversations.GenerateProposalAsync(
                criterion.Slug,
                new(
                    criterion.Version,
                    "Initial successful draft",
                    CriterionProposalScope.WholeCriterion
                ),
                Token
            )
            : null;
        var db = scope.GetRequiredService<HiringDbContext>();
        var snapshots = await db.Set<AgentHistorySnapshot>().CountAsync(Token);
        var checkpoints = await db.Set<AgentCheckpoint>().CountAsync(Token);
        fixture.InferenceClients.BeforeResponse = _ =>
            throw new InvalidOperationException("Private provider failure");
        try
        {
            await Assert.ThrowsAsync<AuthoringUnavailableException>(() =>
                original is null
                    ? conversations.GenerateProposalAsync(
                        criterion.Slug,
                        new(
                            criterion.Version,
                            "Failed request",
                            CriterionProposalScope.WholeCriterion
                        ),
                        Token
                    )
                    : conversations.RefineProposalAsync(
                        criterion.Slug,
                        original.Id,
                        new(
                            criterion.Version,
                            original.Version,
                            "Failed request",
                            CriterionProposalScope.Description
                        ),
                        Token
                    )
            );
        }
        finally
        {
            fixture.InferenceClients.BeforeResponse = null;
        }

        await using var fresh = fixture.Services(owner, organization);
        var current = await fresh
            .GetRequiredService<ICriterionConversations>()
            .GetLatestConversationAsync(criterion.Slug, Token);
        Assert.NotNull(current);
        Assert.Contains(current.Messages, x => x.Text == "Failed request");
        Assert.Single(current.Messages, x => x.Role == "user" && x.Text == "Failed request");
        Assert.Equal("failed", current.Messages[^1].Text);
        Assert.DoesNotContain(current.Messages, x =>
            x.Text.Contains("Private provider failure", StringComparison.Ordinal)
        );
        var persisted = fresh.GetRequiredService<HiringDbContext>();
        Assert.Equal(snapshots, await persisted.Set<AgentHistorySnapshot>().CountAsync(Token));
        Assert.Equal(checkpoints, await persisted.Set<AgentCheckpoint>().CountAsync(Token));
        if (original is null)
        {
            Assert.Equal("failed", current.Status);
            Assert.Null(current.Proposal);
        }
        else
        {
            Assert.Equal(original.Proposal!.Name, current.Proposal!.Name);
            Assert.Equal(original.Proposal.Description, current.Proposal.Description);
            Assert.Equal(original.Proposal.Levels, current.Proposal.Levels);
        }

        if (original is not null)
        {
            var recovered = await fresh
                .GetRequiredService<ICriterionConversations>()
                .RefineProposalAsync(
                    criterion.Slug,
                    current.Id,
                    new(
                        criterion.Version,
                        current.Version,
                        "Explicit retry",
                        CriterionProposalScope.Description
                    ),
                    Token
                );
            Assert.Equal("review", recovered.Status);
            Assert.Equal(2, recovered.Messages.Count(x => x.Proposal is not null));
        }
        else
            Assert.Equal("failed", current.Status);
    }

    [Fact]
    public async Task CriterionConversation_RestoreRefineAndAdopt_PreservesContextAndMakesNoCallOnAdoption()
    {
        using var modelCalls = new ModelCallTransactions(fixture);
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        CriterionDetail criterion;
        CriterionConversation proposal;
        var calls = fixture.InferenceClients.Calls;
        var pastedNotes = "Draft an HTTP API rubric.\n" + new string('x', 60000) + "end-of-notes";
        await using (var scope = fixture.Services(owner, organization))
        {
            var criteria = scope.GetRequiredService<ICriteriaService>();
            criterion = await criteria.CreateAsync(Token);
            criterion = await criteria.SaveDraftAsync(
                criterion.Slug,
                new(
                    criterion.Draft!.Content with
                    {
                        Name = "Human name",
                    },
                    "Use .NET 8 initially.",
                    criterion.Version
                ),
                Token
            );
            proposal = await scope
                .GetRequiredService<ICriterionConversations>()
                .GenerateProposalAsync(
                    criterion.Slug,
                    new(criterion.Version, pastedNotes, CriterionProposalScope.WholeCriterion),
                    Token
                );
            Assert.Equal(calls + 1, fixture.InferenceClients.Calls);
            modelCalls.AssertOnlyTheAssistantsOwnOpen();
            Assert.Equal("review", proposal.Status);
            Assert.Contains(proposal.Messages, x => x.Text == "review" && x.Role == "activity");
            Assert.Single(proposal.Messages, x => x.Proposal is not null);
            Assert.Equal(pastedNotes, Assert.Single(proposal.Messages, x => x.Role == "user").Text);
        }
        // Fresh service scope reconstructs graph/session and reads its PostgreSQL checkpoint.
        await using (var scope = fixture.Services(owner, organization))
        {
            var conversations = scope.GetRequiredService<ICriterionConversations>();
            Assert.Equal(
                proposal.Id,
                (await conversations.GetLatestConversationAsync(criterion.Slug, Token))!.Id
            );
            Assert.Equal(
                pastedNotes,
                Assert
                    .Single(
                        (
                            await conversations.GetLatestConversationAsync(criterion.Slug, Token)
                        )!.Messages,
                        x => x.Role == "user"
                    )
                    .Text
            );
            proposal = await conversations.RefineProposalAsync(
                criterion.Slug,
                proposal.Id,
                new(
                    criterion.Version,
                    proposal.Version,
                    "Use .NET 10 and mention error handling; keep my name.",
                    CriterionProposalScope.Description
                ),
                Token
            );
            modelCalls.AssertOnlyTheAssistantsOwnOpen();
            Assert.Equal(calls + 2, fixture.InferenceClients.Calls);
            Assert.All(fixture.InferenceClients.Models.Skip(calls), model =>
                Assert.Equal("fixture-deployment", model)
            );
            Assert.Equal("Human name", proposal.Proposal!.Name);
            Assert.Equal(2, proposal.Messages.Count(x => x.Proposal is not null));
            Assert.Equal(
                "HTTP API design.",
                proposal.Messages.First(x => x.Proposal is not null).Proposal!.Description
            );
            Assert.Contains(
                "error handling",
                proposal.Proposal.Description,
                StringComparison.Ordinal
            );
            var adopted = await conversations.ApplyProposalAsync(
                criterion.Slug,
                proposal.Id,
                new(criterion.Version, proposal.Version),
                Token
            );
            Assert.Equal(calls + 2, fixture.InferenceClients.Calls);
            Assert.All(fixture.InferenceClients.Models.Skip(calls), model =>
                Assert.Equal("fixture-deployment", model)
            );
            Assert.Equal("Use .NET 8 initially.", adopted.Draft!.Context);
            Assert.Equal("Human name", adopted.Draft.Content.Name);
            Assert.Null(adopted.Published);
            Assert.Contains(
                (await conversations.GetLatestConversationAsync(criterion.Slug, Token))!.Messages,
                x => x.Role == "activity" && x.Text == "applied"
            );
            var history = await scope
                .GetRequiredService<ICriteriaService>()
                .GetHistoryAsync(criterion.Slug, new(), Token);
            Assert.Equal("criterion.proposal-applied", history.Items[0].Action);
            Assert.DoesNotContain(
                "keep my name",
                history.Items[0].Details.GetRawText(),
                StringComparison.Ordinal
            );
        }
    }

    [Fact]
    public async Task CriterionConversation_DraftChangedAfterGeneration_RejectsStaleApplicationAndRefinesLatestContext()
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        await using var first = fixture.Services(owner, organization);
        var criteria = first.GetRequiredService<ICriteriaService>();
        var criterion = await criteria.CreateAsync(Token);
        var conversation = await first
            .GetRequiredService<ICriterionConversations>()
            .GenerateProposalAsync(
                criterion.Slug,
                new(criterion.Version, "Draft a rubric", CriterionProposalScope.Description),
                Token
            );
        await using var other = fixture.Services(owner, organization);
        var newer = await other
            .GetRequiredService<ICriteriaService>()
            .SaveDraftAsync(
                criterion.Slug,
                new(
                    criterion.Draft!.Content with
                    {
                        Name = "Human revision",
                    },
                    "New context",
                    criterion.Version
                ),
                Token
            );
        await using var resumed = fixture.Services(owner, organization);
        var conversations = resumed.GetRequiredService<ICriterionConversations>();
        Assert.True(
            (await conversations.GetLatestConversationAsync(criterion.Slug, Token))!.IsStale
        );
        var calls = fixture.InferenceClients.Calls;
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            conversations.ApplyProposalAsync(
                criterion.Slug,
                conversation.Id,
                new(newer.Version, conversation.Version),
                Token
            )
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
        conversation = await conversations.RefineProposalAsync(
            criterion.Slug,
            conversation.Id,
            new(
                newer.Version,
                conversation.Version,
                "Include error handling",
                CriterionProposalScope.Description
            ),
            Token
        );
        Assert.False(conversation.IsStale);
        Assert.Equal("Human revision", conversation.Proposal!.Name);
    }

    [Fact]
    public async Task CriterionConversation_AnotherMaintainer_CannotReadOrApplyPrivateConversation()
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        await using var ownerScope = fixture.Services(owner, organization);
        var criterion = await ownerScope.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        var conversation = await ownerScope
            .GetRequiredService<ICriterionConversations>()
            .GenerateProposalAsync(
                criterion.Slug,
                new(
                    criterion.Version,
                    "Private instruction",
                    CriterionProposalScope.WholeCriterion
                ),
                Token
            );
        var member = (await fixture.Account("criterion-coauthor-" + Guid.NewGuid())).Id;
        // Persist a second active membership using the same setup-only fixture path as role tests.
        await using (var connection = new Npgsql.NpgsqlConnection(fixture.SetupConnectionString))
        {
            await connection.OpenAsync(Token);
            await using var command = new Npgsql.NpgsqlCommand(
                "INSERT INTO access.memberships (\"OrganizationId\", \"UserId\", \"IsActive\", \"CanAdminister\", \"CanManageBusinessGrants\", \"Version\", \"AdmittedAt\") VALUES (@org, @user, true, false, false, 1, now())",
                connection
            );
            command.Parameters.AddWithValue("org", organization);
            command.Parameters.AddWithValue("user", member);
            await command.ExecuteNonQueryAsync(Token);
        }

        await ownerScope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(member, new(HiringPermissions.Maintain, true, 0), Token);
        await using var other = fixture.Services(member, organization);
        var otherConversations = other.GetRequiredService<ICriterionConversations>();
        Assert.Null(await otherConversations.GetLatestConversationAsync(criterion.Slug, Token));
        await Assert.ThrowsAsync<CriterionNotFoundException>(() =>
            otherConversations.ApplyProposalAsync(
                criterion.Slug,
                conversation.Id,
                new(criterion.Version, conversation.Version),
                Token
            )
        );
        Assert.NotNull(
            await other.GetRequiredService<ICriteriaService>().GetAsync(criterion.Slug, Token)
        );
    }

    [Fact]
    public async Task CriterionConversation_Discard_RestoresPendingPortWithoutCallingProvider()
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        await using var scope = fixture.Services(owner, organization);
        var criterion = await scope.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        var conversation = await scope
            .GetRequiredService<ICriterionConversations>()
            .GenerateProposalAsync(
                criterion.Slug,
                new(criterion.Version, "Draft a rubric", CriterionProposalScope.WholeCriterion),
                Token
            );
        var calls = fixture.InferenceClients.Calls;
        await using var fresh = fixture.Services(owner, organization);
        var closed = await fresh
            .GetRequiredService<ICriterionConversations>()
            .DiscardProposalAsync(
                criterion.Slug,
                conversation.Id,
                new(conversation.Version),
                Token
            );
        Assert.Equal("discarded", closed.Status);
        Assert.Equal(calls, fixture.InferenceClients.Calls);
        Assert.Equal(
            criterion.Version,
            (
                await fresh.GetRequiredService<ICriteriaService>().GetAsync(criterion.Slug, Token)
            ).Version
        );
    }

    [Fact]
    public async Task CriterionConversation_RevokedPermission_DeniesResumptionBeforeInference()
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        await using var scope = fixture.Services(owner, organization);
        var criterion = await scope.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        var conversations = scope.GetRequiredService<ICriterionConversations>();
        var conversation = await conversations.GenerateProposalAsync(
            criterion.Slug,
            new(criterion.Version, "Draft a rubric", CriterionProposalScope.WholeCriterion),
            Token
        );
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(HiringPermissions.Maintain, false, 1), Token);
        var calls = fixture.InferenceClients.Calls;
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            conversations.RefineProposalAsync(
                criterion.Slug,
                conversation.Id,
                new(
                    criterion.Version,
                    conversation.Version,
                    "Refine",
                    CriterionProposalScope.WholeCriterion
                ),
                Token
            )
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
    }

    [Fact]
    public async Task CriterionConversation_EditDuringGeneration_ReturnsStaleProposalWithoutOverwritingHumanWork()
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        await using var scope = fixture.Services(owner, organization);
        var criterion = await scope.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.InferenceClients.BeforeResponse = async token =>
        {
            entered.TrySetResult();
            await release.Task.WaitAsync(token);
        };
        try
        {
            var generating = scope
                .GetRequiredService<ICriterionConversations>()
                .GenerateProposalAsync(
                    criterion.Slug,
                    new(criterion.Version, "Draft a rubric", CriterionProposalScope.WholeCriterion),
                    Token
                );
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), Token);
            await using var human = fixture.Services(owner, organization);
            var changed = await human
                .GetRequiredService<ICriteriaService>()
                .SaveDraftAsync(
                    criterion.Slug,
                    new(
                        criterion.Draft!.Content with
                        {
                            Name = "Intervening human edit",
                        },
                        "Changed notes",
                        criterion.Version
                    ),
                    Token
                );
            release.TrySetResult();
            var proposal = await generating;
            Assert.True(proposal.IsStale);
            Assert.Equal(
                "Intervening human edit",
                (await human.GetRequiredService<ICriteriaService>().GetAsync(criterion.Slug, Token))
                    .Draft!
                    .Content
                    .Name
            );
            await using var adoption = fixture.Services(owner, organization);
            await Assert.ThrowsAsync<HiringConflictException>(() =>
                adoption
                    .GetRequiredService<ICriterionConversations>()
                    .ApplyProposalAsync(
                        criterion.Slug,
                        proposal.Id,
                        new(changed.Version, proposal.Version),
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
    public async Task CriterionConversation_ConcurrentRefinements_AllowOnlyOneProviderCall()
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        await using var scope = fixture.Services(owner, organization);
        var criterion = await scope.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        var proposal = await scope
            .GetRequiredService<ICriterionConversations>()
            .GenerateProposalAsync(
                criterion.Slug,
                new(criterion.Version, "Draft a rubric", CriterionProposalScope.WholeCriterion),
                Token
            );
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.InferenceClients.BeforeResponse = async token =>
        {
            entered.TrySetResult();
            await release.Task.WaitAsync(token);
        };
        var calls = fixture.InferenceClients.Calls;
        try
        {
            await using var first = fixture.Services(owner, organization);
            var refining = first
                .GetRequiredService<ICriterionConversations>()
                .RefineProposalAsync(
                    criterion.Slug,
                    proposal.Id,
                    new(
                        criterion.Version,
                        proposal.Version,
                        "Include error handling",
                        CriterionProposalScope.Description
                    ),
                    Token
                );
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), Token);
            await using var second = fixture.Services(owner, organization);
            await Assert.ThrowsAsync<HiringConflictException>(() =>
                second
                    .GetRequiredService<ICriterionConversations>()
                    .RefineProposalAsync(
                        criterion.Slug,
                        proposal.Id,
                        new(
                            criterion.Version,
                            proposal.Version,
                            "Other refinement",
                            CriterionProposalScope.Description
                        ),
                        Token
                    )
            );
            release.TrySetResult();
            await refining;
            Assert.Equal(calls + 1, fixture.InferenceClients.Calls);
        }
        finally
        {
            release.TrySetResult();
            fixture.InferenceClients.BeforeResponse = null;
        }
    }
}

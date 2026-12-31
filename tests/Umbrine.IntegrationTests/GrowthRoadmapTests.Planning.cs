using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Inference.Allowance;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthRoadmapTests
{
    [Fact]
    public async Task BaselineAssistance_RestoreRefineAndSelectiveApply_PreservesOtherInputsWithoutConfirmingLevels()
    {
        var s = await PlanningSetupAsync();
        GrowthDraftConversation conversation;
        await using (var scope = fixture.Services(s.Owner, s.Organization))
            conversation = await scope
                .GetRequiredService<IGrowthPlanningAssistance>()
                .GenerateAsync(
                    new(
                        new(GrowthDraftKind.Baseline, s.Roadmap.Id, null),
                        s.Roadmap.Version,
                        "Previous assessment: Basic yesterday. Keep this private.",
                        []
                    ),
                    Token
                );
        Assert.Single(conversation.Proposal!.Baselines);
        var calls = fixture.InferenceClients.Calls;
        await using var restored = fixture.Services(s.Owner, s.Organization);
        var assistant = restored.GetRequiredService<IGrowthPlanningAssistance>();
        Assert.Equal(
            conversation.Id,
            (await assistant.LatestAsync(conversation.Target, Token))!.Id
        );
        conversation = await assistant.RefineAsync(
            conversation.Id,
            new(conversation.Version, "Previous assessment: keep the date and source."),
            Token
        );
        Assert.Equal(2, conversation.Messages.Count(x => x.Role == "user"));
        var applied = await assistant.ApplyAsync(
            conversation.Id,
            new(conversation.Version, s.Roadmap.Version, [0]),
            Token
        );
        Assert.Equal(calls + 1, fixture.InferenceClients.Calls);
        Assert.Equal(s.Skill.Slug, Assert.Single(applied.Roadmap!.Content.Baselines).SkillSlug);
        Assert.Equal(s.Profile.Slug, applied.Roadmap.Content.TargetProfile!.Slug);
        Assert.Empty(
            await restored.GetRequiredService<IConfirmedSkillLevels>().ListAsync(s.Person, Token)
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            assistant.ApplyAsync(
                conversation.Id,
                new(conversation.Version, s.Roadmap.Version, [0]),
                Token
            )
        );
        var other = await MemberAsync(s.Owner, s.Organization);
        await PersonAsync(s.Owner, s.Organization, other);
        await GrantAsync(s.Owner, s.Organization, other, GrowthPermissions.ManageOwnRoadmap);
        await using var peer = fixture.Services(other, s.Organization);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            peer.GetRequiredService<IGrowthPlanningAssistance>()
                .LatestAsync(conversation.Target, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            peer.GetRequiredService<IGrowthPlanningAssistance>()
                .DiscardAsync(conversation.Id, conversation.Version, Token)
        );
    }

    [Fact]
    public async Task RoadmapPlanning_ChangedSourcesAndClosedRoadmap_RejectsAdoptionAndCreatesOnlySelectedDrafts()
    {
        var s = await PlanningSetupAsync();
        var (secondSkill, _) = await FrameworkAsync(s.Owner, s.Organization);
        var selectedRequirements = new ObjectiveRequirement[]
        {
            new(s.Skill.Slug, 1, "basic", null),
            new(secondSkill.Slug, 1, "basic", null),
        };
        var target = new GrowthDraftTarget(GrowthDraftKind.Objectives, s.Roadmap.Id, null);
        await using var scope = fixture.Services(s.Owner, s.Organization);
        var assistant = scope.GetRequiredService<IGrowthPlanningAssistance>();
        var conversation = await assistant.GenerateAsync(
            new(target, s.Roadmap.Version, "Plan the rollback gap.", selectedRequirements),
            Token
        );
        Assert.Equal(2, conversation.Proposal!.Objectives.Count);
        await using (var editing = fixture.Services(s.Owner, s.Organization))
            await editing
                .GetRequiredService<IMyRoadmap>()
                .CreateObjectiveAsync(s.Roadmap.Id, Token);
        var calls = fixture.InferenceClients.Calls;
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            assistant.ApplyAsync(
                conversation.Id,
                new(conversation.Version, s.Roadmap.Version, [0]),
                Token
            )
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
        await using var refreshed = fixture.Services(s.Owner, s.Organization);
        assistant = refreshed.GetRequiredService<IGrowthPlanningAssistance>();
        conversation = await assistant.RefineAsync(
            conversation.Id,
            new(conversation.Version, "Plan around the existing objective."),
            Token
        );
        var result = await assistant.ApplyAsync(
            conversation.Id,
            new(conversation.Version, s.Roadmap.Version, [1]),
            Token
        );
        var added = Assert.Single(result.Objectives);
        Assert.Equal("Practice 2", added.Content.Title);
        Assert.Equal(secondSkill.Slug, Assert.Single(added.Content.Requirements).SkillSlug);
        Assert.Equal(RoadmapObjectiveState.Planned, added.State);
        Assert.Empty(added.Content.Progress);
        Assert.Null(added.CompletedAt);
        Assert.Equal("rollback", Assert.Single(added.Content.Requirements).PointKey);
        Assert.Equal(
            ObjectiveReviewStatus.Draft,
            (
                await refreshed
                    .GetRequiredService<IMyObjectiveReviews>()
                    .GetAsync(added.Slug, Token)
            ).Status
        );
        Assert.Equal(
            2,
            (
                await refreshed
                    .GetRequiredService<IMyRoadmap>()
                    .ObjectivesAsync(s.Roadmap.Id, new(), null, null, Token)
            ).TotalCount
        );
        conversation = await assistant.GenerateAsync(
            new(target, s.Roadmap.Version, "Another draft", selectedRequirements),
            Token
        );
        await using (var closing = fixture.Services(s.Owner, s.Organization))
            await closing
                .GetRequiredService<IMyRoadmap>()
                .CloseAsync(s.Roadmap.Id, s.Roadmap.Version, Token);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            assistant.ApplyAsync(
                conversation.Id,
                new(conversation.Version, s.Roadmap.Version, [0]),
                Token
            )
        );
    }

    [Fact]
    public async Task SkillAssistance_RefineAndApply_UsesNormalDraftAndNeverPublishesOrRewritesPriorRevision()
    {
        var s = await PlanningSetupAsync();
        await FrameworkSourceProvenance.SetSkillSourceAsync(
            fixture,
            s.Organization,
            s.Skill.Id,
            1,
            "Imported rubric source"
        );
        await using var scope = fixture.Services(s.Owner, s.Organization);
        var skills = scope.GetRequiredService<ISkills>();
        var skill = await skills.ReviseAsync(s.Skill.Slug, s.Skill.Version, Token);
        var assistant = scope.GetRequiredService<IGrowthPlanningAssistance>();
        var target = new GrowthDraftTarget(GrowthDraftKind.Skill, null, skill.Slug);
        var conversation = await assistant.GenerateAsync(
            new(
                target,
                skill.Version,
                "Clarify the description; preserve the rubric and scale.",
                []
            ),
            Token
        );
        var calls = fixture.InferenceClients.Calls;
        var result = await assistant.ApplyAsync(
            conversation.Id,
            new(conversation.Version, skill.Version, []),
            Token
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
        Assert.Equal(1, result.Skill!.Published!.Number);
        Assert.Equal(2, result.Skill.Draft!.Number);
        Assert.Equal(
            s.Skill.Published!.Content.Description,
            result.Skill.Published.Content.Description
        );
        Assert.Equal(
            "Imported rubric source",
            await FrameworkSourceProvenance.SkillSourceAsync(
                fixture,
                s.Organization,
                s.Skill.Id,
                result.Skill.Draft.Number
            )
        );
        Assert.Contains("Observable", result.Skill.Draft.Content.Description);
        Assert.Equal("basic", Assert.Single(result.Skill.Draft.Content.Levels).Key);
        var other = await MemberAsync(s.Owner, s.Organization);
        await GrantAsync(s.Owner, s.Organization, other, GrowthPermissions.MaintainFramework);
        await using (var colleague = fixture.Services(other, s.Organization))
        {
            var privateAssistant = colleague.GetRequiredService<IGrowthPlanningAssistance>();
            Assert.Null(await privateAssistant.LatestAsync(target, Token));
            var independent = await privateAssistant.GenerateAsync(
                new(
                    target,
                    result.Skill.Version,
                    "Clarify this draft without a linked Personnel profile.",
                    []
                ),
                Token
            );
            var callsBeforeDiscard = fixture.InferenceClients.Calls;
            await privateAssistant.DiscardAsync(independent.Id, independent.Version, Token);
            Assert.Equal(callsBeforeDiscard, fixture.InferenceClients.Calls);
        }

        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(s.Owner, new(GrowthPermissions.MaintainFramework, false, 1), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() => assistant.LatestAsync(target, Token));
    }

    [Fact]
    public async Task PlanningAssistance_InvalidReferencesOrInventedProgress_RejectsOutputBeforeBusinessWrites()
    {
        var s = await PlanningSetupAsync();
        await using var scope = fixture.Services(s.Owner, s.Organization);
        var assistant = scope.GetRequiredService<IGrowthPlanningAssistance>();
        fixture.InferenceClients.TransformPlanningProposal = proposal =>
            proposal with
            {
                Objectives = proposal
                    .Objectives.Select(x =>
                        x with
                        {
                            Progress =
                            [
                                new(
                                    "invented",
                                    DateOnly.FromDateTime(DateTime.UtcNow),
                                    "Claimed completed work",
                                    []
                                ),
                            ],
                        }
                    )
                    .ToArray(),
            };
        try
        {
            await Assert.ThrowsAsync<GrowthPlanningAssistanceUnavailableException>(() =>
                assistant.GenerateAsync(
                    new(
                        new(GrowthDraftKind.Objectives, s.Roadmap.Id, null),
                        s.Roadmap.Version,
                        "Plan",
                        [new(s.Skill.Slug, 1, "basic", null)]
                    ),
                    Token
                )
            );
        }
        finally
        {
            fixture.InferenceClients.TransformPlanningProposal = null;
        }

        await using var fresh = fixture.Services(s.Owner, s.Organization);
        Assert.Empty(
            (
                await fresh
                    .GetRequiredService<IMyRoadmap>()
                    .ObjectivesAsync(s.Roadmap.Id, new(), null, null, Token)
            ).Items
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            fresh
                .GetRequiredService<IGrowthPlanningAssistance>()
                .GenerateAsync(
                    new(
                        new(GrowthDraftKind.Objectives, s.Roadmap.Id, null),
                        s.Roadmap.Version,
                        "Other tenant",
                        [new("foreign", 1, "basic", null)]
                    ),
                    Token
                )
        );
    }

    [Fact]
    public async Task PlanningAssistance_LateApplicationFailure_RollsBackDraftsAndNativeDecisionTogether()
    {
        var s = await PlanningSetupAsync();
        await using var scope = fixture.Services(s.Owner, s.Organization);
        var assistant = scope.GetRequiredService<IGrowthPlanningAssistance>();
        var conversation = await assistant.GenerateAsync(
            new(
                new(GrowthDraftKind.Objectives, s.Roadmap.Id, null),
                s.Roadmap.Version,
                "Plan",
                [new(s.Skill.Slug, 1, "basic", null)]
            ),
            Token
        );
        // A database constraint exercises rollback after ordinary draft/audit writes, after native adoption, before the outer transaction commits.
        var constraint = "planning_rollback_" + Guid.NewGuid().ToString("N");
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using (
            var fail = new NpgsqlCommand(
                $"ALTER TABLE growth.planning_draft_conversations ADD CONSTRAINT {constraint} CHECK (\"OrganizationId\"::text <> '{s.Organization:D}' OR \"Status\" <> 'applied')",
                connection
            )
        )
            await fail.ExecuteNonQueryAsync(Token);
        try
        {
            await Assert.ThrowsAnyAsync<DbUpdateException>(() =>
                assistant.ApplyAsync(
                    conversation.Id,
                    new(conversation.Version, s.Roadmap.Version, [0]),
                    Token
                )
            );
        }
        finally
        {
            await using var restore = new NpgsqlCommand(
                $"ALTER TABLE growth.planning_draft_conversations DROP CONSTRAINT {constraint}",
                connection
            );
            await restore.ExecuteNonQueryAsync(Token);
        }

        await using var fresh = fixture.Services(s.Owner, s.Organization);
        Assert.Empty(
            (
                await fresh
                    .GetRequiredService<IMyRoadmap>()
                    .ObjectivesAsync(s.Roadmap.Id, new(), null, null, Token)
            ).Items
        );
        var retained = (
            await fresh
                .GetRequiredService<IGrowthPlanningAssistance>()
                .LatestAsync(conversation.Target, Token)
        )!;
        Assert.Equal("review", retained.Status);
        Assert.Equal(conversation.Version, retained.Version);
        var calls = fixture.InferenceClients.Calls;
        Assert.Single(
            (
                await fresh
                    .GetRequiredService<IGrowthPlanningAssistance>()
                    .ApplyAsync(retained.Id, new(retained.Version, s.Roadmap.Version, [0]), Token)
            ).Objectives
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
    }

    [Fact]
    public async Task PlanningAssistance_HttpCommands_RequireCsrfAndRefuseForeignTargets()
    {
        var subject = "planning-http-" + Guid.NewGuid();
        var owner = (await fixture.Account(subject)).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Planning HTTP", Token);
        foreach (
            var permission in new[]
            {
                Umbrine.Personnel.Contracts.PersonnelPermissions.Manage,
                Umbrine.Personnel.Contracts.PersonnelPermissions.LinkAccounts,
                GrowthPermissions.ManageOwnRoadmap,
            }
        )
            await GrantAsync(owner, organization.Id, owner, permission);
        await PersonAsync(owner, organization.Id, owner);
        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 1000, 100000000);
        await using var ownerScope = fixture.Services(owner, organization.Id);
        var roadmap = await ownerScope.GetRequiredService<IMyRoadmap>().CreateAsync(Token);
        var path = $"/api/organizations/{organization.Slug}/growth/assistance/planning";
        var request = new GenerateGrowthDraft(
            new(GrowthDraftKind.Baseline, roadmap.Id, null),
            roadmap.Version,
            "Missing assessment facts",
            []
        );
        using var client = fixture.Client(subject);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync(path, request, Token)).StatusCode
        );
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        var calls = fixture.InferenceClients.Calls;
        var foreignRequest = request with
        {
            Target = new(GrowthDraftKind.Baseline, Guid.NewGuid(), null),
        };
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.PostAsJsonAsync(path, foreignRequest, Token)).StatusCode
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
        // The HTTP host deliberately has no provider configuration. Seed the retained proposal
        // through the deterministic service scope, then verify that HTTP reads/discard need no provider.
        var generated = await ownerScope
            .GetRequiredService<IGrowthPlanningAssistance>()
            .GenerateAsync(request, Token);
        var conversation = (
            await client.GetFromJsonAsync<GrowthDraftConversation>(
                $"{path}/latest?kind=Baseline&roadmapId={roadmap.Id}",
                Token
            )
        )!;
        Assert.Equal(generated.Id, conversation.Id);
        Assert.Empty(conversation.Proposal!.Baselines);
        Assert.NotEmpty(conversation.Proposal.Questions);
        using var noCsrf = fixture.Client(subject);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await noCsrf.PostAsJsonAsync(
                    $"{path}/{conversation.Id}/discard",
                    new GrowthVersion(conversation.Version),
                    Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            (
                await client.PostAsJsonAsync(
                    $"{path}/{conversation.Id}/discard",
                    new GrowthVersion(conversation.Version),
                    Token
                )
            ).StatusCode
        );
    }

    [Fact]
    public async Task PlanningAssistance_DuringGeneration_SourceChangeCompletesAndProposalIsMarkedStale()
    {
        var s = await PlanningSetupAsync();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.InferenceClients.BeforeResponse = async token =>
        {
            entered.TrySetResult();
            await release.Task.WaitAsync(token);
        };
        try
        {
            await using var scope = fixture.Services(s.Owner, s.Organization);
            var assistant = scope.GetRequiredService<IGrowthPlanningAssistance>();
            var pending = assistant.GenerateAsync(
                new(
                    new(GrowthDraftKind.Baseline, s.Roadmap.Id, null),
                    s.Roadmap.Version,
                    "Previous assessment: Basic yesterday.",
                    []
                ),
                Token
            );
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), Token);
            RoadmapDetail changed;
            await using (var competing = fixture.Services(s.Owner, s.Organization))
                changed = await competing
                    .GetRequiredService<IMyRoadmap>()
                    .SaveAsync(
                        s.Roadmap.Id,
                        new(
                            s.Roadmap.Content with
                            {
                                Notes = "A different planning focus",
                            },
                            s.Roadmap.Version,
                            s.Roadmap.Title
                        ),
                        Token
                    )
                    .WaitAsync(TimeSpan.FromSeconds(10), Token);
            release.TrySetResult();
            var conversation = await pending;
            Assert.True(conversation.IsStale);
            var calls = fixture.InferenceClients.Calls;
            await Assert.ThrowsAsync<GrowthConflictException>(() =>
                assistant.ApplyAsync(
                    conversation.Id,
                    new(conversation.Version, changed.Version, [0]),
                    Token
                )
            );
            Assert.Equal(calls, fixture.InferenceClients.Calls);
        }
        finally
        {
            release.TrySetResult();
            fixture.InferenceClients.BeforeResponse = null;
        }
    }

    [Fact]
    public async Task PlanningAssistance_PermissionRevokedDuringProviderTurn_RejectsAndRetainsNoProposal()
    {
        var s = await PlanningSetupAsync();
        var target = new GrowthDraftTarget(GrowthDraftKind.Baseline, s.Roadmap.Id, null);
        GrowthDraftConversation refinable;
        await using (var scope = fixture.Services(s.Owner, s.Organization))
            refinable = await scope
                .GetRequiredService<IGrowthPlanningAssistance>()
                .GenerateAsync(
                    new(target, s.Roadmap.Version, "Previous assessment: Basic yesterday.", []),
                    Token
                );

        var grantVersion = await RevokeDuringProviderTurnAsync(s, 1, assistant =>
            assistant.RefineAsync(
                refinable.Id,
                new(refinable.Version, "Previous assessment: keep the source."),
                Token
            )
        );
        await using (var scope = fixture.Services(s.Owner, s.Organization))
        {
            var retained = (
                await scope
                    .GetRequiredService<IGrowthPlanningAssistance>()
                    .LatestAsync(target, Token)
            )!;
            Assert.Equal(refinable.Id, retained.Id);
            Assert.Equal(refinable.Version, retained.Version);
            Assert.Equal("review", retained.Status);
            Assert.Equal(refinable.Messages.Count, retained.Messages.Count);
        }

        await RevokeDuringProviderTurnAsync(s, grantVersion, assistant =>
            assistant.GenerateAsync(
                new(target, s.Roadmap.Version, "Previous assessment: Basic last week.", []),
                Token
            )
        );
        await using (var scope = fixture.Services(s.Owner, s.Organization))
        {
            var abandoned = (
                await scope
                    .GetRequiredService<IGrowthPlanningAssistance>()
                    .LatestAsync(target, Token)
            )!;
            Assert.NotEqual(refinable.Id, abandoned.Id);
            Assert.Equal("preparing", abandoned.Status);
            Assert.Null(abandoned.Proposal);
        }
    }

    [Fact]
    public async Task PlanningAssistance_RepeatedDeniedGeneration_SupersedesOnlyMatchingFailures()
    {
        var s = await PlanningSetupAsync();
        var colleague = await MemberAsync(s.Owner, s.Organization);
        await GrantAsync(s.Owner, s.Organization, colleague, GrowthPermissions.MaintainFramework);
        await using var scope = fixture.Services(s.Owner, s.Organization);
        var skill = await scope
            .GetRequiredService<ISkills>()
            .ReviseAsync(s.Skill.Slug, s.Skill.Version, Token);
        var target = new GrowthDraftTarget(GrowthDraftKind.Skill, null, skill.Slug);
        var otherTarget = new GrowthDraftTarget(GrowthDraftKind.Baseline, s.Roadmap.Id, null);
        var request = new GenerateGrowthDraft(target, skill.Version, "Clarify the rubric.", []);
        var assistant = scope.GetRequiredService<IGrowthPlanningAssistance>();
        var usable = await assistant.GenerateAsync(request, Token);
        var calls = fixture.InferenceClients.Calls;

        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 0, 0);
        await DenyAsync(
            colleague,
            request with
            {
                Instruction = "Colleague's rubric instruction.",
            }
        );
        await DenyAsync(
            s.Owner,
            new(otherTarget, s.Roadmap.Version, "Previous assessment: Basic yesterday.", [])
        );
        var instructions = new[] { "First retry.", "Second retry.", "Third retry." };
        foreach (var instruction in instructions)
            await DenyAsync(s.Owner, request with { Instruction = instruction });

        Assert.Equal(calls, fixture.InferenceClients.Calls);
        await using var fresh = fixture.Services(s.Owner, s.Organization);
        var restored = fresh.GetRequiredService<IGrowthPlanningAssistance>();
        var latest = await restored.LatestAsync(target, Token);
        Assert.Equal(usable.Id, latest!.Id);
        Assert.Equal("review", latest.Status);
        Assert.NotNull(latest.Proposal);

        var failures = await ReadPlanningFailuresAsync(s.Organization);
        Assert.Equal(5, failures.Count);
        Assert.Equal("discarded", failures[instructions[0]].Status);
        Assert.Equal("discarded", failures[instructions[1]].Status);
        Assert.Equal("failed", failures[instructions[2]].Status);
        Assert.Equal("failed", failures["Colleague's rubric instruction."].Status);
        Assert.Equal("failed", failures["Previous assessment: Basic yesterday."].Status);

        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var retry = await restored.GenerateAsync(request, Token);
        Assert.Equal("review", retry.Status);
        Assert.Equal(retry.Id, (await restored.LatestAsync(target, Token))!.Id);

        async Task DenyAsync(Guid owner, GenerateGrowthDraft attempt)
        {
            await using var attemptScope = fixture.Services(owner, s.Organization);
            await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
                attemptScope
                    .GetRequiredService<IGrowthPlanningAssistance>()
                    .GenerateAsync(attempt, Token)
            );
        }
    }

    [Fact]
    public async Task PlanningAssistance_OverlappingDeniedGenerations_KeepsOneFailedAttempt()
    {
        var s = await PlanningSetupAsync();
        var target = new GrowthDraftTarget(GrowthDraftKind.Baseline, s.Roadmap.Id, null);
        var request = new GenerateGrowthDraft(
            target,
            s.Roadmap.Version,
            "Previous assessment: Basic yesterday.",
            []
        );
        await using var scope = fixture.Services(s.Owner, s.Organization);
        var usable = await scope
            .GetRequiredService<IGrowthPlanningAssistance>()
            .GenerateAsync(request, Token);
        var calls = fixture.InferenceClients.Calls;
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1, 100000000);

        const string firstInstruction = "Previous assessment: Basic last week.";
        const string secondInstruction = "Previous assessment: Basic last month.";
        var gate = new FailedDraftCommitGate();
        await gate.OverlapAsync(
            fixture.SetupConnectionString,
            token => DenyAsync(firstInstruction, gate, token),
            token => DenyAsync(secondInstruction, null, token),
            Token
        );

        Assert.Equal(calls, fixture.InferenceClients.Calls);
        var failures = await ReadPlanningFailuresAsync(s.Organization);
        Assert.Equal(2, failures.Count);
        Assert.Equal("discarded", failures[firstInstruction].Status);
        Assert.Equal("failed", failures[secondInstruction].Status);

        await using var fresh = fixture.Services(s.Owner, s.Organization);
        var latest = await fresh
            .GetRequiredService<IGrowthPlanningAssistance>()
            .LatestAsync(target, Token);
        Assert.NotNull(latest);
        Assert.Equal(usable.Id, latest.Id);
        Assert.Equal("review", latest.Status);
        Assert.NotNull(latest.Proposal);

        async Task DenyAsync(
            string instruction,
            FailedDraftCommitGate? commitGate,
            CancellationToken cancellationToken
        )
        {
            await using var attempt = fixture.Services(
                s.Owner,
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
                    .GetRequiredService<IGrowthPlanningAssistance>()
                    .GenerateAsync(request with { Instruction = instruction }, cancellationToken)
            );
            Assert.Equal("inference.organization-call-limit", refusal.Code);
        }
    }

    [Fact]
    public async Task PlanningAssistance_PermissionRevokedDuringFailureWait_SkipsFailureWrites()
    {
        var s = await PlanningSetupAsync();
        var target = new GrowthDraftTarget(GrowthDraftKind.Baseline, s.Roadmap.Id, null);
        const string firstInstruction = "Previous assessment: Basic last week.";
        const string secondInstruction = "Previous assessment: Basic last month.";
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 0, 0);

        var gate = new FailedDraftCommitGate();
        Exception? secondError = null;
        await gate.OverlapAsync(
            fixture.SetupConnectionString,
            async token =>
            {
                await using var attempt = fixture.Services(
                    s.Owner,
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
                await using var attempt = fixture.Services(s.Owner, s.Organization);
                secondError = await Record.ExceptionAsync(() =>
                    GenerateAsync(attempt, secondInstruction, token)
                );
            },
            Token,
            whileSecondWaits: async token =>
            {
                await using var administrator = fixture.Services(s.Owner, s.Organization);
                await administrator
                    .GetRequiredService<IBusinessPermissions>()
                    .ChangeAsync(s.Owner, new(GrowthPermissions.ManageOwnRoadmap, false, 1), token);
            }
        );

        var attempts = await ReadPlanningFailuresAsync(s.Organization);
        Assert.Equal(2, attempts.Count);
        Assert.Multiple(
            () => Assert.Equal(("failed", true), attempts[firstInstruction]),
            () => Assert.Equal(("preparing", false), attempts[secondInstruction]),
            () => Assert.IsType<AccessDeniedException>(secondError)
        );

        Task<GrowthDraftConversation> GenerateAsync(
            IServiceProvider services,
            string instruction,
            CancellationToken cancellationToken
        ) =>
            services
                .GetRequiredService<IGrowthPlanningAssistance>()
                .GenerateAsync(new(target, s.Roadmap.Version, instruction, []), cancellationToken);
    }

    private async Task<
        Dictionary<string, (string Status, bool HasFailedActivity)>
    > ReadPlanningFailuresAsync(Guid organization)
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
            FROM growth.planning_draft_conversations c
            LEFT JOIN growth.conversation_entries t ON t."PartitionKey" = c."OrganizationId"::text
                AND t."ConversationKey" = c."Id"::text AND t."Type" = 'instruction'
            WHERE c."OrganizationId" = @organization AND c."Proposal" IS NULL
            """,
            connection
        );
        query.Parameters.AddWithValue("organization", organization);
        await using var reader = await query.ExecuteReaderAsync(Token);
        var failures = new Dictionary<string, (string Status, bool HasFailedActivity)>();
        while (await reader.ReadAsync(Token))
            failures.Add(reader.GetString(1), (reader.GetString(0), reader.GetBoolean(2)));

        return failures;
    }

    [Fact]
    public async Task PlanningAssistance_DeniedRefinement_KeepsTheProposalAndRecordsTheFailure()
    {
        var s = await PlanningSetupAsync();
        var target = new GrowthDraftTarget(GrowthDraftKind.Baseline, s.Roadmap.Id, null);
        await using var scope = fixture.Services(s.Owner, s.Organization);
        var assistant = scope.GetRequiredService<IGrowthPlanningAssistance>();
        var usable = await assistant.GenerateAsync(
            new(target, s.Roadmap.Version, "Previous assessment: Basic yesterday.", []),
            Token
        );

        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 0, 0);
        await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
            assistant.RefineAsync(
                usable.Id,
                new(usable.Version, "Previous assessment: Basic last week."),
                Token
            )
        );

        await using var fresh = fixture.Services(s.Owner, s.Organization);
        var latest = (
            await fresh.GetRequiredService<IGrowthPlanningAssistance>().LatestAsync(target, Token)
        )!;
        Assert.Equal(usable.Id, latest.Id);
        Assert.Equal("review", latest.Status);
        Assert.Equal(usable.Version + 1, latest.Version);
        Assert.NotNull(latest.Proposal);
        Assert.Equal(usable.Messages.Count + 2, latest.Messages.Count);
        Assert.Equal(
            ("user", "Previous assessment: Basic last week."),
            (latest.Messages[^2].Role, latest.Messages[^2].Text)
        );
        Assert.Equal(("activity", "failed"), (latest.Messages[^1].Role, latest.Messages[^1].Text));

        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var retry = await fresh
            .GetRequiredService<IGrowthPlanningAssistance>()
            .RefineAsync(
                latest.Id,
                new(latest.Version, "Previous assessment: Basic last week."),
                Token
            );
        Assert.Equal("review", retry.Status);
        Assert.Equal(latest.Version + 1, retry.Version);
    }

    // Revokes own-roadmap access while the provider turn is held, then restores it for inspection.
    private async Task<long> RevokeDuringProviderTurnAsync(
        PlanningSetup s,
        long grantVersion,
        Func<IGrowthPlanningAssistance, Task> operation
    )
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.InferenceClients.BeforeResponse = async token =>
        {
            entered.TrySetResult();
            await release.Task.WaitAsync(token);
        };
        try
        {
            await using var scope = fixture.Services(s.Owner, s.Organization);
            var pending = operation(scope.GetRequiredService<IGrowthPlanningAssistance>());
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), Token);
            await using var administrator = fixture.Services(s.Owner, s.Organization);
            var grants = administrator.GetRequiredService<IBusinessPermissions>();
            var revoked = await grants
                .ChangeAsync(
                    s.Owner,
                    new(GrowthPermissions.ManageOwnRoadmap, false, grantVersion),
                    Token
                )
                .WaitAsync(TimeSpan.FromSeconds(10), Token);
            release.TrySetResult();
            await Assert.ThrowsAsync<AccessDeniedException>(() => pending);

            var restored = await grants.ChangeAsync(
                s.Owner,
                new(GrowthPermissions.ManageOwnRoadmap, true, revoked.Version),
                Token
            );
            return restored.Version;
        }
        finally
        {
            release.TrySetResult();
            fixture.InferenceClients.BeforeResponse = null;
        }
    }

    [Fact]
    public async Task PlanningAssistance_OversizedInput_RefusesBeforeInferenceOrPrivateRunCreation()
    {
        var s = await PlanningSetupAsync();
        await using var scope = fixture.Services(s.Owner, s.Organization);
        var assistant = scope.GetRequiredService<IGrowthPlanningAssistance>();
        var target = new GrowthDraftTarget(GrowthDraftKind.Baseline, s.Roadmap.Id, null);
        var calls = fixture.InferenceClients.Calls;
        var error = await Assert.ThrowsAsync<GrowthValidationException>(() =>
            assistant.GenerateAsync(
                new(target, s.Roadmap.Version, new string('x', 600000), []),
                Token
            )
        );
        Assert.Equal("growth.assistance.input-too-long", error.Code);
        Assert.Equal(calls, fixture.InferenceClients.Calls);
        Assert.Null(await assistant.LatestAsync(target, Token));
    }

    private async Task<RoadmapDetail> SelectTargetProfileAsync(PlanningSetup s, string guidance)
    {
        await using var setup = fixture.Services(s.Owner, s.Organization);
        var profiles = setup.GetRequiredService<ITargetProfiles>();
        var profile = await profiles.CreateAsync(Token);
        profile = await profiles.SaveDraftAsync(
            profile.Slug,
            new(new("Platform lead", guidance, [new(s.Skill.Slug, 1, "basic")]), profile.Version),
            Token
        );
        profile = await profiles.PublishAsync(profile.Slug, profile.Version, Token);

        return await setup
            .GetRequiredService<IMyRoadmap>()
            .SaveAsync(
                s.Roadmap.Id,
                new(
                    s.Roadmap.Content with
                    {
                        TargetProfile = new(profile.Slug, 1),
                    },
                    s.Roadmap.Version,
                    s.Roadmap.Title
                ),
                Token
            );
    }

    [Fact]
    public async Task PlanningRefinement_SourceChangeOnEarlierWorkflowVersion_Conflicts()
    {
        var s = await PlanningSetupAsync();
        var roadmap = await SelectTargetProfileAsync(s, "Retired-workflow-guidance-41d7");
        await using var scope = fixture.Services(s.Owner, s.Organization);
        var assistant = scope.GetRequiredService<IGrowthPlanningAssistance>();
        var conversation = await assistant.GenerateAsync(
            new(
                new(GrowthDraftKind.Baseline, roadmap.Id, null),
                roadmap.Version,
                "Previous assessment: Basic yesterday, for the selected profile.",
                []
            ),
            Token
        );
        await using (var connection = new NpgsqlConnection(fixture.SetupConnectionString))
        {
            await connection.OpenAsync(Token);
            await using var retire = new NpgsqlCommand(
                """
                UPDATE growth.planning_draft_conversations SET "WorkflowVersion" = 'retired-workflow'
                WHERE "OrganizationId" = @organization AND "Id" = @id
                """,
                connection
            );
            retire.Parameters.AddWithValue("organization", s.Organization);
            retire.Parameters.AddWithValue("id", conversation.Id);
            Assert.Equal(1, await retire.ExecuteNonQueryAsync(Token));
        }

        // A source change would restart the session, but the conversation belongs to a retired workflow.
        await scope
            .GetRequiredService<IMyRoadmap>()
            .SaveAsync(
                roadmap.Id,
                new(roadmap.Content with { TargetProfile = null }, roadmap.Version, roadmap.Title),
                Token
            );

        await using var fresh = fixture.Services(s.Owner, s.Organization);
        var before = fixture.InferenceClients.Calls;
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            fresh
                .GetRequiredService<IGrowthPlanningAssistance>()
                .RefineAsync(
                    conversation.Id,
                    new(
                        conversation.Version,
                        "Previous assessment: plan from the current roadmap."
                    ),
                    Token
                )
        );
        Assert.Equal(before, fixture.InferenceClients.Calls);
    }

    [Fact]
    public async Task PlanningRefinement_DeselectedTargetProfile_StartsFreshWorkingHistory()
    {
        var s = await PlanningSetupAsync();
        const string removed = "Deselected-profile-guidance-5c1e";
        var roadmap = await SelectTargetProfileAsync(s, removed);

        const string firstInstruction =
            "Previous assessment: Basic yesterday, for the selected profile.";
        await using var scope = fixture.Services(s.Owner, s.Organization);
        var conversation = await scope
            .GetRequiredService<IGrowthPlanningAssistance>()
            .GenerateAsync(
                new(
                    new(GrowthDraftKind.Baseline, roadmap.Id, null),
                    roadmap.Version,
                    firstInstruction,
                    []
                ),
                Token
            );
        GrowthRefinementContextAssertions.Sends(fixture.InferenceClients.Requests.Last(), removed);
        // The owner deselects the target profile; its guidance is no longer a planning source.
        await scope
            .GetRequiredService<IMyRoadmap>()
            .SaveAsync(
                roadmap.Id,
                new(roadmap.Content with { TargetProfile = null }, roadmap.Version, roadmap.Title),
                Token
            );

        await using var fresh = fixture.Services(s.Owner, s.Organization);
        var assistant = fresh.GetRequiredService<IGrowthPlanningAssistance>();
        const string restartInstruction = "Previous assessment: plan from the current roadmap.";
        var before = fixture.InferenceClients.Calls;
        conversation = await assistant.RefineAsync(
            conversation.Id,
            new(conversation.Version, restartInstruction),
            Token
        );

        var restarted = fixture.InferenceClients.Requests.Skip(before).ToArray();
        GrowthRefinementContextAssertions.StartsFreshTurn(restarted, removed, firstInstruction);
        GrowthRefinementContextAssertions.Sends(restarted[0], s.Skill.Slug);
        // The visible transcript keeps every submitted instruction.
        Assert.Contains(conversation.Messages, message => message.Text == firstInstruction);

        // Unchanged sources keep the conversation's working history and latest proposal.
        before = fixture.InferenceClients.Calls;
        await assistant.RefineAsync(
            conversation.Id,
            new(conversation.Version, "Previous assessment: keep the date."),
            Token
        );

        var resumed = fixture.InferenceClients.Requests.Skip(before).ToArray();
        GrowthRefinementContextAssertions.ResumesTurn(resumed, restartInstruction);
        Assert.DoesNotContain(resumed[0], message =>
            message.Text.Contains(removed, StringComparison.Ordinal)
        );
    }

    private async Task<PlanningSetup> PlanningSetupAsync()
    {
        var (owner, organization) = await OrganizationAsync();
        var person = await PersonAsync(owner, organization.Id, owner);
        await GrantAsync(owner, organization.Id, owner, GrowthPermissions.ManageOwnRoadmap);
        var (skill, profile) = await FrameworkAsync(owner, organization.Id);
        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 1000, 100000000);
        await using var scope = fixture.Services(owner, organization.Id);
        var roadmaps = scope.GetRequiredService<IMyRoadmap>();
        var roadmap = await roadmaps.CreateAsync(Token);
        roadmap = await roadmaps.SaveAsync(
            roadmap.Id,
            new(
                roadmap.Content with
                {
                    TargetProfile = new(profile.Slug, 1),
                },
                roadmap.Version,
                "Development period"
            ),
            Token
        );
        return new(owner, organization.Id, person.Id, roadmap, skill, profile);
    }

    private sealed record PlanningSetup(
        Guid Owner,
        Guid Organization,
        Guid Person,
        RoadmapDetail Roadmap,
        SkillDetail Skill,
        TargetProfileDetail Profile
    );
}

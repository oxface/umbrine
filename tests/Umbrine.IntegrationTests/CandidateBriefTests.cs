using Gloaming.Tenancy.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class CandidateBriefTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private static readonly string[] Permissions =
    [
        CandidatePermissions.Maintain,
        ConsiderationPermissions.Maintain,
        OpeningPermissions.Maintain,
        OpeningTypePermissions.View,
        HiringPermissions.View,
    ];

    internal async Task<(
        Guid Owner,
        Guid Organization,
        CandidateDetail Candidate,
        OpeningDetail Opening,
        ConsiderationDetail Case
    )> PrepareAsync()
    {
        var data = await new InterviewContentTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        foreach (var permission in Permissions)
            await permissions.ChangeAsync(data.Owner, new(permission, true, 0), Token);
        var openings = scope.GetRequiredService<IOpeningsService>();
        var opening = await openings.CreateAsync(Token);
        opening = await openings.SaveDraftAsync(
            opening.Slug,
            new(
                opening.Draft with
                {
                    Name = "Backend engineer",
                    AdditionalCriteria = [new(data.Criterion.Slug, 1)],
                },
                opening.Version,
                opening.SourceVersion
            ),
            Token
        );
        var candidates = scope.GetRequiredService<ICandidatesService>();
        var candidate = await candidates.CreateAsync(Token);
        candidate = await candidates.SaveAsync(
            candidate.Slug,
            new(new("Synthetic developer", "candidate@example.test", "ATS-42"), candidate.Version),
            Token
        );
        candidate = await candidates.SaveSourcesAsync(
            candidate.Slug,
            new(
                new("The candidate reports building HTTP APIs.", "General recruiter background."),
                candidate.Version
            ),
            Token
        );
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var item = await cases.CreateAsync(new(candidate.Slug, opening.Slug), Token);
        item = await cases.SaveScreeningNotesAsync(
            item.Slug,
            new("Ask for examples of failure testing.", item.Version),
            Token
        );
        return (data.Owner, data.Organization, candidate, opening, item);
    }

    [Fact]
    public async Task CandidateEndpoints_MissingCsrfOrScope_RejectsRequests()
    {
        var subject = "candidate-http-" + Guid.NewGuid();
        var account = await fixture.Account(subject);
        await using var global = fixture.Services(account.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Candidate HTTP", Token);
        await using var scope = fixture.Services(account.Id, organization.Id);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(account.Id, new(CandidatePermissions.Maintain, true, 0), Token);
        using var client = fixture.Client(subject);
        var prefix = $"/api/organizations/{organization.Slug}/hiring";
        Assert.Equal(
            System.Net.HttpStatusCode.BadRequest,
            (await client.PostAsync(prefix + "/candidates", null, Token)).StatusCode
        );
        Assert.Equal(
            System.Net.HttpStatusCode.UnprocessableEntity,
            (await client.GetAsync(prefix + "/candidates?pageSize=101", Token)).StatusCode
        );
        Assert.Equal(
            System.Net.HttpStatusCode.Forbidden,
            (await client.GetAsync(prefix + "/considerations", Token)).StatusCode
        );
    }

    [Fact]
    public async Task Candidates_SharedProfileAndScopedContext_RetainsSeparateOpeningHistory()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var candidates = scope.GetRequiredService<ICandidatesService>();
        Assert.Equal(data.Candidate, await candidates.GetAsync(data.Candidate.Slug, Token));
        Assert.Single(
            (await candidates.ListAsync(new(), "ats-42", null, "name", false, Token)).Items
        );
        var openings = scope.GetRequiredService<IOpeningsService>();
        var another = await openings.CreateAsync(Token);
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var second = await cases.CreateAsync(new(data.Candidate.Slug, another.Slug), Token);
        Assert.Equal(data.Candidate.Sources.CvText, second.Context.CvText);
        second = await cases.SaveScreeningNotesAsync(
            second.Slug,
            new("Private screening", second.Version),
            Token
        );

        await using var restored = fixture.Services(data.Owner, data.Organization);
        var first = await restored
            .GetRequiredService<IConsiderationsService>()
            .GetAsync(data.Case.Slug, Token);
        Assert.Equal(data.Case.Context, first.Context);
        Assert.Equal(
            2,
            (
                await cases.ListAsync(
                    new(),
                    null,
                    data.Candidate.Slug,
                    null,
                    null,
                    null,
                    false,
                    Token
                )
            )
                .Items
                .Count
        );
        Assert.DoesNotContain(
            "Private screening",
            System.Text.Json.JsonSerializer.Serialize(
                await candidates.GetHistoryAsync(data.Candidate.Slug, new(), Token)
            ),
            StringComparison.Ordinal
        );
    }

    [Fact]
    public async Task CandidateBrief_RestartRefineAndApply_PreservesNativeReviewAndRequiresExplicitAdoption()
    {
        using var modelCalls = new ModelCallTransactions(fixture);
        var data = await PrepareAsync();
        CandidateBriefConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            conversation = await scope
                .GetRequiredService<ICandidateBriefConversations>()
                .GenerateProposalAsync(data.Case.Slug, new(data.Case.Version, ""), Token);
            Assert.NotNull(conversation.Proposal);
            modelCalls.AssertOnlyTheAssistantsOwnOpen();
            Assert.Single(conversation.Proposal.Findings);
            Assert.Equal(
                CandidateBriefWarningKind.MissingEvidence,
                Assert.Single(conversation.Proposal.Findings[0].Warnings).Kind
            );
            Assert.Equal(
                "",
                (
                    await scope
                        .GetRequiredService<ICandidateBriefService>()
                        .GetAsync(data.Case.Slug, Token)
                )
                    .Content
                    .Summary
            );
        }

        await using var restored = fixture.Services(data.Owner, data.Organization);
        var conversations = restored.GetRequiredService<ICandidateBriefConversations>();
        var retained = await conversations.GetLatestConversationAsync(data.Case.Slug, Token);
        Assert.Equal(conversation.Id, retained!.Id);
        Assert.Equal(
            CandidateBriefWarningKind.MissingEvidence,
            Assert.Single(retained.Proposal!.Findings[0].Warnings).Kind
        );
        conversation = await conversations.RefineProposalAsync(
            data.Case.Slug,
            conversation.Id,
            new(
                data.Case.Version,
                conversation.Version,
                "Keep the uncertainties and add a discussion reminder."
            ),
            Token
        );
        modelCalls.AssertOnlyTheAssistantsOwnOpen();
        Assert.Equal(2, conversation.Messages.Count(x => x.Role == "user"));
        Assert.Equal(2, conversation.Messages.Count(x => x.Proposal is not null));
        var result = await conversations.ApplyProposalAsync(
            data.Case.Slug,
            conversation.Id,
            new(data.Case.Version, conversation.Version),
            Token
        );
        Assert.Contains("discussion", result.Content.Summary, StringComparison.Ordinal);
        Assert.Equal(data.Case.Version + 1, result.Version);
        Assert.Equal(data.Case.Context, result.Context);
        Assert.Equal(
            "applied",
            (await conversations.GetLatestConversationAsync(data.Case.Slug, Token))!.Status
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            conversations.ApplyProposalAsync(
                data.Case.Slug,
                conversation.Id,
                new(result.Version, conversation.Version),
                Token
            )
        );
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var read = await fresh
            .GetRequiredService<ICandidateBriefService>()
            .GetAsync(data.Case.Slug, Token);
        Assert.Equal(result.Content.Summary, read.Content.Summary);
        Assert.Equal(
            CandidateBriefWarningKind.MissingEvidence,
            Assert.Single(read.Content.Findings[0].Warnings).Kind
        );
        Assert.Throws<NotSupportedException>(() =>
            ((IList<CandidateBriefWarning>)read.Content.Findings[0].Warnings).Clear()
        );
        Assert.Throws<NotSupportedException>(() =>
            ((IList<CandidateBriefFinding>)read.Content.Findings).Clear()
        );
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)read.Content.Findings[0].SourceKeys).Clear()
        );
        Assert.Contains(
            (
                await fresh
                    .GetRequiredService<IConsiderationsService>()
                    .GetHistoryAsync(data.Case.Slug, new(), Token)
            ).Items,
            x => x.Action == "consideration.brief-applied"
        );
    }

    [Fact]
    public async Task CandidateBrief_ManualWarningReplacement_PersistsOrderedRowsAndAuditWithoutChangingSources()
    {
        var data = await PrepareAsync();
        var criterion = data.Opening.Source.Criteria[0].CriterionSlug;
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<ICandidateBriefService>();
        var initial = await service.GetAsync(data.Case.Slug, Token);
        var incomplete = new CandidateBriefContent(
            "Human preparation.",
            [
                new(criterion, "Reported APIs", "Clarify details", ["cv"])
                {
                    Warnings = [new(CandidateBriefWarningKind.MissingEvidence, "", [])],
                },
            ]
        );
        var first = await service.SaveAsync(
            data.Case.Slug,
            new(incomplete, initial.Version, initial.SourceVersion),
            Token
        );
        Assert.Equal("", Assert.Single(first.Content.Findings[0].Warnings).Message);
        var complete = incomplete with
        {
            Findings =
            [
                incomplete.Findings[0] with
                {
                    Warnings =
                    [
                        new(
                            CandidateBriefWarningKind.MissingEvidence,
                            "Clarify failure recovery.",
                            ["cv"]
                        ),
                        new(
                            CandidateBriefWarningKind.MissingEvidence,
                            "Ask for testing examples.",
                            ["screening-notes"]
                        ),
                    ],
                },
            ],
        };
        var saved = await service.SaveAsync(
            data.Case.Slug,
            new(complete, first.Version, first.SourceVersion),
            Token
        );
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var restored = await fresh
            .GetRequiredService<ICandidateBriefService>()
            .GetAsync(data.Case.Slug, Token);
        Assert.Collection(
            restored.Content.Findings[0].Warnings,
            warning => Assert.Equal("Clarify failure recovery.", warning.Message),
            warning => Assert.Equal("Ask for testing examples.", warning.Message)
        );
        Assert.Equal(
            "screening-notes",
            Assert.Single(restored.Content.Findings[0].Warnings[1].SourceKeys)
        );
        Assert.Equal(data.Case.Context, restored.Context);
        var history = await fresh
            .GetRequiredService<IConsiderationsService>()
            .GetHistoryAsync(data.Case.Slug, new(), Token);
        Assert.Contains(history.Items, entry =>
            entry.Action == "consideration.brief-saved"
            && entry
                .Details.ToString()
                .Contains("Clarify failure recovery.", StringComparison.Ordinal)
        );
        var removed = await service.SaveAsync(
            data.Case.Slug,
            new(
                complete with
                {
                    Findings = [complete.Findings[0] with { Warnings = [] }],
                },
                saved.Version,
                saved.SourceVersion
            ),
            Token
        );
        Assert.Empty(removed.Content.Findings[0].Warnings);
        var db = scope.GetRequiredService<HiringDbContext>();
        var count = await db
            .Database.SqlQuery<int>(
                $"SELECT count(*)::integer AS \"Value\" FROM hiring.candidate_brief_warnings w JOIN hiring.considerations c ON w.\"OrganizationId\" = c.\"OrganizationId\" AND w.\"ConsiderationId\" = c.\"Id\" WHERE c.\"OrganizationId\" = {data.Organization} AND c.\"Slug\" = {data.Case.Slug}"
            )
            .SingleAsync(Token);
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task CandidateBrief_IncompatibleWorkflowVersion_RejectsResumeBeforeInference()
    {
        var data = await PrepareAsync();
        CandidateBriefConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            conversation = await scope
                .GetRequiredService<ICandidateBriefConversations>()
                .GenerateProposalAsync(data.Case.Slug, new(data.Case.Version, ""), Token);
            var db = scope.GetRequiredService<HiringDbContext>();
            await db.Database.ExecuteSqlAsync(
                $"UPDATE hiring.candidate_brief_conversations SET \"WorkflowVersion\" = {"unsupported-definition"} WHERE \"OrganizationId\" = {data.Organization} AND \"Id\" = {conversation.Id}",
                Token
            );
        }

        var calls = fixture.InferenceClients.Calls;
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var service = fresh.GetRequiredService<ICandidateBriefConversations>();
        Assert.Null(await service.GetLatestConversationAsync(data.Case.Slug, Token));
        await Assert.ThrowsAsync<ConsiderationNotFoundException>(() =>
            service.RefineProposalAsync(
                data.Case.Slug,
                conversation.Id,
                new(data.Case.Version, conversation.Version, "Refine"),
                Token
            )
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CandidateBrief_ForeignTenantWarningEdit_RejectsNestedWrite(bool asynchronous)
    {
        var data = await PrepareAsync();
        object warning;
        await using (var source = fixture.Services(data.Owner, data.Organization))
        {
            var service = source.GetRequiredService<ICandidateBriefService>();
            var brief = await service.GetAsync(data.Case.Slug, Token);
            await service.SaveAsync(
                data.Case.Slug,
                new(
                    new(
                        "Prepare",
                        [
                            new(data.Opening.Source.Criteria[0].CriterionSlug, "", "Clarify", [])
                            {
                                Warnings =
                                [
                                    new(
                                        CandidateBriefWarningKind.MissingEvidence,
                                        "Clarify evidence.",
                                        []
                                    ),
                                ],
                            },
                        ]
                    ),
                    brief.Version,
                    brief.SourceVersion
                ),
                Token
            );
            warning = source
                .GetRequiredService<HiringDbContext>()
                .ChangeTracker.Entries()
                .Single(e => e.Metadata.ClrType.Name == "CandidateBriefWarningRow")
                .Entity;
        }

        var other = await PrepareAsync();
        await using var target = fixture.Services(other.Owner, other.Organization);
        var db = target.GetRequiredService<HiringDbContext>();
        db.Attach(warning);
        db.Entry(warning).Property("Message").CurrentValue = "Foreign edit";
        db.Entry(warning).State = EntityState.Modified;
        if (asynchronous)
            await Assert.ThrowsAsync<TenantOwnershipException>(() => db.SaveChangesAsync(Token));
        else
            Assert.Throws<TenantOwnershipException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task CandidateBrief_ContextAndProfileChanges_RejectsStaleProposalUntilRefined()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var conversations = scope.GetRequiredService<ICandidateBriefConversations>();
        var conversation = await conversations.GenerateProposalAsync(
            data.Case.Slug,
            new(data.Case.Version, ""),
            Token
        );
        var candidates = scope.GetRequiredService<ICandidatesService>();
        await candidates.SaveAsync(
            data.Candidate.Slug,
            new(data.Candidate.Profile with { Name = "Renamed candidate" }, data.Candidate.Version),
            Token
        );
        Assert.True(
            (await conversations.GetLatestConversationAsync(data.Case.Slug, Token))!.IsStale
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            conversations.ApplyProposalAsync(
                data.Case.Slug,
                conversation.Id,
                new(data.Case.Version, conversation.Version),
                Token
            )
        );
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var updated = await cases.SaveScreeningNotesAsync(
            data.Case.Slug,
            new("Revised screening evidence.", data.Case.Version),
            Token
        );
        conversation = await conversations.RefineProposalAsync(
            data.Case.Slug,
            conversation.Id,
            new(updated.Version, conversation.Version, "Use the revised sources."),
            Token
        );
        Assert.False(conversation.IsStale);
        await conversations.ApplyProposalAsync(
            data.Case.Slug,
            conversation.Id,
            new(updated.Version, conversation.Version),
            Token
        );
    }

    [Fact]
    public async Task Consideration_OtherMaintainer_CannotReadUntilExplicitViewAllGrant()
    {
        var data = await PrepareAsync();
        var other = (await fixture.Account("candidate-other-" + Guid.NewGuid())).Id;
        await using var owner = fixture.Services(data.Owner, data.Organization);
        var privateConversation = await owner
            .GetRequiredService<ICandidateBriefConversations>()
            .GenerateProposalAsync(
                data.Case.Slug,
                new(data.Case.Version, "My private drafting instruction"),
                Token
            );
        await using (var connection = new Npgsql.NpgsqlConnection(fixture.SetupConnectionString))
        {
            await connection.OpenAsync(Token);
            await using var command = new Npgsql.NpgsqlCommand(
                "INSERT INTO access.memberships (\"OrganizationId\", \"UserId\", \"IsActive\", \"CanAdminister\", \"CanManageBusinessGrants\", \"Version\", \"AdmittedAt\") VALUES (@org, @user, true, false, false, 1, now())",
                connection
            );
            command.Parameters.AddWithValue("org", data.Organization);
            command.Parameters.AddWithValue("user", other);
            await command.ExecuteNonQueryAsync(Token);
        }

        var permissions = owner.GetRequiredService<IBusinessPermissions>();
        foreach (var permission in Permissions)
            await permissions.ChangeAsync(other, new(permission, true, 0), Token);
        await using var outsider = fixture.Services(other, data.Organization);
        var cases = outsider.GetRequiredService<IConsiderationsService>();
        Assert.Empty(
            (await cases.ListAsync(new(), null, null, null, null, null, false, Token)).Items
        );
        await Assert.ThrowsAsync<ConsiderationNotFoundException>(() =>
            cases.GetAsync(data.Case.Slug, Token)
        );
        await Assert.ThrowsAsync<ConsiderationNotFoundException>(() =>
            cases.GetHistoryAsync(data.Case.Slug, new(), Token)
        );
        await Assert.ThrowsAsync<ConsiderationNotFoundException>(() =>
            outsider
                .GetRequiredService<ICandidateBriefConversations>()
                .GetLatestConversationAsync(data.Case.Slug, Token)
        );
        await permissions.ChangeAsync(other, new(ConsiderationPermissions.ViewAll, true, 0), Token);
        Assert.Single(
            (await cases.ListAsync(new(), null, null, null, null, null, false, Token)).Items
        );
        Assert.Equal(data.Case.Slug, (await cases.GetAsync(data.Case.Slug, Token)).Slug);
        Assert.Null(
            await outsider
                .GetRequiredService<ICandidateBriefConversations>()
                .GetLatestConversationAsync(data.Case.Slug, Token)
        );
        await Assert.ThrowsAsync<ConsiderationNotFoundException>(() =>
            outsider
                .GetRequiredService<ICandidateBriefConversations>()
                .RefineProposalAsync(
                    data.Case.Slug,
                    privateConversation.Id,
                    new(
                        data.Case.Version,
                        privateConversation.Version,
                        "Read another author's private draft"
                    ),
                    Token
                )
        );
    }

    [Fact]
    public async Task Consideration_ArchiveAndRestore_RetainsContextAndBlocksDraftingWhileArchived()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var archived = await cases.SetArchivedAsync(
            data.Case.Slug,
            new(true, data.Case.Version),
            Token
        );
        Assert.Empty(
            (await cases.ListAsync(new(), null, null, null, null, null, false, Token)).Items
        );
        Assert.Single(
            (await cases.ListAsync(new(), null, null, null, "archived", null, false, Token)).Items
        );
        Assert.Equal(data.Case.Context, archived.Context);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            scope
                .GetRequiredService<ICandidateBriefConversations>()
                .GenerateProposalAsync(data.Case.Slug, new(archived.Version, ""), Token)
        );
        var restored = await cases.SetArchivedAsync(
            data.Case.Slug,
            new(false, archived.Version),
            Token
        );
        var brief = await scope
            .GetRequiredService<ICandidateBriefService>()
            .GetAsync(restored.Slug, Token);
        var source = brief.Opening.Source.Criteria[0].CriterionSlug;
        var saved = await scope
            .GetRequiredService<ICandidateBriefService>()
            .SaveAsync(
                restored.Slug,
                new(
                    new(
                        "Manual brief",
                        [new(source, "Reported HTTP APIs", "Ask about recovery", ["cv"])]
                    ),
                    restored.Version,
                    brief.SourceVersion
                ),
                Token
            );
        var revised = await scope
            .GetRequiredService<ICandidateBriefService>()
            .SaveAsync(
                restored.Slug,
                new(
                    new(
                        "Changed",
                        [
                            new(
                                source,
                                "Reported API experience",
                                "Ask for examples",
                                ["screening-notes", "cv"]
                            ),
                        ]
                    ),
                    saved.Version,
                    saved.SourceVersion
                ),
                Token
            );
        Assert.Equal(2, revised.Content.Findings[0].SourceKeys.Count);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            cases.SaveScreeningNotesAsync(
                restored.Slug,
                new(restored.Context.ScreeningNotes, restored.Version),
                Token
            )
        );
    }

    [Fact]
    public async Task Consideration_ForeignTenantAndDuplicateReferences_RejectsAccessAndCreation()
    {
        var data = await PrepareAsync();
        await using var owner = fixture.Services(data.Owner, data.Organization);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            owner
                .GetRequiredService<IConsiderationsService>()
                .CreateAsync(new(data.Candidate.Slug, data.Opening.Slug), Token)
        );
        var foreign = await PrepareAsync();
        await using var other = fixture.Services(foreign.Owner, foreign.Organization);
        await Assert.ThrowsAsync<CandidateNotFoundException>(() =>
            other.GetRequiredService<ICandidatesService>().GetAsync(data.Candidate.Slug, Token)
        );
        await Assert.ThrowsAsync<ConsiderationNotFoundException>(() =>
            other.GetRequiredService<IConsiderationsService>().GetAsync(data.Case.Slug, Token)
        );
        await Assert.ThrowsAsync<ConsiderationNotFoundException>(() =>
            other.GetRequiredService<ICandidateBriefService>().GetAsync(data.Case.Slug, Token)
        );
    }
}

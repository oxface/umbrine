using System.Net;
using System.Net.Http.Json;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Handbook.Contracts;
using Umbrine.Handbook.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class HandbookPageTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handbook_DraftAndPublicationPermissionsAreIndependent_ReaderOnlySeesPublishedSnapshots()
    {
        var (owner, organization) = await CreateOrganizationAsync();
        await using var administration = fixture.Services(owner, organization.Id);
        var editor = await AdmitMemberAsync(administration);
        var publisher = await AdmitMemberAsync(administration);
        var reader = await AdmitMemberAsync(administration);
        var grants = administration.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(editor, new(HandbookPermissions.ManageDrafts, true, 0), Token);
        await grants.ChangeAsync(publisher, new(HandbookPermissions.Publish, true, 0), Token);

        await using var editorScope = fixture.Services(editor, organization.Id);
        await using var publisherScope = fixture.Services(publisher, organization.Id);
        await using var readerScope = fixture.Services(reader, organization.Id);
        var drafts = editorScope.GetRequiredService<IHandbookAuthoring>();
        var publications = publisherScope.GetRequiredService<IHandbookAuthoring>();
        var published = readerScope.GetRequiredService<IHandbookReader>();

        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            administration.GetRequiredService<IHandbookAuthoring>().ListAsync(Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            readerScope.GetRequiredService<IHandbookAuthoring>().ListAsync(Token)
        );
        Assert.Empty(await published.ListAsync(Token));
        var initial = await drafts.CreateAsync(new("leave", "", "", 10, ""), Token);
        Assert.Null(initial.PublishedVersion);
        Assert.Empty(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(readerScope, "handbook.", Token)
        );
        await Assert.ThrowsAsync<HandbookPageNotFoundException>(() =>
            published.GetAsync(initial.Slug, Token)
        );
        var authorCatalogue = await drafts.ListAsync(Token);
        Assert.True(authorCatalogue.CanManageDrafts);
        Assert.False(authorCatalogue.CanPublish);
        Assert.Equal(initial.Slug, Assert.Single(authorCatalogue.Pages).Slug);

        var publisherCatalogue = await publications.ListAsync(Token);
        Assert.False(publisherCatalogue.CanManageDrafts);
        Assert.True(publisherCatalogue.CanPublish);
        await Assert.ThrowsAsync<HandbookValidationException>(() =>
            publications.PublishAsync(initial.Slug, initial.Version, Token)
        );
        const string source = "# Leave\r\n\r\nRead the annual leave rules.  \n";
        var request = new SaveHandbookPageDraft("Leave", "Policies", 20, source, initial.Version);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            publications.SaveDraftAsync(initial.Slug, request, Token)
        );
        var saved = await drafts.SaveDraftAsync(initial.Slug, request, Token);
        Assert.Equal(source, saved.Markdown);
        await Assert.ThrowsAsync<HandbookConflictException>(() =>
            drafts.SaveDraftAsync(initial.Slug, request, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            drafts.PublishAsync(saved.Slug, saved.Version, Token)
        );
        await using var firstPublication = fixture.Services(publisher, organization.Id);
        var first = await firstPublication
            .GetRequiredService<IHandbookAuthoring>()
            .PublishAsync(saved.Slug, saved.Version, Token);
        Assert.Equal(first.Version, first.PublishedVersion);
        var notice = Assert.Single(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(readerScope, "handbook.", Token)
        );
        Assert.Equal("handbook.published", notice.Key.Kind);
        Assert.Equal(first.Version, notice.Key.Occurrence);
        Assert.Equal("/handbook/pages/leave", notice.Path);
        Assert.Equal("Leave", notice.Title);
        var summary = Assert.Single(await published.ListAsync(Token));
        Assert.Equal(new HandbookPageSummary("leave", "Leave", "Policies", 20), summary);
        Assert.Equal(source, (await published.GetAsync(first.Slug, Token)).Markdown);

        await using var newEditScope = fixture.Services(editor, organization.Id);
        var newDraft = await newEditScope
            .GetRequiredService<IHandbookAuthoring>()
            .SaveDraftAsync(
                first.Slug,
                new("Leave in 2027", "Benefits", 30, "# Upcoming rules", first.Version),
                Token
            );
        Assert.Equal(first.PublishedVersion, newDraft.PublishedVersion);
        Assert.Equal(
            notice,
            Assert.Single(
                await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(
                    readerScope,
                    "handbook.",
                    Token
                )
            )
        );
        Assert.Equal(summary, Assert.Single(await published.ListAsync(Token)));
        Assert.Equal(source, (await published.GetAsync(first.Slug, Token)).Markdown);

        await using var freshPublication = fixture.Services(publisher, organization.Id);
        var updated = await freshPublication
            .GetRequiredService<IHandbookAuthoring>()
            .PublishAsync(newDraft.Slug, newDraft.Version, Token);
        Assert.Equal(updated.Version, updated.PublishedVersion);
        var replacement = Assert.Single(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(readerScope, "handbook.", Token)
        );
        Assert.Equal(updated.Version, replacement.Key.Occurrence);
        Assert.Equal("Leave in 2027", replacement.Title);
        Assert.Equal(
            new PublishedHandbookPage(
                "leave",
                "Leave in 2027",
                "Benefits",
                30,
                "# Upcoming rules",
                updated.Version
            ),
            await published.GetAsync(updated.Slug, Token)
        );
        var history = await freshPublication
            .GetRequiredService<HandbookDbContext>()
            .Set<AuditRecord>()
            .Where(entry => entry.Action == "handbook.page-published")
            .OrderBy(entry => entry.OccurredAt)
            .ToArrayAsync(Token);
        Assert.Equal(2, history.Length);
    }

    [Fact]
    public async Task Handbook_PublishedReadsAreTenantScopedAndRecheckAdmission_OnlyAdmittedTenantCanRead()
    {
        var (owner, organization) = await CreateOrganizationAsync();
        var (otherOwner, otherOrganization) = await CreateOrganizationAsync();
        await using var administration = fixture.Services(owner, organization.Id);
        var reader = await AdmitMemberAsync(administration);
        await GrantAuthorAndPublisherAsync(administration, owner);
        var author = administration.GetRequiredService<IHandbookAuthoring>();
        var created = await author.CreateAsync(
            new("holidays", "Holidays", "Policies", 0, "# Holidays"),
            Token
        );
        await author.PublishAsync(created.Slug, created.Version, Token);

        await using var foreign = fixture.Services(otherOwner, otherOrganization.Id);
        var foreignReader = foreign.GetRequiredService<IHandbookReader>();
        await Assert.ThrowsAsync<HandbookPageNotFoundException>(() =>
            foreignReader.GetAsync(created.Slug, Token)
        );
        Assert.Empty(await foreignReader.ListAsync(Token));
        await GrantAuthorAndPublisherAsync(foreign, otherOwner);
        var sameSlug = await foreign
            .GetRequiredService<IHandbookAuthoring>()
            .CreateAsync(
                new("holidays", "Also holidays", "Policies", 0, "# Different organization"),
                Token
            );
        Assert.Equal(created.Slug, sameSlug.Slug);

        await using var readerScope = fixture.Services(reader, organization.Id);
        var oldReader = readerScope.GetRequiredService<IHandbookReader>();
        Assert.Single(await oldReader.ListAsync(Token));
        var organizationAccess = administration.GetRequiredService<IOrganizationAccess>();
        var member = (await organizationAccess.ListMembersAsync(Token)).Single(item =>
            item.UserId == reader
        );
        await organizationAccess.SuspendMembershipAsync(reader, member.Version, Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            oldReader.GetAsync(created.Slug, Token)
        );
    }

    [Fact]
    public async Task Handbook_PagesSharePosition_ListsSortByTitleThenAddress()
    {
        var (owner, organization) = await CreateOrganizationAsync();
        await using var administration = fixture.Services(owner, organization.Id);
        await GrantAuthorAndPublisherAsync(administration, owner);
        var author = administration.GetRequiredService<IHandbookAuthoring>();
        foreach (
            var page in new[]
            {
                new CreateHandbookPage("benefits-z", "Benefits", "Policies", 10, "# Benefits"),
                new CreateHandbookPage("absences", "Absences", "Policies", 10, "# Absences"),
                new CreateHandbookPage("benefits-a", "Benefits", "Policies", 10, "# Benefits"),
                new CreateHandbookPage("first", "Welcome", "Policies", 5, "# Welcome"),
            }
        )
        {
            var draft = await author.CreateAsync(page, Token);
            await author.PublishAsync(draft.Slug, draft.Version, Token);
        }

        string[] expected = ["first", "absences", "benefits-a", "benefits-z"];
        Assert.Equal(expected, (await author.ListAsync(Token)).Pages.Select(page => page.Slug));
        var reader = administration.GetRequiredService<IHandbookReader>();
        Assert.Equal(expected, (await reader.ListAsync(Token)).Select(page => page.Slug));
    }

    [Fact]
    public async Task Handbook_HttpCrudRequiresCsrf_ReaderGetsOnlyPublishedDocument()
    {
        var subject = Guid.NewGuid().ToString();
        var (owner, organization) = await CreateOrganizationAsync(subject);
        await using var administration = fixture.Services(owner, organization.Id);
        await GrantAuthorAndPublisherAsync(administration, owner);
        using var client = fixture.Client(subject);
        var basePath = $"/api/organizations/{organization.Slug}/handbook";
        using var noProof = await client.PostAsJsonAsync(
            $"{basePath}/authoring/pages",
            new CreateHandbookPage("insurance", "Insurance", "Benefits", 0, "# Policy"),
            Token
        );
        Assert.Equal(HttpStatusCode.BadRequest, noProof.StatusCode);
        var session = await client.GetFromJsonAsync<TestHandbookSession>("/api/session", Token);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!.CsrfToken);

        using var reserved = await client.PostAsJsonAsync(
            $"{basePath}/authoring/pages",
            new CreateHandbookPage("calendar", "Calendar", "Benefits", 0, "# Policy"),
            Token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, reserved.StatusCode);

        using var created = await client.PostAsJsonAsync(
            $"{basePath}/authoring/pages",
            new CreateHandbookPage("insurance", "Insurance", "Benefits", 0, "# Policy"),
            Token
        );
        created.EnsureSuccessStatusCode();
        var draft = await created.Content.ReadFromJsonAsync<HandbookPageDraft>(Token);

        using var duplicate = await client.PostAsJsonAsync(
            $"{basePath}/authoring/pages",
            new CreateHandbookPage("insurance", "Other heading", "Benefits", 0, "# Different"),
            Token
        );
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        using var unlisted = await client.GetAsync($"{basePath}/pages/insurance", Token);
        Assert.Equal(HttpStatusCode.NotFound, unlisted.StatusCode);
        using var publication = await client.PostAsJsonAsync(
            $"{basePath}/authoring/pages/insurance/publish",
            new PublishHandbookPage(draft!.Version),
            Token
        );
        publication.EnsureSuccessStatusCode();
        var page = await client.GetFromJsonAsync<PublishedHandbookPage>(
            $"{basePath}/pages/insurance",
            Token
        );
        Assert.Equal("# Policy", page!.Markdown);
    }

    [Fact]
    public async Task HandbookAssistant_ResumesPrivateProposalAndRejectsStaleVersion_PreservesPageDraft()
    {
        var (owner, organization) = await CreateOrganizationAsync();
        await using var administration = fixture.Services(owner, organization.Id);
        var colleague = await AdmitMemberAsync(administration);
        var publisher = await AdmitMemberAsync(administration);
        var grants = administration.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner, new(HandbookPermissions.ManageDrafts, true, 0), Token);
        await grants.ChangeAsync(colleague, new(HandbookPermissions.ManageDrafts, true, 0), Token);
        await grants.ChangeAsync(publisher, new(HandbookPermissions.Publish, true, 0), Token);

        var authoring = administration.GetRequiredService<IHandbookAuthoring>();
        var draft = await authoring.CreateAsync(
            new("remote-work", "Remote work", "Workplace", 10, "Existing business draft."),
            Token
        );
        var request = new DraftHandbookMarkdown(
            "Private policy notes. Employees may work remotely twice a week.",
            "Unsaved changes in the editor.",
            draft.Version,
            0
        );
        var assistant = administration.GetRequiredService<IHandbookDraftAssistant>();
        Assert.False((await assistant.GetAsync(draft.Slug, Token)).IsConfigured);
        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 1000, 100000000);
        Assert.True((await assistant.GetAsync(draft.Slug, Token)).IsConfigured);
        var first = Assert.IsType<HandbookDraftConversation>(
            (await assistant.SendAsync(draft.Slug, request, Token)).Conversation
        );
        Assert.Contains("Plan your remote days", first.ProposedMarkdown);
        Assert.Equal(request.EditorMarkdown, first.EditorMarkdown);
        Assert.Equal(draft, await authoring.GetAsync(draft.Slug, Token));
        Assert.Empty(await administration.GetRequiredService<IHandbookReader>().ListAsync(Token));

        await using var colleagueScope = fixture.Services(colleague, organization.Id);
        Assert.Null(
            (
                await colleagueScope
                    .GetRequiredService<IHandbookDraftAssistant>()
                    .GetAsync(draft.Slug, Token)
            ).Conversation
        );
        await using var publisherScope = fixture.Services(publisher, organization.Id);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            publisherScope.GetRequiredService<IHandbookDraftAssistant>().GetAsync(draft.Slug, Token)
        );

        await using var authorScope = fixture.Services(owner, organization.Id);
        var resumed = authorScope.GetRequiredService<IHandbookDraftAssistant>();
        var stored = Assert.IsType<HandbookDraftConversation>(
            (await resumed.GetAsync(draft.Slug, Token)).Conversation
        );
        Assert.Equal(request.Instruction, Assert.Single(stored.Instructions));
        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 0, 0);
        var disabled = await resumed.GetAsync(draft.Slug, Token);
        Assert.False(disabled.IsConfigured);
        Assert.Equal(stored.Version, disabled.Conversation!.Version);
        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 1000, 100000000);
        await Assert.ThrowsAsync<HandbookConflictException>(() =>
            resumed.SendAsync(draft.Slug, request, Token)
        );
        var refined = Assert.IsType<HandbookDraftConversation>(
            (
                await resumed.SendAsync(
                    draft.Slug,
                    request with
                    {
                        ExpectedConversationVersion = stored.Version,
                        Instruction = "Use a checklist.",
                    },
                    Token
                )
            ).Conversation
        );
        Assert.Contains("Before working remotely", refined.ProposedMarkdown);
        Assert.Equal(2, refined.Instructions.Count);

        var updated = await authoring.SaveDraftAsync(
            draft.Slug,
            new(draft.Title, draft.Section, draft.Position, "A new saved draft.", draft.Version),
            Token
        );
        var calls = fixture.InferenceClients.Calls;
        await Assert.ThrowsAsync<HandbookConflictException>(() =>
            resumed.SendAsync(
                draft.Slug,
                request with
                {
                    ExpectedConversationVersion = refined.Version,
                },
                Token
            )
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
        Assert.Equal(updated, await authoring.GetAsync(draft.Slug, Token));
    }

    private async Task<(Guid Owner, OrganizationSummary Organization)> CreateOrganizationAsync(
        string? subject = null
    )
    {
        var owner = await fixture.Account(subject ?? Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        return (
            owner.Id,
            await global.GetRequiredService<IOrganizationAccess>().CreateAsync("Handbook", Token)
        );
    }

    private async Task<Guid> AdmitMemberAsync(IServiceProvider administration)
    {
        var email = $"{Guid.NewGuid():N}@example.test";
        var newMember = await fixture.Account(Guid.NewGuid().ToString());
        var invitation = await administration
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using var guest = fixture.Services(newMember.Id, null, email);
        await guest
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invitation.Token, Token);
        return newMember.Id;
    }

    private static async Task GrantAuthorAndPublisherAsync(IServiceProvider scope, Guid actor)
    {
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(actor, new(HandbookPermissions.ManageDrafts, true, 0), Token);
        await grants.ChangeAsync(actor, new(HandbookPermissions.Publish, true, 0), Token);
    }

    private sealed record TestHandbookSession(string CsrfToken);
}

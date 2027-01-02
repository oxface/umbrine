using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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
            .AsNoTracking()
            .ToArrayAsync(Token);
        Assert.Equal(5, history.Length);
        Assert.All(history, entry =>
        {
            Assert.Equal(organization.Id.ToString("D"), entry.TenantKey);
            Assert.Equal("page", entry.SubjectType);
            Assert.Equal(2, entry.SchemaVersion);
        });
        var createdHistory = history.Single(entry => entry.Action == "handbook.page-created");
        Assert.Equal(JsonValueKind.Null, createdHistory.Details.GetProperty("Before").ValueKind);
        var createdState = ReadSnapshot(createdHistory, "After");
        Assert.NotNull(createdHistory.SubjectKey);
        Assert.Equal(Guid.Parse(createdHistory.SubjectKey), createdState.Id);
        Assert.Equal(organization.Id, createdState.OrganizationId);
        Assert.Equal(initial.Slug, createdState.Slug);
        Assert.Equal(initial.Version, createdState.Version);
        Assert.Equal(new HandbookAuditContent("", "", 10, ""), createdState.Draft);
        Assert.Null(createdState.Published);
        Assert.Null(createdState.PublishedVersion);
        Assert.Null(createdState.PublishedAt);

        var savedHistory = ChangeAt(saved.Version);
        var savedState = ReadSnapshot(savedHistory, "After");
        Assert.Equal(createdState, ReadSnapshot(savedHistory, "Before"));
        Assert.Equal(
            createdState with
            {
                Version = saved.Version,
                Draft = new("Leave", "Policies", 20, source),
            },
            savedState
        );
        var firstHistory = ChangeAt(first.Version);
        var firstState = ReadSnapshot(firstHistory, "After");
        Assert.Equal(savedState, ReadSnapshot(firstHistory, "Before"));
        Assert.NotNull(firstState.PublishedAt);
        Assert.Equal(
            savedState with
            {
                Version = first.Version,
                PublishedVersion = first.PublishedVersion,
                PublishedAt = firstState.PublishedAt,
                Published = savedState.Draft,
            },
            firstState
        );
        var editedHistory = ChangeAt(newDraft.Version);
        var editedState = ReadSnapshot(editedHistory, "After");
        AssertPersistedSnapshot(firstState, ReadSnapshot(editedHistory, "Before"));
        AssertPersistedSnapshot(
            firstState with
            {
                Version = newDraft.Version,
                Draft = new("Leave in 2027", "Benefits", 30, "# Upcoming rules"),
            },
            editedState
        );
        var updatedHistory = ChangeAt(updated.Version);
        var updatedState = ReadSnapshot(updatedHistory, "After");
        AssertPersistedSnapshot(editedState, ReadSnapshot(updatedHistory, "Before"));
        Assert.NotNull(updatedState.PublishedAt);
        Assert.Equal(
            editedState with
            {
                Version = updated.Version,
                PublishedVersion = updated.PublishedVersion,
                PublishedAt = updatedState.PublishedAt,
                Published = editedState.Draft,
            },
            updatedState
        );
        Assert.Equal(editor.ToString("D"), savedHistory.ActorKey);
        Assert.Equal(editor.ToString("D"), editedHistory.ActorKey);
        Assert.Equal(publisher.ToString("D"), firstHistory.ActorKey);
        Assert.Equal(publisher.ToString("D"), updatedHistory.ActorKey);
        Assert.Equal("handbook.page-published", firstHistory.Action);
        Assert.Equal("handbook.page-published", updatedHistory.Action);

        AuditRecord ChangeAt(long version) =>
            history.Single(entry => ReadSnapshot(entry, "After").Version == version);
    }

    [Fact]
    public async Task HandbookReview_OtherAuthorizedPublisherPublishes_ClosesSavedRevisionWithAttribution()
    {
        var subject = Guid.NewGuid().ToString();
        var (owner, organization) = await CreateOrganizationAsync(subject);
        await using var administration = fixture.Services(owner, organization.Id);
        await GrantAuthorAndPublisherAsync(administration, owner);
        var reviewer = await AdmitMemberAsync(administration);
        await administration
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(reviewer, new(HandbookPermissions.Publish, true, 0), Token);
        using var client = fixture.Client(subject);
        var session = await client.GetFromJsonAsync<TestHandbookSession>("/api/session", Token);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!.CsrfToken);
        var pages = $"/api/organizations/{organization.Slug}/handbook/authoring/pages";
        using var created = await client.PostAsJsonAsync(
            pages,
            new CreateHandbookPage("expenses", "Expenses", "Finance", 0, "# Policy"),
            Token
        );
        created.EnsureSuccessStatusCode();
        var draft = await created.Content.ReadFromJsonAsync<HandbookPageDraft>(Token);
        var page = $"{pages}/{draft!.Slug}";
        using var request = await client.PostAsJsonAsync(
            $"{page}/review",
            new { ReviewerUserId = reviewer, ExpectedVersion = draft.Version },
            Token
        );
        request.EnsureSuccessStatusCode();
        using var pending = await request.Content.ReadFromJsonAsync<JsonDocument>(Token);
        Assert.Equal(draft.Version, pending!.RootElement.GetProperty("version").GetInt64());
        Assert.Equal(
            "AwaitingReview",
            pending.RootElement.GetProperty("review").GetProperty("state").GetString()
        );

        using var publication = await client.PostAsJsonAsync(
            $"{page}/publish",
            new PublishHandbookPage(draft.Version),
            Token
        );
        publication.EnsureSuccessStatusCode();
        using var published = await publication.Content.ReadFromJsonAsync<JsonDocument>(Token);
        var review = published!.RootElement.GetProperty("review");
        Assert.Equal("Published", review.GetProperty("state").GetString());
        Assert.Equal(owner, review.GetProperty("resolvedByUserId").GetGuid());
        Assert.Equal(reviewer, review.GetProperty("reviewerUserId").GetGuid());
        Assert.Equal(draft.Version, review.GetProperty("draftVersion").GetInt64());
        Assert.Equal(
            published.RootElement.GetProperty("publishedVersion").GetInt64(),
            review.GetProperty("publishedVersion").GetInt64()
        );
        var publicationHistory = await administration
            .GetRequiredService<HandbookDbContext>()
            .Set<AuditRecord>()
            .AsNoTracking()
            .SingleAsync(entry => entry.Action == "handbook.page-published", Token);
        Assert.Equal(owner.ToString("D"), publicationHistory.ActorKey);
        var recorded = publicationHistory.Details.GetProperty("After").GetProperty("Review");
        Assert.Equal(draft.Version, recorded.GetProperty("DraftVersion").GetInt64());
        Assert.Equal(
            review.GetProperty("publishedVersion").GetInt64(),
            recorded.GetProperty("PublishedVersion").GetInt64()
        );
    }

    [Fact]
    public async Task HandbookReview_ReturnAndResubmission_UsesOnlyTheCurrentSavedRevision()
    {
        var (owner, organization) = await CreateOrganizationAsync();
        await using var administration = fixture.Services(owner, organization.Id);
        var grants = administration.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner, new(HandbookPermissions.ManageDrafts, true, 0), Token);
        var reviewer = await AdmitMemberAsync(administration);
        var otherPublisher = await AdmitMemberAsync(administration);
        var reader = await AdmitMemberAsync(administration);
        await grants.ChangeAsync(reviewer, new(HandbookPermissions.Publish, true, 0), Token);
        await grants.ChangeAsync(otherPublisher, new(HandbookPermissions.Publish, true, 0), Token);

        var author = administration.GetRequiredService<IHandbookAuthoring>();
        var first = await author.CreateAsync(new("leave", "Leave", "", 0, "# Policy"), Token);
        var available = await author.ListReviewPublishersAsync(Token);
        Assert.Equal(
            new[] { reviewer, otherPublisher }.Order(),
            available.Select(member => member.UserId).Order()
        );
        await Assert.ThrowsAsync<HandbookValidationException>(() =>
            author.RequestReviewAsync(first.Slug, new(reader, first.Version), Token)
        );
        var requested = await author.RequestReviewAsync(
            first.Slug,
            new(reviewer, first.Version),
            Token
        );
        var pending = Assert.IsType<HandbookDraftReview>(requested.Review);
        Assert.Equal(first.Version, requested.Version);
        Assert.Equal(first.Version, pending.DraftVersion);

        await using var readerScope = fixture.Services(reader, organization.Id);
        Assert.Empty(await readerScope.GetRequiredService<IHandbookReader>().ListAsync(Token));
        Assert.Empty(
            await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(readerScope, "handbook.", Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            readerScope.GetRequiredService<IHandbookAuthoring>().GetAsync(first.Slug, Token)
        );
        await using var unrelated = fixture.Services(otherPublisher, organization.Id);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            unrelated
                .GetRequiredService<IHandbookAuthoring>()
                .ReturnReviewAsync(first.Slug, new(pending.Id, first.Version, "Unexpected"), Token)
        );

        await using var assigned = fixture.Services(reviewer, organization.Id);
        var publisher = assigned.GetRequiredService<IHandbookAuthoring>();
        Assert.Equal(
            reviewer,
            Assert.Single((await publisher.ListAsync(Token)).Pages).PendingReviewerUserId
        );
        await Assert.ThrowsAsync<HandbookValidationException>(() =>
            publisher.ReturnReviewAsync(first.Slug, new(pending.Id, first.Version, "  "), Token)
        );
        var returned = await publisher.ReturnReviewAsync(
            first.Slug,
            new(pending.Id, first.Version, "  Choose a section.  "),
            Token
        );
        Assert.Equal(first.Version, returned.Version);
        Assert.Equal(HandbookDraftReviewState.Returned, returned.Review?.State);
        Assert.Equal("Choose a section.", returned.Review?.Reason);
        Assert.Equal(reviewer, returned.Review?.ResolvedByUserId);
        Assert.Null(Assert.Single((await publisher.ListAsync(Token)).Pages).PendingReviewerUserId);

        await using var continued = fixture.Services(owner, organization.Id);
        var editor = continued.GetRequiredService<IHandbookAuthoring>();
        await Assert.ThrowsAsync<HandbookConflictException>(() =>
            editor.RequestReviewAsync(
                first.Slug,
                new(reviewer, first.Version, pending.Id, pending.State),
                Token
            )
        );
        var corrected = await editor.SaveDraftAsync(
            first.Slug,
            new("Leave", "Policies", 0, "# Policy", first.Version),
            Token
        );
        Assert.Equal("Choose a section.", corrected.Review?.Reason);
        var resubmitted = await editor.RequestReviewAsync(
            first.Slug,
            new(reviewer, corrected.Version, pending.Id, HandbookDraftReviewState.Returned),
            Token
        );
        Assert.NotEqual(pending.Id, resubmitted.Review?.Id);
        Assert.Equal(corrected.Version, resubmitted.Review?.DraftVersion);

        var later = await editor.SaveDraftAsync(
            first.Slug,
            new("Leave", "Policies", 0, "# Final wording", corrected.Version),
            Token
        );
        Assert.Equal(HandbookDraftReviewState.Superseded, later.Review?.State);
        Assert.Equal(owner, later.Review?.ResolvedByUserId);
        await using var freshPublisher = fixture.Services(reviewer, organization.Id);
        await Assert.ThrowsAsync<HandbookConflictException>(() =>
            freshPublisher
                .GetRequiredService<IHandbookAuthoring>()
                .ReturnReviewAsync(
                    first.Slug,
                    new(resubmitted.Review!.Id, corrected.Version, "Stale"),
                    Token
                )
        );
        Assert.Empty(await readerScope.GetRequiredService<IHandbookReader>().ListAsync(Token));
    }

    [Fact]
    public async Task HandbookReview_ReviewerGrantIsRevoked_DraftManagerCanReassign()
    {
        var (owner, organization) = await CreateOrganizationAsync();
        await using var administration = fixture.Services(owner, organization.Id);
        var grants = administration.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner, new(HandbookPermissions.ManageDrafts, true, 0), Token);
        var original = await AdmitMemberAsync(administration);
        var replacement = await AdmitMemberAsync(administration);
        var grant = await grants.ChangeAsync(
            original,
            new(HandbookPermissions.Publish, true, 0),
            Token
        );
        await grants.ChangeAsync(replacement, new(HandbookPermissions.Publish, true, 0), Token);
        var author = administration.GetRequiredService<IHandbookAuthoring>();
        var draft = await author.CreateAsync(
            new("security", "Security", "Policies", 0, "# Access"),
            Token
        );
        var first = await author.RequestReviewAsync(
            draft.Slug,
            new(original, draft.Version),
            Token
        );
        var request = Assert.IsType<HandbookDraftReview>(first.Review);

        await grants.ChangeAsync(
            original,
            new(HandbookPermissions.Publish, false, grant.Version),
            Token
        );
        await using var revoked = fixture.Services(original, organization.Id);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            revoked
                .GetRequiredService<IHandbookAuthoring>()
                .ReturnReviewAsync(
                    draft.Slug,
                    new(request.Id, draft.Version, "No authority"),
                    Token
                )
        );
        Assert.Equal(
            replacement,
            Assert.Single(await author.ListReviewPublishersAsync(Token)).UserId
        );
        await Assert.ThrowsAsync<HandbookValidationException>(() =>
            author.RequestReviewAsync(
                draft.Slug,
                new(original, draft.Version, request.Id, request.State),
                Token
            )
        );
        var reassigned = await author.RequestReviewAsync(
            draft.Slug,
            new(replacement, draft.Version, request.Id, request.State),
            Token
        );
        Assert.Equal(replacement, reassigned.Review?.ReviewerUserId);
        Assert.NotEqual(request.Id, reassigned.Review?.Id);
        Assert.Equal(draft.Version, reassigned.Version);
    }

    [Fact]
    public async Task HandbookReview_ConcurrentReplacementAndReturn_CommitsOneTransitionAndAudit()
    {
        var (owner, organization) = await CreateOrganizationAsync();
        await using var administration = fixture.Services(owner, organization.Id);
        var grants = administration.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner, new(HandbookPermissions.ManageDrafts, true, 0), Token);
        var reviewer = await AdmitMemberAsync(administration);
        var otherPublisher = await AdmitMemberAsync(administration);
        await grants.ChangeAsync(reviewer, new(HandbookPermissions.Publish, true, 0), Token);
        await grants.ChangeAsync(otherPublisher, new(HandbookPermissions.Publish, true, 0), Token);
        var author = administration.GetRequiredService<IHandbookAuthoring>();
        var draft = await author.CreateAsync(
            new("security", "Security", "Policies", 0, "# Access"),
            Token
        );
        var requested = await author.RequestReviewAsync(
            draft.Slug,
            new(reviewer, draft.Version),
            Token
        );
        var pending = Assert.IsType<HandbookDraftReview>(requested.Review);

        await using var editorScope = fixture.Services(owner, organization.Id);
        await using var reviewerScope = fixture.Services(reviewer, organization.Id);
        var editor = editorScope.GetRequiredService<IHandbookAuthoring>();
        var publisher = reviewerScope.GetRequiredService<IHandbookAuthoring>();

        // Reject a stale command in each scope so both contexts retain the same tracked review.
        var staleVersion = draft.Version - 1;
        await Assert.ThrowsAsync<HandbookConflictException>(() =>
            editor.RequestReviewAsync(
                draft.Slug,
                new(otherPublisher, staleVersion, pending.Id, pending.State),
                Token
            )
        );
        await Assert.ThrowsAsync<HandbookConflictException>(() =>
            publisher.ReturnReviewAsync(
                draft.Slug,
                new(pending.Id, staleVersion, "Stale draft"),
                Token
            )
        );

        var outcomes = await Task.WhenAll(
            TryTransitionAsync(() =>
                editor.RequestReviewAsync(
                    draft.Slug,
                    new(otherPublisher, draft.Version, pending.Id, pending.State),
                    Token
                )
            ),
            TryTransitionAsync(() =>
                publisher.ReturnReviewAsync(
                    draft.Slug,
                    new(pending.Id, draft.Version, "Check the access definition."),
                    Token
                )
            )
        );
        var committed = Assert.Single(outcomes.OfType<HandbookPageDraft>());
        Assert.Equal(draft.Version, committed.Version);
        await using var observed = fixture.Services(owner, organization.Id);
        var persisted = await observed
            .GetRequiredService<IHandbookAuthoring>()
            .GetAsync(draft.Slug, Token);
        var committedReview = Assert.IsType<HandbookDraftReview>(committed.Review);
        var persistedReview = Assert.IsType<HandbookDraftReview>(persisted.Review);
        Assert.Equal(
            committedReview.RequestedAt.UtcTicks / 10,
            persistedReview.RequestedAt.UtcTicks / 10
        );
        Assert.Equal(
            committedReview.ResolvedAt?.UtcTicks / 10,
            persistedReview.ResolvedAt?.UtcTicks / 10
        );
        Assert.Equal(
            committed with
            {
                Review = committedReview with
                {
                    RequestedAt = persistedReview.RequestedAt,
                    ResolvedAt = persistedReview.ResolvedAt,
                },
            },
            persisted
        );
        var history = await observed
            .GetRequiredService<HandbookDbContext>()
            .Set<AuditRecord>()
            .AsNoTracking()
            .Where(entry =>
                entry.Action == "handbook.page-review-requested"
                || entry.Action == "handbook.page-review-returned"
            )
            .ToArrayAsync(Token);
        Assert.Equal(2, history.Length);

        static async Task<HandbookPageDraft?> TryTransitionAsync(
            Func<Task<HandbookPageDraft>> transition
        )
        {
            try
            {
                return await transition();
            }
            catch (HandbookConflictException)
            {
                return null;
            }
        }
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
        Assert.Empty(
            await foreign
                .GetRequiredService<HandbookDbContext>()
                .Set<AuditRecord>()
                .AsNoTracking()
                .ToArrayAsync(Token)
        );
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
        using var modelCalls = new ModelCallTransactions(fixture);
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
        modelCalls.AssertNoneOpen();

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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandbookAssistant_ConversationChangedDuringTheModelCall_KeepsTheOtherTurn(
        bool hasConversation
    )
    {
        var (owner, organization) = await CreateOrganizationAsync();
        await using var author = fixture.Services(owner, organization.Id);
        await using var otherWindow = fixture.Services(owner, organization.Id);
        await author
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(HandbookPermissions.ManageDrafts, true, 0), Token);
        await fixture.SetInferenceLimit(organization.Id.ToString("D"), 1000, 100000000);
        var page = await author
            .GetRequiredService<IHandbookAuthoring>()
            .CreateAsync(new("overlap", "Overlap", "Workplace", 10, "Draft."), Token);
        var assistant = author.GetRequiredService<IHandbookDraftAssistant>();
        var other = otherWindow.GetRequiredService<IHandbookDraftAssistant>();
        var request = new DraftHandbookMarkdown("Losing turn", "Draft.", page.Version, 0);
        if (hasConversation)
        {
            var first = await assistant.SendAsync(page.Slug, request, Token);
            request = request with { ExpectedConversationVersion = first.Conversation!.Version };
        }

        // The version check before the model call has passed, so only the database can refuse.
        HandbookDraftConversation? winner = null;
        fixture.InferenceClients.BeforeResponse = async token =>
        {
            fixture.InferenceClients.BeforeResponse = null;
            winner = (
                await other.SendAsync(
                    page.Slug,
                    request with
                    {
                        Instruction = "Winning turn",
                    },
                    token
                )
            ).Conversation;
        };
        try
        {
            await Assert.ThrowsAsync<HandbookConflictException>(() =>
                assistant.SendAsync(page.Slug, request, Token)
            );
        }
        finally
        {
            fixture.InferenceClients.BeforeResponse = null;
        }

        await using var observer = fixture.Services(owner, organization.Id);
        var stored = (
            await observer.GetRequiredService<IHandbookDraftAssistant>().GetAsync(page.Slug, Token)
        ).Conversation;
        Assert.NotNull(winner);
        Assert.Equal("Winning turn", stored!.Instructions[^1]);
        Assert.Equivalent(winner, stored, strict: true);
    }

    [Fact]
    public async Task HandbookNotice_PublishedBeforeAdmission_StaysInAppWithoutEmailCoverage()
    {
        var (owner, organization) = await CreateOrganizationAsync();
        await using var administration = fixture.Services(owner, organization.Id);
        await GrantAuthorAndPublisherAsync(administration, owner);
        await PublishPageAsync(owner, organization.Id, "before-admission");

        var reader = await AdmitMemberAsync(administration);
        await using var readerScope = fixture.Services(reader, organization.Id);
        var audience = readerScope.GetRequiredService<INotificationAudience>();
        await audience.RecordVerifiedEmailAsync(reader, $"{reader:N}@example.test", Token);
        await PublishPageAsync(owner, organization.Id, "after-admission");

        var notices = await WorkflowNoticeAssertions.ListWorkflowNoticesAsync(
            readerScope,
            "handbook.",
            Token
        );
        Assert.Equal(2, notices.Count);
        var target = await audience.FindEmailTargetAsync(organization.Id, reader, Token);
        Assert.NotNull(target);
        var earlier = notices.MinBy(notice => notice.ActivityAt)!;
        var later = notices.MaxBy(notice => notice.ActivityAt)!;
        Assert.False(target.Covers(earlier.ActivityAt));
        Assert.True(target.Covers(later.ActivityAt));
    }

    private async Task PublishPageAsync(Guid publisher, Guid organizationId, string slug)
    {
        await using var scope = fixture.Services(publisher, organizationId);
        var author = scope.GetRequiredService<IHandbookAuthoring>();
        var created = await author.CreateAsync(new(slug, slug, "Policies", 0, "# Policy"), Token);
        await author.PublishAsync(created.Slug, created.Version, Token);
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

    private static HandbookAuditSnapshot ReadSnapshot(AuditRecord entry, string property) =>
        entry.Details.GetProperty(property).Deserialize<HandbookAuditSnapshot>()!;

    private static void AssertPersistedSnapshot(
        HandbookAuditSnapshot expected,
        HandbookAuditSnapshot actual
    )
    {
        // PostgreSQL timestamps retain microseconds; JSON can retain the original 100-ns tick.
        Assert.Equal(expected.PublishedAt?.UtcTicks / 10, actual.PublishedAt?.UtcTicks / 10);
        Assert.Equal(expected with { PublishedAt = actual.PublishedAt }, actual);
    }

    private sealed record HandbookAuditSnapshot(
        Guid OrganizationId,
        Guid Id,
        string Slug,
        long Version,
        long? PublishedVersion,
        DateTimeOffset? PublishedAt,
        HandbookAuditContent Draft,
        HandbookAuditContent? Published
    );

    private sealed record HandbookAuditContent(
        string Title,
        string Section,
        int Position,
        string Markdown
    );
}

using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InterviewSessionTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    internal sealed record Workspace(
        InterviewPreparationTests.Workspace Data,
        Guid Interviewer,
        string PersonSlug,
        Guid PersonId,
        InterviewPreparationDetail Preparation
    );

    private async Task<Guid> JoinAsync(Guid owner, Guid organization)
    {
        var account = await fixture.Account(Guid.NewGuid().ToString());
        var email = $"{Guid.NewGuid():N}@example.test";
        await using var admin = fixture.Services(owner, organization);
        var invite = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using var recipient = fixture.Services(account.Id, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invite.Token, Token);
        return account.Id;
    }

    internal async Task<Workspace> PrepareAsync()
    {
        var data = await new InterviewPreparationTests(fixture).PrepareAsync();
        var interviewer = await JoinAsync(data.Owner, data.Organization);
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Shared interviewer", null), Token);
        person = await people.ApplyAsync(person.Slug, person.Version, Token);
        person = await people.LinkAccountAsync(
            person.Slug,
            new(interviewer, person.Version),
            Token
        );
        var registry = scope.GetRequiredService<IInterviewersService>();
        await registry.RegisterAsync(new(person.Id), Token);
        var pool = await registry.GetPoolAsync(data.OpeningSlug, Token);
        await registry.SavePoolAsync(
            data.OpeningSlug,
            new(pool.Version, [data.PersonId, person.Id]),
            Token
        );
        var preparation = scope.GetRequiredService<IInterviewPreparationService>();
        var initial = await preparation.GetAsync(data.CaseSlug, Token);
        var saved = await preparation.SaveAsync(
            data.CaseSlug,
            new(
                [
                    new("intro", [person.Id], []),
                    new(
                        "tech",
                        [data.PersonId, person.Id],
                        [
                            new(data.Item.Slug, 1, data.PersonId)
                            {
                                PlannedMinutes = 3,
                                DiscussionGuide =
                                    "Ask about reported retry work. If no example, use the original scenario. Omit implementation; deeper recovery remains unverified.",
                            },
                        ]
                    ),
                ],
                initial.Version,
                initial.SourceVersion
            ),
            Token
        );
        return new(data, interviewer, person.Slug, person.Id, saved);
    }

    internal static StartInterviewSession Request(Workspace data) =>
        new(
            data.Preparation.Version,
            data.Preparation.SourceVersion,
            "Explicit shared candidate context"
        );

    [Fact]
    public async Task InterviewConduct_SharedClockAndReference_RestrictsControlAndKeepsPrivateNotesIndependent()
    {
        var data = await PrepareAsync();
        string slug;
        long initialVersion;
        await using (var owner = fixture.Services(data.Data.Owner, data.Data.Organization))
        {
            var sessions = owner.GetRequiredService<IInterviewSessions>();
            var conduct = owner.GetRequiredService<IInterviewSessionConduct>();
            var session = await sessions.StartAsync(data.Data.CaseSlug, Request(data), Token);
            Assert.Equal(InterviewClockStatus.NotStarted, session.Timing.Status);
            var retainedMaterial = Assert.Single(
                session.Sections.Single(x => x.Key == "tech").Materials
            );
            Assert.Equal(3, retainedMaterial.PlannedMinutes);
            Assert.Contains(
                "Omit implementation",
                retainedMaterial.DiscussionGuide,
                StringComparison.Ordinal
            );
            Assert.Empty(session.Timing.Slices);
            session = await sessions.ShareAsync(
                session.Slug,
                new(data.PersonId, true, session.Version),
                Token
            );
            initialVersion = session.Version;
            session = await conduct.UpdateReferenceAsync(
                session.Slug,
                new(
                    session.Version,
                    "Reported: Acme / API delivery / .NET; verify recovery ownership."
                ),
                Token
            );
            session = await conduct.ChangeClockAsync(
                session.Slug,
                new(session.Version, InterviewClockAction.Start, "tech", data.Data.Item.Slug),
                Token
            );
            session = await conduct.ChangeClockAsync(
                session.Slug,
                new(session.Version, InterviewClockAction.Pause, null, null),
                Token
            );
            session = await conduct.ChangeClockAsync(
                session.Slug,
                new(session.Version, InterviewClockAction.Start, "intro", null),
                Token
            );
            slug = session.Slug;
            Assert.Equal(InterviewClockStatus.Running, session.Timing.Status);
            Assert.Equal(2, session.Timing.Slices.Count);
            Assert.NotNull(session.Timing.Slices[0].EndedAt);
            Assert.Null(session.Timing.Slices[1].EndedAt);
            Assert.Equal("intro", session.Timing.Slices[1].SectionKey);
            await sessions.SaveNotesAsync(slug, new(0, "Private organizer notes", []), Token);
        }

        await using (var participant = fixture.Services(data.Interviewer, data.Data.Organization))
        {
            var sessions = participant.GetRequiredService<IInterviewSessions>();
            var conduct = participant.GetRequiredService<IInterviewSessionConduct>();
            var visible = await sessions.GetAsync(slug, Token);
            Assert.Contains("Acme", visible.SharedContext, StringComparison.Ordinal);
            Assert.Equal(InterviewClockStatus.Running, visible.Timing.Status);
            Assert.Equal(2, visible.Timing.Slices.Count);
            await Assert.ThrowsAsync<AccessDeniedException>(() =>
                conduct.ChangeClockAsync(
                    slug,
                    new(visible.Version, InterviewClockAction.Finish, null, null),
                    Token
                )
            );
            await Assert.ThrowsAsync<AccessDeniedException>(() =>
                conduct.UpdateReferenceAsync(
                    slug,
                    new(visible.Version, "Unauthorized replacement"),
                    Token
                )
            );
            Assert.Equal("", (await sessions.GetNotesAsync(slug, Token)).GeneralNotes);
            await sessions.SaveNotesAsync(slug, new(0, "Independent participant notes", []), Token);
        }

        await using (var owner = fixture.Services(data.Data.Owner, data.Data.Organization))
        {
            var sessions = owner.GetRequiredService<IInterviewSessions>();
            var conduct = owner.GetRequiredService<IInterviewSessionConduct>();
            var session = await sessions.GetAsync(slug, Token);
            await Assert.ThrowsAsync<HiringConflictException>(() =>
                conduct.ChangeClockAsync(
                    slug,
                    new(initialVersion, InterviewClockAction.Finish, null, null),
                    Token
                )
            );
        }

        await using (var owner = fixture.Services(data.Data.Owner, data.Data.Organization))
        {
            var sessions = owner.GetRequiredService<IInterviewSessions>();
            var conduct = owner.GetRequiredService<IInterviewSessionConduct>();
            var session = await sessions.GetAsync(slug, Token);
            session = await conduct.ChangeClockAsync(
                slug,
                new(session.Version, InterviewClockAction.Finish, null, null),
                Token
            );
            Assert.Equal(InterviewClockStatus.Finished, session.Timing.Status);
            Assert.All(session.Timing.Slices, slice => Assert.NotNull(slice.EndedAt));
            Assert.Equal(
                "Private organizer notes",
                (await sessions.GetNotesAsync(slug, Token)).GeneralNotes
            );
            var history = await sessions.GetHistoryAsync(slug, new(), Token);
            Assert.Contains(history.Items, entry => entry.Action == "interview.reference-updated");
            Assert.DoesNotContain(history.Items, entry =>
                entry
                    .Details.ToString()
                    .Contains("Private organizer notes", StringComparison.Ordinal)
            );
            var previous = session.Timing.Slices.ToArray();
            session = await conduct.ChangeClockAsync(
                slug,
                new(session.Version, InterviewClockAction.Start, "tech", data.Data.Item.Slug),
                Token
            );
            Assert.Equal(InterviewClockStatus.Running, session.Timing.Status);
            Assert.Equal(previous.Length + 1, session.Timing.Slices.Count);
            Assert.Equal(previous, session.Timing.Slices.Take(previous.Length));
            Assert.Null(session.Timing.Slices[^1].EndedAt);
        }
    }

    [Fact]
    public async Task InterviewConduct_ConcurrentOrganizerActions_AcceptsOneVersionAndRetainsConsistentTiming()
    {
        var data = await PrepareAsync();
        InterviewSessionDetail session;
        await using (var owner = fixture.Services(data.Data.Owner, data.Data.Organization))
        {
            session = await owner
                .GetRequiredService<IInterviewSessions>()
                .StartAsync(data.Data.CaseSlug, Request(data), Token);
            session = await owner
                .GetRequiredService<IInterviewSessionConduct>()
                .ChangeClockAsync(
                    session.Slug,
                    new(session.Version, InterviewClockAction.Start, "intro", null),
                    Token
                );
        }

        async Task<bool> ChangeAsync(InterviewClockAction action, string? section)
        {
            await using var owner = fixture.Services(data.Data.Owner, data.Data.Organization);
            try
            {
                await owner
                    .GetRequiredService<IInterviewSessionConduct>()
                    .ChangeClockAsync(
                        session.Slug,
                        new(session.Version, action, section, null),
                        Token
                    );
                return true;
            }
            catch (HiringConflictException)
            {
                return false;
            }
        }

        Assert.Single(
            await Task.WhenAll(
                ChangeAsync(InterviewClockAction.Pause, null),
                ChangeAsync(InterviewClockAction.Start, "tech")
            ),
            accepted => accepted
        );
        await using var read = fixture.Services(data.Data.Owner, data.Data.Organization);
        var service = read.GetRequiredService<IInterviewSessions>();
        var current = await service.GetAsync(session.Slug, Token);
        Assert.Equal(session.Version + 1, current.Version);
        Assert.NotNull(current.Timing.Slices[0].EndedAt);
        Assert.Equal(
            current.Timing.Status == InterviewClockStatus.Running ? 1 : 0,
            current.Timing.Slices.Count(slice => slice.EndedAt is null)
        );
        Assert.Equal(
            2,
            (await service.GetHistoryAsync(session.Slug, new(), Token)).Items.Count(entry =>
                entry.Action == "interview.clock-changed"
            )
        );
    }

    [Fact]
    public async Task InterviewConduct_FinishWithoutClock_AllowsAfterTheFactCapture()
    {
        var data = await PrepareAsync();
        await using var owner = fixture.Services(data.Data.Owner, data.Data.Organization);
        var sessions = owner.GetRequiredService<IInterviewSessions>();
        var session = await sessions.StartAsync(data.Data.CaseSlug, Request(data), Token);
        session = await owner
            .GetRequiredService<IInterviewSessionConduct>()
            .ChangeClockAsync(
                session.Slug,
                new(session.Version, InterviewClockAction.Finish, null, null),
                Token
            );
        Assert.Equal(InterviewClockStatus.Finished, session.Timing.Status);
        Assert.Empty(session.Timing.Slices);
        var notes = await sessions.SaveNotesAsync(
            session.Slug,
            new(0, "Pasted notes from the completed interview", []),
            Token
        );
        Assert.Contains("Pasted notes", notes.GeneralNotes, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InterviewSession_ExplicitSharing_GrantsOnlyCuratedSessionAndPrivateAuthorNotes()
    {
        var data = await PrepareAsync();
        await using var owner = fixture.Services(data.Data.Owner, data.Data.Organization);
        var service = owner.GetRequiredService<IInterviewSessions>();
        var session = await service.StartAsync(data.Data.CaseSlug, Request(data), Token);
        Assert.All(session.Participants, x => Assert.False(x.IsShared));
        await using (var unshared = fixture.Services(data.Interviewer, data.Data.Organization))
        {
            var member = unshared.GetRequiredService<IInterviewSessions>();
            Assert.Empty((await member.ListAsync(new(), null, null, Token)).Items);
            await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
                member.GetAsync(session.Slug, Token)
            );
        }

        session = await service.ShareAsync(
            session.Slug,
            new(data.PersonId, true, session.Version),
            Token
        );
        await service.SaveNotesAsync(session.Slug, new(0, "Organizer private notes", []), Token);
        await using var recipient = fixture.Services(data.Interviewer, data.Data.Organization);
        var shared = recipient.GetRequiredService<IInterviewSessions>();
        Assert.Empty(
            await recipient.GetRequiredService<IBusinessPermissions>().ListMineAsync(Token)
        );
        var visible = await shared.GetAsync(session.Slug, Token);
        Assert.False(visible.CanManage);
        Assert.Null(visible.ConsiderationSlug);
        Assert.Equal("Explicit shared candidate context", visible.SharedContext);
        Assert.Equal(
            "Explain retries",
            Assert.Single(visible.Sections[1].Materials).Content.Text.Name
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            recipient
                .GetRequiredService<IConsiderationsService>()
                .GetAsync(data.Data.CaseSlug, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            recipient
                .GetRequiredService<IInterviewContentService>()
                .GetAsync(data.Data.Item.Slug, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            shared.ShareAsync(session.Slug, new(data.PersonId, false, session.Version), Token)
        );
        Assert.Equal("", (await shared.GetNotesAsync(session.Slug, Token)).GeneralNotes);
        var evidence = new InterviewEvidence(
            Guid.NewGuid(),
            "tech",
            data.Data.CriterionSlug,
            data.Data.Item.Slug,
            "Candidate explained retry boundaries"
        );
        var saved = await shared.SaveNotesAsync(
            session.Slug,
            new(0, "Independent notes", [evidence]),
            Token
        );
        Assert.Equal(1, saved.Version);
        await using var fresh = fixture.Services(data.Interviewer, data.Data.Organization);
        Assert.Equal(
            evidence,
            Assert.Single(
                (
                    await fresh
                        .GetRequiredService<IInterviewSessions>()
                        .GetNotesAsync(session.Slug, Token)
                ).Evidence
            )
        );
        var ownHistory = await shared.GetNotesHistoryAsync(session.Slug, new(), Token);
        Assert.Contains(
            "Independent notes",
            Assert.Single(ownHistory.Items).Details.ToString(),
            StringComparison.Ordinal
        );
        Assert.DoesNotContain(
            "Independent notes",
            (await service.GetNotesHistoryAsync(session.Slug, new(), Token))
                .Items[0]
                .Details.ToString(),
            StringComparison.Ordinal
        );
        Assert.All((await shared.GetHistoryAsync(session.Slug, new(), Token)).Items, entry =>
            Assert.DoesNotContain(
                "private notes",
                entry.Details.ToString(),
                StringComparison.Ordinal
            )
        );
        var cases = owner.GetRequiredService<IConsiderationsService>();
        var record = await cases.GetAsync(data.Data.CaseSlug, Token);
        await cases.SetArchivedAsync(record.Slug, new(true, record.Version), Token);
        Assert.True((await service.GetAsync(session.Slug, Token)).CanManage);
        await service.ShareAsync(session.Slug, new(data.PersonId, false, session.Version), Token);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterviewSession_OpeningAuthorityRevoked_DeniesManagementAndRetainsPrivateWork(
        bool throughRole
    )
    {
        var data = await PrepareAsync();
        await using var owner = fixture.Services(data.Data.Owner, data.Data.Organization);
        var sessions = owner.GetRequiredService<IInterviewSessions>();
        var session = await sessions.StartAsync(data.Data.CaseSlug, Request(data), Token);
        var permissions = owner.GetRequiredService<IBusinessPermissions>();
        var administration = await permissions.GetAdministrationAsync(Token);
        var openingPermissions = new[]
        {
            "hiring.openings.view",
            "hiring.openings.maintain",
            "hiring.openings.review",
        };
        BusinessRole? role = null;
        if (throughRole)
        {
            role = await owner
                .GetRequiredService<IBusinessRoles>()
                .CreateAsync(new("Opening access", openingPermissions), Token);
            await owner
                .GetRequiredService<IBusinessRoles>()
                .ChangeMemberAsync(role.Slug, data.Data.Owner, new(true, 0), Token);
        }

        foreach (var permission in openingPermissions)
        {
            var grant = administration.Grants.SingleOrDefault(x =>
                x.UserId == data.Data.Owner && x.Permission == permission
            );
            if (grant?.IsGranted == true)
                await permissions.ChangeAsync(
                    data.Data.Owner,
                    new(permission, false, grant.Version),
                    Token
                );
        }

        if (role is not null)
        {
            Assert.True((await sessions.GetAsync(session.Slug, Token)).CanManage);
            await owner
                .GetRequiredService<IBusinessRoles>()
                .UpdateAsync(role.Slug, new(role.Name, [], true, role.Version), Token);
        }

        // Reuse the same application scope: a later authorization decision must observe revocation.
        Assert.False((await sessions.GetAsync(session.Slug, Token)).CanManage);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            owner.GetRequiredService<IConsiderationsService>().GetAsync(data.Data.CaseSlug, Token)
        );
        var conduct = owner.GetRequiredService<IInterviewSessionConduct>();
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            conduct.ChangeClockAsync(
                session.Slug,
                new(session.Version, InterviewClockAction.Start, "intro", null),
                Token
            )
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            conduct.UpdateReferenceAsync(
                session.Slug,
                new(session.Version, "Refused reference"),
                Token
            )
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            sessions.ShareAsync(session.Slug, new(data.PersonId, true, session.Version), Token)
        );

        await sessions.SaveNotesAsync(session.Slug, new(0, "Retained own evidence", []), Token);
        Assert.Equal(
            "Retained own evidence",
            (await sessions.GetNotesAsync(session.Slug, Token)).GeneralNotes
        );
        Assert.NotNull(
            await owner
                .GetRequiredService<Umbrine.Hiring.Contracts.Interviews.Reports.IInterviewReports>()
                .GetAsync(session.Slug, Token)
        );
    }

    [Fact]
    public async Task InterviewSession_SourceChanges_RetainsUsedSectionsRubricsAndMaterial()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Data.Owner, data.Data.Organization);
        var service = scope.GetRequiredService<IInterviewSessions>();
        var session = await service.StartAsync(data.Data.CaseSlug, Request(data), Token);
        var blueprintService = scope.GetRequiredService<IOpeningBlueprintService>();
        var blueprint = await blueprintService.GetAsync(data.Data.OpeningSlug, Token);
        await blueprintService.SaveAsync(
            data.Data.OpeningSlug,
            new(
                blueprint.Content with
                {
                    Name = "Later interview",
                    Sections = [],
                },
                "",
                blueprint.Version,
                blueprint.SourceVersion
            ),
            Token
        );
        var content = scope.GetRequiredService<IInterviewContentService>();
        await content.RemoveAsync(data.Data.Item.Slug, data.Data.Item.Version, Token);
        await using var read = fixture.Services(data.Data.Owner, data.Data.Organization);
        var retained = await read.GetRequiredService<IInterviewSessions>()
            .GetAsync(session.Slug, Token);
        Assert.Equal("Interview", retained.Name);
        Assert.Equal(2, retained.Sections.Count);
        Assert.Equal(
            "Explain retries",
            Assert.Single(retained.Sections[1].Materials).Content.Text.Name
        );
        Assert.NotEmpty(Assert.Single(retained.Criteria).Content.Levels);
        var retainedUsage = Assert.Single(retained.Sections[1].Materials);
        Assert.Equal(3, retainedUsage.PlannedMinutes);
        Assert.Contains("deeper recovery remains unverified", retainedUsage.DiscussionGuide);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.StartAsync(data.Data.CaseSlug, Request(data), Token)
        );
    }

    [Fact]
    public async Task InterviewSession_RevokeRelinkAndSuspension_RemoveAccessWithoutTransferringNotes()
    {
        var data = await PrepareAsync();
        await using var admin = fixture.Services(data.Data.Owner, data.Data.Organization);
        var service = admin.GetRequiredService<IInterviewSessions>();
        var session = await service.StartAsync(data.Data.CaseSlug, Request(data), Token);
        session = await service.ShareAsync(
            session.Slug,
            new(data.PersonId, true, session.Version),
            Token
        );
        await using (var participant = fixture.Services(data.Interviewer, data.Data.Organization))
            await participant
                .GetRequiredService<IInterviewSessions>()
                .SaveNotesAsync(session.Slug, new(0, "Retained private evidence", []), Token);
        session = await service.ShareAsync(
            session.Slug,
            new(data.PersonId, false, session.Version),
            Token
        );
        await using (var revoked = fixture.Services(data.Interviewer, data.Data.Organization))
            await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
                revoked.GetRequiredService<IInterviewSessions>().GetNotesAsync(session.Slug, Token)
            );
        session = await service.ShareAsync(
            session.Slug,
            new(data.PersonId, true, session.Version),
            Token
        );
        var people = admin.GetRequiredService<IPeople>();
        var person = await people.GetAsync(data.PersonSlug, Token);
        person = await people.UnlinkAccountAsync(
            person.Slug,
            new("Relink test", person.Version),
            Token
        );
        var replacement = await JoinAsync(data.Data.Owner, data.Data.Organization);
        await people.LinkAccountAsync(person.Slug, new(replacement, person.Version), Token);
        await using (var oldAccount = fixture.Services(data.Interviewer, data.Data.Organization))
            await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
                oldAccount.GetRequiredService<IInterviewSessions>().GetAsync(session.Slug, Token)
            );
        await using (var newAccount = fixture.Services(replacement, data.Data.Organization))
            await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
                newAccount.GetRequiredService<IInterviewSessions>().GetAsync(session.Slug, Token)
            );
        session = await service.ShareAsync(
            session.Slug,
            new(data.PersonId, true, session.Version),
            Token
        );
        await using (var newAccount = fixture.Services(replacement, data.Data.Organization))
            Assert.Equal(
                0,
                (
                    await newAccount
                        .GetRequiredService<IInterviewSessions>()
                        .GetNotesAsync(session.Slug, Token)
                ).Version
            );
        var organization = admin.GetRequiredService<IOrganizationAccess>();
        var membership = (await organization.ListMembersAsync(Token)).Single(x =>
            x.UserId == replacement
        );
        await organization.SuspendMembershipAsync(replacement, membership.Version, Token);
        await using var suspended = fixture.Services(replacement, data.Data.Organization);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            suspended.GetRequiredService<IInterviewSessions>().GetAsync(session.Slug, Token)
        );
    }

    [Fact]
    public async Task InterviewSession_VersionAndReferenceChecks_PreserveSavedEvidenceAndHistory()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Data.Owner, data.Data.Organization);
        var service = scope.GetRequiredService<IInterviewSessions>();
        var session = await service.StartAsync(data.Data.CaseSlug, Request(data), Token);
        await service.SaveNotesAsync(session.Slug, new(0, "First", []), Token);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.SaveNotesAsync(session.Slug, new(0, "Stale", []), Token)
        );
        await using var fresh = fixture.Services(data.Data.Owner, data.Data.Organization);
        var checkedService = fresh.GetRequiredService<IInterviewSessions>();
        foreach (
            var entry in new[]
            {
                new InterviewEvidence(Guid.Empty, null, null, null, "Invalid identity"),
                new InterviewEvidence(Guid.NewGuid(), "missing", null, null, "Invalid section"),
                new InterviewEvidence(
                    Guid.NewGuid(),
                    "intro",
                    data.Data.CriterionSlug,
                    null,
                    "Wrong section criterion"
                ),
                new InterviewEvidence(
                    Guid.NewGuid(),
                    "tech",
                    null,
                    "missing",
                    "Unselected material"
                ),
                new InterviewEvidence(
                    Guid.NewGuid(),
                    null,
                    null,
                    data.Data.Item.Slug,
                    "Material needs section"
                ),
            }
        )
            await Assert.ThrowsAsync<HiringValidationException>(() =>
                checkedService.SaveNotesAsync(session.Slug, new(1, "Bad", [entry]), Token)
            );
        await using var reread = fixture.Services(data.Data.Owner, data.Data.Organization);
        var current = reread.GetRequiredService<IInterviewSessions>();
        Assert.Equal("First", (await current.GetNotesAsync(session.Slug, Token)).GeneralNotes);
        Assert.Single((await current.GetNotesHistoryAsync(session.Slug, new(), Token)).Items);
    }

    [Fact]
    public async Task InterviewNotes_EditSameEvidenceAndConcurrentSave_RetainsHistoryAndOneAcceptedWriter()
    {
        var data = await PrepareAsync();
        string slug;
        var evidence = new InterviewEvidence(
            Guid.NewGuid(),
            "tech",
            data.Data.CriterionSlug,
            data.Data.Item.Slug,
            "Initial observation"
        );
        await using (var owner = fixture.Services(data.Data.Owner, data.Data.Organization))
        {
            var service = owner.GetRequiredService<IInterviewSessions>();
            var session = await service.StartAsync(data.Data.CaseSlug, Request(data), Token);
            slug = session.Slug;
            await service.SaveNotesAsync(slug, new(0, "First", [evidence]), Token);
            await service.SaveNotesAsync(
                slug,
                new(1, "Revised", [evidence with { Text = "Revised observation" }]),
                Token
            );
        }

        async Task<bool> SaveAsync(string text)
        {
            await using var author = fixture.Services(data.Data.Owner, data.Data.Organization);
            try
            {
                await author
                    .GetRequiredService<IInterviewSessions>()
                    .SaveNotesAsync(slug, new(2, text, [evidence with { Text = text }]), Token);
                return true;
            }
            catch (HiringConflictException)
            {
                return false;
            }
        }

        Assert.Single(await Task.WhenAll(SaveAsync("Writer A"), SaveAsync("Writer B")), accepted =>
            accepted
        );
        await using var read = fixture.Services(data.Data.Owner, data.Data.Organization);
        var current = read.GetRequiredService<IInterviewSessions>();
        var notes = await current.GetNotesAsync(slug, Token);
        Assert.Equal(3, notes.Version);
        Assert.Equal(notes.GeneralNotes, Assert.Single(notes.Evidence).Text);
        var history = await current.GetNotesHistoryAsync(slug, new(), Token);
        Assert.Equal(3, history.TotalCount);
        Assert.Contains(history.Items, entry =>
            entry.Details.ToString().Contains("Initial observation", StringComparison.Ordinal)
        );
        Assert.Contains(history.Items, entry =>
            entry.Details.ToString().Contains("Revised observation", StringComparison.Ordinal)
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterviewNotes_IndependentAuthorsOverlap_StoresBothSaves(bool hasSavedNotes)
    {
        var data = await PrepareAsync();
        var slug = await StartSharedAsync(data);
        var organizer = new NotesAuthor(data.Data.Owner, Guid.NewGuid(), "Organizer");
        var participant = new NotesAuthor(data.Interviewer, Guid.NewGuid(), "Participant");
        NotesAuthor[] authors = [organizer, participant];
        var version = 0;
        if (hasSavedNotes)
        {
            foreach (var author in authors)
                Assert.True(await SaveNotesAsync(data, slug, author, version, "first save"));
            version++;
        }

        var meeting = new SaveMeeting(authors.Length);
        var saves = authors
            .Select(author =>
                SaveNotesAsync(data, slug, author, version, "overlapping save", meeting)
            )
            .ToArray();
        await meeting.WaitForArrivalsAsync();
        meeting.Release();
        var results = await Task.WhenAll(saves);

        Assert.Empty(meeting.RefusalStates);
        Assert.All(results, Assert.True);
        foreach (var author in authors)
        {
            await using var scope = fixture.Services(author.UserId, data.Data.Organization);
            var sessions = scope.GetRequiredService<IInterviewSessions>();
            var notes = await sessions.GetNotesAsync(slug, Token);
            Assert.Equal(version + 1, notes.Version);
            Assert.Equal($"{author.Name} overlapping save", notes.GeneralNotes);
            Assert.Equal(notes.GeneralNotes, Assert.Single(notes.Evidence).Text);

            var accepted = (author, "overlapping save");
            await AssertNotesHistoryAsync(
                data,
                sessions,
                slug,
                hasSavedNotes ? [(author, "first save"), accepted] : [accepted]
            );
        }
    }

    [Theory]
    [InlineData(false, PostgresErrorCodes.UniqueViolation)]
    [InlineData(true, PostgresErrorCodes.SerializationFailure)]
    public async Task InterviewNotes_SameAuthorOverlap_StoresExactlyOneSave(
        bool hasSavedNotes,
        string refusalState
    )
    {
        var data = await PrepareAsync();
        var slug = await StartSharedAsync(data);
        var evidenceId = Guid.NewGuid();
        var firstTab = new NotesAuthor(data.Data.Owner, evidenceId, "First tab");
        var secondTab = new NotesAuthor(data.Data.Owner, Guid.NewGuid(), "Second tab");
        var version = 0;
        if (hasSavedNotes)
        {
            // Both tabs then edit the same stored observation.
            secondTab = secondTab with { EvidenceId = evidenceId };
            Assert.True(await SaveNotesAsync(data, slug, firstTab, version, "first save"));
            version++;
        }

        NotesAuthor[] tabs = [firstTab, secondTab];
        var meeting = new SaveMeeting(tabs.Length);
        var saves = tabs.Select(tab =>
                SaveNotesAsync(data, slug, tab, version, "overlapping save", meeting)
            )
            .ToArray();
        await meeting.WaitForArrivalsAsync();
        meeting.Release();
        var accepted = await Task.WhenAll(saves);

        Assert.Single(accepted, stored => stored);
        Assert.Equal(refusalState, Assert.Single(meeting.RefusalStates));
        var winner = tabs[Array.IndexOf(accepted, true)];
        await using var scope = fixture.Services(data.Data.Owner, data.Data.Organization);
        var sessions = scope.GetRequiredService<IInterviewSessions>();
        var notes = await sessions.GetNotesAsync(slug, Token);
        Assert.Equal(version + 1, notes.Version);
        Assert.Equal($"{winner.Name} overlapping save", notes.GeneralNotes);
        var evidence = Assert.Single(notes.Evidence);
        Assert.Equal(winner.EvidenceId, evidence.Id);
        Assert.Equal(notes.GeneralNotes, evidence.Text);

        await AssertNotesHistoryAsync(
            data,
            sessions,
            slug,
            hasSavedNotes
                ? [(firstTab, "first save"), (winner, "overlapping save")]
                : [(winner, "overlapping save")]
        );
    }

    [Fact]
    public async Task InterviewNotes_ClockAndSharingChangeDuringSave_StoresSaveAndRefusesTheNext()
    {
        var data = await PrepareAsync();
        var slug = await StartSharedAsync(data);
        var participant = new NotesAuthor(data.Interviewer, Guid.NewGuid(), "Participant");
        var meeting = new SaveMeeting(1);
        var save = SaveNotesAsync(data, slug, participant, 0, "overlapping save", meeting);
        await meeting.WaitForArrivalsAsync();

        await using var owner = fixture.Services(data.Data.Owner, data.Data.Organization);
        var sessions = owner.GetRequiredService<IInterviewSessions>();
        var session = await sessions.GetAsync(slug, Token);
        session = await owner
            .GetRequiredService<IInterviewSessionConduct>()
            .ChangeClockAsync(
                slug,
                new(session.Version, InterviewClockAction.Start, "intro", null),
                Token
            );
        session = await sessions.ShareAsync(
            slug,
            new(data.PersonId, false, session.Version),
            Token
        );
        Assert.False(save.IsCompleted);
        meeting.Release();

        Assert.True(await save);
        Assert.Empty(meeting.RefusalStates);
        Assert.Equal(InterviewClockStatus.Running, session.Timing.Status);
        await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
            SaveNotesAsync(data, slug, participant, 1, "save after withdrawal")
        );

        // Sharing again lets the author read what the overlapping save stored.
        await sessions.ShareAsync(slug, new(data.PersonId, true, session.Version), Token);
        await using var scope = fixture.Services(data.Interviewer, data.Data.Organization);
        var participantSessions = scope.GetRequiredService<IInterviewSessions>();
        var notes = await participantSessions.GetNotesAsync(slug, Token);
        Assert.Equal(1, notes.Version);
        Assert.Equal("Participant overlapping save", notes.GeneralNotes);
        await AssertNotesHistoryAsync(
            data,
            participantSessions,
            slug,
            [(participant, "overlapping save")]
        );
    }

    private async Task<string> StartSharedAsync(Workspace data)
    {
        await using var owner = fixture.Services(data.Data.Owner, data.Data.Organization);
        var sessions = owner.GetRequiredService<IInterviewSessions>();
        var session = await sessions.StartAsync(data.Data.CaseSlug, Request(data), Token);
        await sessions.ShareAsync(session.Slug, new(data.PersonId, true, session.Version), Token);
        return session.Slug;
    }

    private async Task<bool> SaveNotesAsync(
        Workspace data,
        string slug,
        NotesAuthor author,
        int version,
        string text,
        SaveMeeting? meeting = null
    )
    {
        await using var scope = fixture.Services(
            author.UserId,
            data.Data.Organization,
            configureServices: meeting is null ? null : meeting.Join
        );
        var content = $"{author.Name} {text}";
        try
        {
            await scope
                .GetRequiredService<IInterviewSessions>()
                .SaveNotesAsync(
                    slug,
                    new(version, content, [Evidence(data, author, content)]),
                    Token
                );
            return true;
        }
        catch (HiringConflictException)
        {
            return false;
        }
    }

    /// <summary>Requires exactly one snapshot for each accepted save, with its version, text and evidence.</summary>
    private static async Task AssertNotesHistoryAsync(
        Workspace data,
        IInterviewSessions sessions,
        string slug,
        (NotesAuthor Author, string Text)[] acceptedSaves
    )
    {
        var history = await sessions.GetNotesHistoryAsync(slug, new(), Token);
        Assert.Equal(acceptedSaves.Length, history.TotalCount);
        var snapshots = history
            .Items.Select(entry => entry.Details.Deserialize<InterviewNotes>()!)
            .OrderBy(snapshot => snapshot.Version)
            .ToArray();
        Assert.Equal(acceptedSaves.Length, snapshots.Length);
        foreach (var (index, (author, text)) in acceptedSaves.Index())
        {
            var content = $"{author.Name} {text}";
            Assert.Equal(index + 1, snapshots[index].Version);
            Assert.Equal(content, snapshots[index].GeneralNotes);
            Assert.Equal(Evidence(data, author, content), Assert.Single(snapshots[index].Evidence));
        }
    }

    private static InterviewEvidence Evidence(Workspace data, NotesAuthor author, string text) =>
        new(author.EvidenceId, "tech", data.Data.CriterionSlug, data.Data.Item.Slug, text);

    private sealed record NotesAuthor(Guid UserId, Guid EvidenceId, string Name);

    [Theory]
    [InlineData(SessionControl.StartClock)]
    [InlineData(SessionControl.WithdrawSharing)]
    [InlineData(SessionControl.UpdateReference)]
    public async Task InterviewConduct_IndependentOrganizationsOverlap_StoresBothChanges(
        SessionControl control
    )
    {
        Workspace[] organizations = [await PrepareAsync(), await PrepareAsync()];
        var sessions = new List<InterviewSessionDetail>();
        foreach (var data in organizations)
            sessions.Add(await ReadAsync(data, await StartSharedAsync(data)));

        // With statistics PostgreSQL reads a small table as a whole, as it does in a running
        // installation. A serializable transaction then depends on every row of it.
        await using (var setup = new NpgsqlConnection(fixture.SetupConnectionString))
        {
            await setup.OpenAsync(Token);
            await using var analyze = new NpgsqlCommand("ANALYZE hiring.interview_sessions", setup);
            await analyze.ExecuteNonQueryAsync(Token);
        }

        var meeting = new SaveMeeting(organizations.Length);
        var accepted = await meeting.OverlapAsync(
            organizations
                .Zip(sessions, (data, session) => ControlAsync(data, session, control, meeting))
                .ToArray()
        );

        Assert.Empty(meeting.RefusalStates);
        Assert.All(accepted, Assert.True);
        foreach (var (data, session) in organizations.Zip(sessions))
        {
            var current = await ReadAsync(data, session.Slug);
            Assert.Equal(session.Version + 1, current.Version);
            AssertControls(data, current, control);
        }
    }

    [Theory]
    [InlineData(SessionControl.StartClock, SessionControl.FinishClock)]
    [InlineData(SessionControl.StartClock, SessionControl.WithdrawSharing)]
    [InlineData(SessionControl.StartClock, SessionControl.UpdateReference)]
    public async Task InterviewConduct_SameSessionOverlap_StoresExactlyOneChange(
        SessionControl first,
        SessionControl second
    )
    {
        var data = await PrepareAsync();
        var session = await ReadAsync(data, await StartSharedAsync(data));
        SessionControl[] controls = [first, second];
        var meeting = new SaveMeeting(controls.Length);
        var accepted = await meeting.OverlapAsync(
            controls.Select(control => ControlAsync(data, session, control, meeting)).ToArray()
        );

        Assert.Single(accepted, stored => stored);
        var current = await ReadAsync(data, session.Slug);
        Assert.Equal(session.Version + 1, current.Version);
        AssertControls(data, current, controls[Array.IndexOf(accepted, true)]);
    }

    /// <summary>Requires the state that exactly one control leaves behind.</summary>
    private static void AssertControls(
        Workspace data,
        InterviewSessionDetail session,
        SessionControl stored
    )
    {
        Assert.Equal(
            stored switch
            {
                SessionControl.StartClock => InterviewClockStatus.Running,
                SessionControl.FinishClock => InterviewClockStatus.Finished,
                _ => InterviewClockStatus.NotStarted,
            },
            session.Timing.Status
        );
        Assert.Equal(
            stored == SessionControl.StartClock ? 1 : 0,
            session.Timing.Slices.Count(slice => slice.EndedAt is null)
        );
        Assert.Equal(
            stored != SessionControl.WithdrawSharing,
            session.Participants.Single(person => person.PersonId == data.PersonId).IsShared
        );
        Assert.Equal(
            stored == SessionControl.UpdateReference
                ? "Overlapping reference"
                : "Explicit shared candidate context",
            session.SharedContext
        );
    }

    private async Task<InterviewSessionDetail> ReadAsync(Workspace data, string slug)
    {
        await using var owner = fixture.Services(data.Data.Owner, data.Data.Organization);
        return await owner.GetRequiredService<IInterviewSessions>().GetAsync(slug, Token);
    }

    private async Task<bool> ControlAsync(
        Workspace data,
        InterviewSessionDetail session,
        SessionControl control,
        SaveMeeting meeting
    )
    {
        await using var owner = fixture.Services(
            data.Data.Owner,
            data.Data.Organization,
            configureServices: meeting.Join
        );
        var sessions = owner.GetRequiredService<IInterviewSessions>();
        var conduct = owner.GetRequiredService<IInterviewSessionConduct>();
        try
        {
            await (
                control switch
                {
                    SessionControl.StartClock => conduct.ChangeClockAsync(
                        session.Slug,
                        new(session.Version, InterviewClockAction.Start, "intro", null),
                        Token
                    ),
                    SessionControl.FinishClock => conduct.ChangeClockAsync(
                        session.Slug,
                        new(session.Version, InterviewClockAction.Finish, null, null),
                        Token
                    ),
                    SessionControl.WithdrawSharing => sessions.ShareAsync(
                        session.Slug,
                        new(data.PersonId, false, session.Version),
                        Token
                    ),
                    SessionControl.UpdateReference => conduct.UpdateReferenceAsync(
                        session.Slug,
                        new(session.Version, "Overlapping reference"),
                        Token
                    ),
                    _ => throw new ArgumentOutOfRangeException(nameof(control)),
                }
            );
            return true;
        }
        catch (HiringConflictException)
        {
            return false;
        }
    }

    public enum SessionControl
    {
        StartClock = 1,
        FinishClock = 2,
        WithdrawSharing = 3,
        UpdateReference = 4,
    }

    [Fact]
    public async Task InterviewSession_ForeignOrganizationOrUnsharedMember_ReceivesNoSessionOrNotes()
    {
        var data = await PrepareAsync();
        await using var owner = fixture.Services(data.Data.Owner, data.Data.Organization);
        var session = await owner
            .GetRequiredService<IInterviewSessions>()
            .StartAsync(data.Data.CaseSlug, Request(data), Token);
        var outsider = await JoinAsync(data.Data.Owner, data.Data.Organization);
        await using var member = fixture.Services(outsider, data.Data.Organization);
        await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
            member
                .GetRequiredService<IInterviewSessions>()
                .SaveNotesAsync(session.Slug, new(0, "Forbidden", []), Token)
        );
        var other = await new HiringCriteriaTests(fixture).Organization();
        await using var foreign = fixture.Services(other.Owner, other.Organization);
        var service = foreign.GetRequiredService<IInterviewSessions>();
        Assert.Empty((await service.ListAsync(new(), null, null, Token)).Items);
        await Assert.ThrowsAsync<InterviewSessionNotFoundException>(() =>
            service.GetHistoryAsync(session.Slug, new(), Token)
        );
    }
}

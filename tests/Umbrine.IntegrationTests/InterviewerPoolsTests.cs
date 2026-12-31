using System.Text.Json;
using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Persistence.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InterviewerPoolsTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private sealed record Workspace(
        Guid Owner,
        Guid Organization,
        OpeningDetail Opening,
        string Testing,
        string Design
    );

    private async Task<Workspace> PrepareAsync()
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        await using var scope = fixture.Services(owner, organization);
        foreach (
            var permission in new[]
            {
                OpeningPermissions.Maintain,
                OpeningTypePermissions.Maintain,
                InterviewerPermissions.Maintain,
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
            }
        )
            await scope
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(owner, new(permission, true, 0), Token);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        async Task<CriterionDetail> CriterionAsync(string name)
        {
            var created = await criteria.CreateAsync(Token);
            return await criteria.SaveDraftAsync(
                created.Slug,
                new(created.Draft!.Content with { Name = name }, "", created.Version),
                Token
            );
        }

        var first = await CriterionAsync("Testing");
        var second = await CriterionAsync("Design");
        var types = scope.GetRequiredService<IOpeningTypesService>();
        var type = await types.CreateAsync(Token);
        type = await types.SaveDraftAsync(
            type.Slug,
            new(new("Engineering", "Scope", "", [new(first.Slug, 1)]), type.Version),
            Token
        );
        var openings = scope.GetRequiredService<IOpeningsService>();
        var opening = await openings.CreateAsync(Token);
        opening = await openings.SaveDraftAsync(
            opening.Slug,
            new(
                opening.Draft with
                {
                    Name = "Engineer",
                    OpeningType = new(type.Slug, 1),
                    AdditionalCriteria = [new(second.Slug, 1)],
                    Requirements =
                    [
                        new(first.Slug, first.Draft!.Content.Levels[^1].Key, null, "", false),
                    ],
                },
                opening.Version,
                opening.SourceVersion
            ),
            Token
        );
        return new(owner, organization, opening, first.Slug, second.Slug);
    }

    private async Task<InterviewerExpertiseDetail> RegisterAsync(
        Workspace workspace,
        string name,
        Guid? userId = null
    )
    {
        await using var scope = fixture.Services(workspace.Owner, workspace.Organization);
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new(name, null), Token);
        person = await people.ApplyAsync(person.Slug, person.Version, Token);
        if (userId is { } id)
            person = await people.LinkAccountAsync(person.Slug, new(id, person.Version), Token);
        return await scope
            .GetRequiredService<IInterviewersService>()
            .RegisterAsync(new(person.Id), Token);
    }

    private static async Task<InterviewerQualification> QualifyAsync(
        IInterviewersService service,
        string slug,
        bool highest = true
    )
    {
        var source = await service.GetQualificationSourceAsync(slug, 1, Token);
        return new(
            slug,
            1,
            (highest ? source.Revision.Content.Levels[^1] : source.Revision.Content.Levels[0]).Key,
            source.RubricFingerprint
        );
    }

    [Fact]
    public async Task InterviewerQualification_NullOptionalContext_RetainsLevelAndFingerprint()
    {
        var data = await PrepareAsync();
        var person = await RegisterAsync(data, "Existing interviewer");
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewersService>();
        var qualification = await QualifyAsync(service, data.Testing);
        await service.SaveExpertiseAsync(
            person.PersonSlug,
            new(person.Version, true, [qualification], [], ""),
            Token
        );
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var restored = await fresh
            .GetRequiredService<IInterviewersService>()
            .GetExpertiseAsync(person.PersonSlug, Token);
        var assertion = Assert.Single(restored.Criteria).Qualification;
        Assert.Null(assertion.TechnologyContext);
        Assert.Equal(qualification.MaximumLevelKey, assertion.MaximumLevelKey);
        Assert.Equal(qualification.RubricFingerprint, assertion.RubricFingerprint);
    }

    [Fact]
    public async Task InterviewerQualification_TechnologyContext_RetainsDescriptiveNotesInOpeningPool()
    {
        var data = await PrepareAsync();
        var person = await RegisterAsync(data, ".NET interviewer");
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewersService>();
        var qualification = (await QualifyAsync(service, data.Testing)) with
        {
            TechnologyContext = "Node.js backend; not Python/Java/.NET.",
        };
        person = await service.SaveExpertiseAsync(
            person.PersonSlug,
            new(person.Version, true, [qualification], [], ""),
            Token
        );
        Assert.Equal(
            qualification.TechnologyContext,
            Assert.Single(person.Criteria).Qualification.TechnologyContext
        );
        var pool = await service.SavePoolAsync(data.Opening.Slug, new(0, [person.PersonId]), Token);
        Assert.Equal(
            qualification.TechnologyContext,
            Assert.Single(pool.Members).Expertise.Criteria[0].Qualification.TechnologyContext
        );
        await using var restarted = fixture.Services(data.Owner, data.Organization);
        var restored = await restarted
            .GetRequiredService<IInterviewersService>()
            .GetExpertiseAsync(person.PersonSlug, Token);
        Assert.Equal(
            qualification.TechnologyContext,
            Assert.Single(restored.Criteria).Qualification.TechnologyContext
        );
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var source = await criteria.GetAsync(data.Testing, Token);
        await criteria.SaveDraftAsync(
            data.Testing,
            new(source.Draft!.Content with { Description = "Changed rubric" }, "", source.Version),
            Token
        );
        var roundTripped = JsonSerializer.Deserialize<InterviewerQualification>(
            JsonSerializer.Serialize(qualification)
        )!;
        person = await service.SaveExpertiseAsync(
            person.PersonSlug,
            new(person.Version, true, [roundTripped], [], "Updated notes only"),
            Token
        );
        Assert.True(Assert.Single(person.Criteria).NeedsReview);
        Assert.Equal(
            qualification.RubricFingerprint,
            Assert.Single(person.Criteria).Qualification.RubricFingerprint
        );

        // Editing context does not silently reconfirm a stale rubric assertion.
        person = await service.SaveExpertiseAsync(
            person.PersonSlug,
            new(
                person.Version,
                true,
                [roundTripped with { TechnologyContext = "NodeJS (Node.js), Express; not .NET." }],
                [],
                ""
            ),
            Token
        );
        Assert.True(Assert.Single(person.Criteria).NeedsReview);
        Assert.Equal(
            "NodeJS (Node.js), Express; not .NET.",
            Assert.Single(person.Criteria).Qualification.TechnologyContext
        );
    }

    [Fact]
    public async Task OpeningHistory_SavedPool_ShowsMembershipOnlyToRegistryViewers()
    {
        var data = await PrepareAsync();
        var person = await RegisterAsync(data, "Pool interviewer");
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var service = scope.GetRequiredService<IInterviewersService>();
            var qualification = (await QualifyAsync(service, data.Testing)) with
            {
                TechnologyContext = "Private qualification context",
            };
            person = await service.SaveExpertiseAsync(
                person.PersonSlug,
                new(
                    person.Version,
                    true,
                    [qualification],
                    ["Private technology label"],
                    "Private registry note"
                ),
                Token
            );
            await service.SavePoolAsync(data.Opening.Slug, new(0, [person.PersonId]), Token);

            // A later registry edit must not leave the earlier profile readable through Opening history.
            await service.SaveExpertiseAsync(
                person.PersonSlug,
                new(person.Version, true, [qualification], [], "Edited registry note"),
                Token
            );
        }

        // Registry viewers see the saved membership and coverage, never profile content.
        await using (var viewer = fixture.Services(data.Owner, data.Organization))
        {
            var history = await viewer
                .GetRequiredService<IOpeningsService>()
                .GetHistoryAsync(data.Opening.Slug, new(), Token);
            JsonElement? details = Assert
                .Single(history.Items, x => x.Action == "opening.interviewer-pool-saved")
                .Details;
            Assert.True(details.HasValue);
            var raw = details.Value.GetRawText();
            foreach (
                var restricted in new[]
                {
                    "Private registry note",
                    "Edited registry note",
                    "Private technology label",
                    "Private qualification context",
                    "Expertise",
                    "Notes",
                    "Technologies",
                    "TechnologyContext",
                }
            )
                Assert.DoesNotContain(restricted, raw, StringComparison.Ordinal);

            var pool = details.Value.GetProperty("Pool");
            var member = Assert.Single(pool.GetProperty("Members").EnumerateArray());
            Assert.Equal(person.PersonId, member.GetProperty("PersonId").GetGuid());
            Assert.Equal(person.PersonSlug, member.GetProperty("PersonSlug").GetString());
            Assert.Equal("Pool interviewer", member.GetProperty("DisplayName").GetString());
            Assert.True(member.GetProperty("IsActive").GetBoolean());
            var covered = Assert.Single(pool.GetProperty("Coverage").EnumerateArray(), x =>
                x.GetProperty("CriterionSlug").GetString() == data.Testing
            );
            Assert.Equal(
                person.PersonId,
                Assert.Single(covered.GetProperty("InterviewerIds").EnumerateArray()).GetGuid()
            );
            await viewer
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(data.Owner, new(InterviewerPermissions.Maintain, false, 1), Token);
        }

        // Without registry viewing the live pool is denied, so its history keeps only the event.
        await using var reader = fixture.Services(data.Owner, data.Organization);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            reader.GetRequiredService<IInterviewersService>().GetPoolAsync(data.Opening.Slug, Token)
        );
        var withheld = await reader
            .GetRequiredService<IOpeningsService>()
            .GetHistoryAsync(data.Opening.Slug, new(), Token);
        var saved = Assert.Single(withheld.Items, x =>
            x.Action == "opening.interviewer-pool-saved"
        );
        Assert.Equal(data.Owner.ToString("D"), saved.ActorId);
        JsonElement? hidden = saved.Details;
        Assert.Null(hidden);
        JsonElement? draft = withheld.Items.First(x => x.Action == "opening.draft-saved").Details;
        Assert.True(draft.HasValue);
    }

    [Fact]
    public async Task InterviewerRegistry_PersonnelWithoutAccount_RegistersAndReusesLevelAwareCoverage()
    {
        var data = await PrepareAsync();
        var person = await RegisterAsync(data, "Technical interviewer");
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewersService>();
        var qualification = await QualifyAsync(service, data.Testing);
        person = await service.SaveExpertiseAsync(
            person.PersonSlug,
            new(
                person.Version,
                true,
                [qualification],
                [".NET", "React"],
                "Solo technical coverage"
            ),
            Token
        );
        var candidates = await service.ListCandidatesAsync(
            data.Opening.Slug,
            new(0, 25),
            null,
            Token
        );
        Assert.Equal(1, Assert.Single(candidates.Items).CoveredCriteria);
        var pool = await service.SavePoolAsync(data.Opening.Slug, new(0, [person.PersonId]), Token);
        Assert.Equal(
            person.PersonId,
            Assert.Single(pool.Coverage.Single(x => x.CriterionSlug == data.Testing).InterviewerIds)
        );
        Assert.Empty(pool.Coverage.Single(x => x.CriterionSlug == data.Design).InterviewerIds);
        Assert.Equal(
            data.Opening.Version,
            (
                await scope
                    .GetRequiredService<IOpeningsService>()
                    .GetAsync(data.Opening.Slug, Token)
            ).Version
        );
        var history = await service.GetExpertiseHistoryAsync(person.PersonSlug, new(0, 25), Token);
        Assert.Equal(2, history.TotalCount);
        Assert.All(history.Items, x => Assert.Equal(data.Owner.ToString("D"), x.ActorId));
    }

    [Fact]
    public async Task InterviewerRegistry_PausedPerson_RetainsSelectionButRemovesSuggestionsAndCoverage()
    {
        var data = await PrepareAsync();
        var person = await RegisterAsync(data, "Paused interviewer");
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewersService>();
        var q = await QualifyAsync(service, data.Testing);
        person = await service.SaveExpertiseAsync(
            person.PersonSlug,
            new(person.Version, true, [q], [], ""),
            Token
        );
        await service.SavePoolAsync(data.Opening.Slug, new(0, [person.PersonId]), Token);
        await service.SaveExpertiseAsync(
            person.PersonSlug,
            new(person.Version, false, [q], [], "Paused"),
            Token
        );
        var pool = await service.GetPoolAsync(data.Opening.Slug, Token);
        Assert.False(Assert.Single(pool.Members).IsActive);
        Assert.All(pool.Coverage, x => Assert.Empty(x.InterviewerIds));
        Assert.Single((await service.ListAsync(new(), null, "paused", false, Token)).Items);
        await service.SavePoolAsync(data.Opening.Slug, new(pool.Version, []), Token);
        Assert.Empty(
            (await service.ListCandidatesAsync(data.Opening.Slug, new(), null, Token)).Items
        );
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            service.SavePoolAsync(data.Opening.Slug, new(2, [person.PersonId]), Token)
        );
    }

    [Fact]
    public async Task InterviewerQualifications_TargetAndRubricChanges_RequireAdequateExplicitConfirmation()
    {
        var data = await PrepareAsync();
        var person = await RegisterAsync(data, "Assessor");
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewersService>();
        var low = await QualifyAsync(service, data.Testing, false);
        person = await service.SaveExpertiseAsync(
            person.PersonSlug,
            new(person.Version, true, [low], [], ""),
            Token
        );
        await service.SavePoolAsync(data.Opening.Slug, new(0, [person.PersonId]), Token);
        Assert.All((await service.GetPoolAsync(data.Opening.Slug, Token)).Coverage, x =>
            Assert.Empty(x.InterviewerIds)
        );
        var high = await QualifyAsync(service, data.Testing);
        person = await service.SaveExpertiseAsync(
            person.PersonSlug,
            new(person.Version, true, [high], [], ""),
            Token
        );
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var criterion = await criteria.GetAsync(data.Testing, Token);
        await criteria.SaveDraftAsync(
            criterion.Slug,
            new(
                criterion.Draft!.Content with
                {
                    Description = "Changed expectations",
                },
                "",
                criterion.Version
            ),
            Token
        );
        var changed = (await service.GetPoolAsync(data.Opening.Slug, Token)).Coverage.Single(x =>
            x.CriterionSlug == data.Testing
        );
        Assert.Empty(changed.InterviewerIds);
        Assert.Equal(person.PersonId, Assert.Single(changed.ReviewRequiredIds));
        Assert.True(
            Assert
                .Single((await service.GetExpertiseAsync(person.PersonSlug, Token)).Criteria)
                .NeedsReview
        );
        person = await service.SaveExpertiseAsync(
            person.PersonSlug,
            new(
                person.Version,
                true,
                [high],
                [],
                "Unrelated notes preserve unconfirmed qualification"
            ),
            Token
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.SaveExpertiseAsync(
                person.PersonSlug,
                new(
                    person.Version,
                    true,
                    [high with { MaximumLevelKey = low.MaximumLevelKey }],
                    [],
                    ""
                ),
                Token
            )
        );
        var reviewed = await QualifyAsync(service, data.Testing);
        await service.SaveExpertiseAsync(
            person.PersonSlug,
            new(person.Version, true, [reviewed], [], "Confirmed"),
            Token
        );
        Assert.Single(
            (await service.GetPoolAsync(data.Opening.Slug, Token))
                .Coverage.Single(x => x.CriterionSlug == data.Testing)
                .InterviewerIds
        );
    }

    [Fact]
    public async Task InterviewerSuggestions_ComplementaryPeople_RanksAdditionalCoverageAndHonorsExclusion()
    {
        var data = await PrepareAsync();
        var technical = await RegisterAsync(data, "Technical");
        var manager = await RegisterAsync(data, "PM");
        var duplicate = await RegisterAsync(data, "Another technical");
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewersService>();
        var testing = await QualifyAsync(service, data.Testing);
        var design = await QualifyAsync(service, data.Design);
        foreach (var profile in new[] { technical, duplicate })
            await service.SaveExpertiseAsync(
                profile.PersonSlug,
                new(profile.Version, true, [testing], [], ""),
                Token
            );
        await service.SaveExpertiseAsync(
            manager.PersonSlug,
            new(manager.Version, true, [design], [], ""),
            Token
        );
        await service.SavePoolAsync(data.Opening.Slug, new(0, [technical.PersonId]), Token);
        var suggestions = await service.ListCandidatesAsync(data.Opening.Slug, new(), null, Token);
        Assert.Equal(manager.PersonId, suggestions.Items[0].PersonId);
        Assert.Equal(1, suggestions.Items[0].AdditionalCriteria);
        Assert.Equal(0, suggestions.Items[1].AdditionalCriteria);
        var full = await service.SavePoolAsync(
            data.Opening.Slug,
            new(1, [technical.PersonId, manager.PersonId]),
            Token
        );
        Assert.All(full.Coverage, x => Assert.Single(x.InterviewerIds));
        var openings = scope.GetRequiredService<IOpeningsService>();
        var opening = await openings.GetAsync(data.Opening.Slug, Token);
        await openings.SaveDraftAsync(
            opening.Slug,
            new(
                opening.Draft with
                {
                    Requirements = [new(data.Design, null, null, "", true)],
                },
                opening.Version,
                opening.SourceVersion
            ),
            Token
        );
        Assert.Equal(
            data.Testing,
            Assert.Single((await service.GetPoolAsync(opening.Slug, Token)).Coverage).CriterionSlug
        );
        Assert.Single((await service.ListAsync(new(0, 1), "technical", null, false, Token)).Items);
    }

    [Fact]
    public async Task InterviewerRegistry_ForeignReferencesAndStaleVersions_RefusesChangesAtomically()
    {
        var data = await PrepareAsync();
        var other = await PrepareAsync();
        var person = await RegisterAsync(data, "Local");
        var foreign = await RegisterAsync(other, "Foreign");
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewersService>();
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            service.RegisterAsync(new(foreign.PersonId), Token)
        );
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            service.GetExpertiseAsync(foreign.PersonSlug, Token)
        );
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            service.SavePoolAsync(data.Opening.Slug, new(0, [foreign.PersonId]), Token)
        );
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            service.GetQualificationSourceAsync(other.Testing, 1, Token)
        );
        await service.SaveExpertiseAsync(
            person.PersonSlug,
            new(person.Version, false, [], [], ""),
            Token
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.SaveExpertiseAsync(
                person.PersonSlug,
                new(person.Version, true, [], [], ""),
                Token
            )
        );
        await service.SavePoolAsync(data.Opening.Slug, new(0, []), Token);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.SavePoolAsync(data.Opening.Slug, new(0, []), Token)
        );
    }

    [Fact]
    public async Task InterviewerRegistry_IndependentPermissionsAndPersonnelDrafts_RefusesImplicitEligibility()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var people = scope.GetRequiredService<IPeople>();
        var draft = await people.CreateAsync(new("Unapplied", null), Token);
        var service = scope.GetRequiredService<IInterviewersService>();
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            service.RegisterAsync(new(draft.Id), Token)
        );
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(data.Owner, new(InterviewerPermissions.Maintain, false, 1), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.RegisterAsync(new(draft.Id), Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.GetPoolAsync(data.Opening.Slug, Token)
        );
    }

    [Fact]
    public async Task InterviewerRegistry_ConcurrentRegistration_CommitsOnlyOneProfileAndAudit()
    {
        var data = await PrepareAsync();
        await using var setup = fixture.Services(data.Owner, data.Organization);
        var people = setup.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Concurrent", null), Token);
        await people.ApplyAsync(person.Slug, person.Version, Token);
        async Task<bool> RegisterAsync()
        {
            await using var scope = fixture.Services(data.Owner, data.Organization);
            try
            {
                await scope
                    .GetRequiredService<IInterviewersService>()
                    .RegisterAsync(new(person.Id), Token);
                return true;
            }
            catch (HiringConflictException)
            {
                return false;
            }
        }

        // A request that sees the committed profile can return it without another write.
        Assert.Contains(true, await Task.WhenAll(RegisterAsync(), RegisterAsync()));

        await using var read = fixture.Services(data.Owner, data.Organization);
        var registry = read.GetRequiredService<IInterviewersService>();
        var profile = Assert.Single(
            (await registry.ListAsync(new(), "Concurrent", null, false, Token)).Items
        );
        Assert.Equal(person.Id, profile.PersonId);
        var audit = Assert.Single(
            (await registry.GetExpertiseHistoryAsync(person.Slug, new(), Token)).Items
        );
        Assert.Equal("interviewer.registered", audit.Action);
    }

    [Fact]
    public async Task InterviewerRegistry_LinkedAccountSuspension_RemovesEligibilityWithoutGrantingAccess()
    {
        var data = await PrepareAsync();
        var account = await fixture.Account(Guid.NewGuid().ToString());
        await using var admin = fixture.Services(data.Owner, data.Organization);
        var email = $"{Guid.NewGuid():N}@example.test";
        var invitation = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using (var recipient = fixture.Services(account.Id, null, email))
            await recipient
                .GetRequiredService<IOrganizationInvitations>()
                .AcceptAsync(invitation.Token, Token);
        var person = await RegisterAsync(data, "Linked interviewer", account.Id);
        var service = admin.GetRequiredService<IInterviewersService>();
        var qualification = await QualifyAsync(service, data.Testing);
        await service.SaveExpertiseAsync(
            person.PersonSlug,
            new(person.Version, true, [qualification], [], ""),
            Token
        );
        await service.SavePoolAsync(data.Opening.Slug, new(0, [person.PersonId]), Token);
        await using (var selected = fixture.Services(account.Id, data.Organization))
        {
            await Assert.ThrowsAsync<AccessDeniedException>(() =>
                selected
                    .GetRequiredService<IInterviewersService>()
                    .GetExpertiseAsync(person.PersonSlug, Token)
            );
            Assert.Empty(
                await selected.GetRequiredService<IBusinessPermissions>().ListMineAsync(Token)
            );
        }

        var access = admin.GetRequiredService<IOrganizationAccess>();
        var membership = (await access.ListMembersAsync(Token)).Single(x => x.UserId == account.Id);
        await access.SuspendMembershipAsync(account.Id, membership.Version, Token);
        Assert.False(
            Assert.Single((await service.GetPoolAsync(data.Opening.Slug, Token)).Members).IsActive
        );
        Assert.False((await service.GetExpertiseAsync(person.PersonSlug, Token)).IsAvailable);
        Assert.All((await service.GetPoolAsync(data.Opening.Slug, Token)).Coverage, x =>
            Assert.Empty(x.InterviewerIds)
        );
        Assert.Equal(
            2,
            (await service.GetExpertiseHistoryAsync(person.PersonSlug, new(), Token)).TotalCount
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterviewerRegistry_ForeignTrackedChanges_RejectsBothSavePaths(
        bool asynchronous
    )
    {
        var data = await PrepareAsync();
        var profile = await RegisterAsync(data, "Owned");
        object entity;
        object pool;
        await using (var source = fixture.Services(data.Owner, data.Organization))
        {
            var service = source.GetRequiredService<IInterviewersService>();
            await service.SaveExpertiseAsync(
                profile.PersonSlug,
                new(profile.Version, true, [], [".NET"], ""),
                Token
            );
            await service.SavePoolAsync(data.Opening.Slug, new(0, [profile.PersonId]), Token);
            var entries = source
                .GetRequiredService<HiringDbContext>()
                .ChangeTracker.Entries()
                .ToArray();
            entity = entries.Single(x => x.Metadata.ClrType.Name == "InterviewerExpertise").Entity;
            pool = entries.Single(x => x.Metadata.ClrType.Name == "OpeningInterviewerPool").Entity;
        }

        var other = await PrepareAsync();
        await using var target = fixture.Services(other.Owner, other.Organization);
        var db = target.GetRequiredService<HiringDbContext>();
        db.Attach(entity);
        db.Attach(pool);
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        ((string[])db.Entry(entity).Property("technologies").CurrentValue!)[0] = "Foreign change";
        ((Guid[])db.Entry(pool).Property("personIds").CurrentValue!)[0] = Guid.NewGuid();
        await Assert.ThrowsAsync<TenantOwnershipException>(async () =>
        {
            if (asynchronous)
                await db.SaveChangesAsync(Token);
            else
                db.SaveChanges();
        });
    }

    private async Task<PersonDetail[]> RecordPeopleAsync(Workspace workspace, params string[] names)
    {
        await using var scope = fixture.Services(workspace.Owner, workspace.Organization);
        var people = scope.GetRequiredService<IPeople>();
        var recorded = new List<PersonDetail>();
        foreach (var name in names)
        {
            var draft = await people.CreateAsync(new(name, null), Token);
            recorded.Add(await people.ApplyAsync(draft.Slug, draft.Version, Token));
        }

        return [.. recorded];
    }

    private async Task<AuditRecord[]> ListAuditAsync(Workspace workspace)
    {
        await using var scope = fixture.Services(workspace.Owner, workspace.Organization);
        var key = workspace.Organization.ToString("D");
        return await scope
            .GetRequiredService<HiringDbContext>()
            .Set<AuditRecord>()
            .AsNoTracking()
            .Where(row => row.TenantKey == key)
            .ToArrayAsync(Token);
    }

    [Fact]
    public async Task InterviewerPoolRegistration_SelectedPeople_RegistersAndAddsInOneCommit()
    {
        var data = await PrepareAsync();
        var existing = await RegisterAsync(data, "Existing member");
        var people = await RecordPeopleAsync(data, "New technical", "New manager");
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewersService>();
        await service.SavePoolAsync(data.Opening.Slug, new(0, [existing.PersonId]), Token);
        var before = await ListAuditAsync(data);

        var pool = await service.RegisterPoolMembersAsync(
            data.Opening.Slug,
            new(1, [people[0].Id, people[1].Id]),
            Token
        );

        Assert.Equal(2, pool.Version);
        Assert.Equal(
            new[] { existing.PersonId, people[0].Id, people[1].Id }.Order(),
            pool.Members.Select(member => member.PersonId).Order()
        );
        Assert.All(pool.Members, member => Assert.True(member.IsActive));
        var registry = await service.ListAsync(new(0, 25), "New", null, false, Token);
        Assert.Equal(
            people.Select(person => person.Id).Order(),
            registry.Items.Select(profile => profile.PersonId).Order()
        );
        var added = (await ListAuditAsync(data))
            .ExceptBy(before.Select(row => row.Id), row => row.Id)
            .ToArray();
        Assert.Equal(
            people.Select(person => person.Id.ToString("D")).Order(),
            added
                .Where(row => row.Action == "interviewer.registered")
                .Select(row => row.SubjectKey)
                .Order()
        );
        var saved = Assert.Single(added, row => row.Action == "opening.interviewer-pool-saved");
        Assert.Equal(3, added.Length);
        Assert.Equal(data.Owner.ToString("D"), saved.ActorKey);
    }

    [Fact]
    public async Task InterviewerPoolRegistration_StalePoolVersion_LeavesNoRegistrationsOrAudit()
    {
        var data = await PrepareAsync();
        var people = await RecordPeopleAsync(data, "Stale first", "Stale second");
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewersService>();
        await service.SavePoolAsync(data.Opening.Slug, new(0, []), Token);
        var before = await ListAuditAsync(data);

        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.RegisterPoolMembersAsync(
                data.Opening.Slug,
                new(0, [people[0].Id, people[1].Id]),
                Token
            )
        );

        await using var read = fixture.Services(data.Owner, data.Organization);
        var fresh = read.GetRequiredService<IInterviewersService>();
        Assert.Empty((await fresh.ListAsync(new(0, 25), "Stale", null, false, Token)).Items);
        Assert.Equal(
            2,
            (await fresh.ListRegistrationCandidatesAsync(new(0, 25), "Stale", Token)).TotalCount
        );
        var pool = await fresh.GetPoolAsync(data.Opening.Slug, Token);
        Assert.Equal(1, pool.Version);
        Assert.Empty(pool.Members);
        Assert.Equal(before.Length, (await ListAuditAsync(data)).Length);
    }

    [Fact]
    public async Task InterviewerPoolRegistration_PoolRefusalAfterRegistration_RollsBackRegistrations()
    {
        var data = await PrepareAsync();
        var paused = await RegisterAsync(data, "Paused registered");
        var people = await RecordPeopleAsync(data, "Rollback fresh");
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewersService>();
        await service.SaveExpertiseAsync(
            paused.PersonSlug,
            new(paused.Version, false, [], [], "Paused"),
            Token
        );
        var draft = await scope
            .GetRequiredService<IPeople>()
            .CreateAsync(new("Unapplied", null), Token);
        var before = await ListAuditAsync(data);

        async Task RefuseAsync(params Guid[] personIds)
        {
            await using var request = fixture.Services(data.Owner, data.Organization);
            await Assert.ThrowsAsync<HiringValidationException>(() =>
                request
                    .GetRequiredService<IInterviewersService>()
                    .RegisterPoolMembersAsync(data.Opening.Slug, new(0, personIds), Token)
            );
        }

        // The fresh registration is flushed before the pool step refuses the paused interviewer.
        await RefuseAsync(people[0].Id, paused.PersonId);
        await RefuseAsync(people[0].Id, draft.Id);
        await RefuseAsync();

        await using var read = fixture.Services(data.Owner, data.Organization);
        var fresh = read.GetRequiredService<IInterviewersService>();
        Assert.Empty((await fresh.ListAsync(new(0, 25), "Rollback", null, false, Token)).Items);
        Assert.Equal(0, (await fresh.GetPoolAsync(data.Opening.Slug, Token)).Version);
        Assert.Equal(before.Length, (await ListAuditAsync(data)).Length);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InterviewerPoolRegistration_MissingRegistryOrOpeningMaintenance_IsDenied(
        bool revokeRegistryMaintenance
    )
    {
        var data = await PrepareAsync();
        var people = await RecordPeopleAsync(data, "Guarded");
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        if (revokeRegistryMaintenance)
        {
            // Viewing keeps pool selection possible; only registration authority is removed.
            await grants.ChangeAsync(data.Owner, new(InterviewerPermissions.View, true, 0), Token);
            await grants.ChangeAsync(
                data.Owner,
                new(InterviewerPermissions.Maintain, false, 1),
                Token
            );
        }
        else
            await grants.ChangeAsync(data.Owner, new(OpeningPermissions.Maintain, false, 1), Token);
        var before = await ListAuditAsync(data);

        await using var denied = fixture.Services(data.Owner, data.Organization);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            denied
                .GetRequiredService<IInterviewersService>()
                .RegisterPoolMembersAsync(data.Opening.Slug, new(0, [people[0].Id]), Token)
        );

        Assert.Equal(before.Length, (await ListAuditAsync(data)).Length);
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class GrowthFrameworkTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private const string Source =
        "  Original .NET expectations\r\nUse async; preserve this example.\n\nActive use: 1 XP per six months.  ";

    private static SkillDraft Complete(string name = ".NET platform") =>
        new(
            name,
            "Build and operate .NET services.",
            [
                new(
                    "basic",
                    "Basic",
                    "Explain the runtime.",
                    [new("runtime", "Explain managed execution.", null)]
                ),
                new(
                    "advanced",
                    "Advanced",
                    "Operate production services.",
                    [new("production", "Demonstrate active production use.", 2)]
                ),
            ]
        );

    [Theory]
    [InlineData("runtime")]
    [InlineData("RUNTIME")]
    public async Task Unit_PointKeysRepeatedAcrossLevels_RejectsAmbiguousCoverageWithoutSaving(
        string repeatedKey
    )
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var skills = scope.GetRequiredService<ISkills>();
        var skill = await skills.CreateAsync(Token);
        var content = Complete();
        var ambiguous = content with
        {
            Levels =
            [
                content.Levels[0],
                content.Levels[1] with
                {
                    Points = [new(repeatedKey, "A distinct advanced expectation", null)],
                },
            ],
        };
        var error = await Assert.ThrowsAsync<GrowthValidationException>(() =>
            skills.SaveDraftAsync(skill.Slug, new(ambiguous, skill.Version), Token)
        );
        Assert.Equal("growth.skill.levels-invalid", error.Code);
        await using var fresh = fixture.Services(owner, organization.Id);
        var unchanged = await fresh.GetRequiredService<ISkills>().GetAsync(skill.Slug, Token);
        Assert.Equal(skill.Version, unchanged.Version);
        Assert.Single((await skills.HistoryAsync(skill.Slug, new(), Token)).Items);
    }

    [Fact]
    public async Task Framework_PublicationRevisionAndTagChanges_PreservesPinnedProfileAndVerbatimSource()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var skills = scope.GetRequiredService<ISkills>();
        var profiles = scope.GetRequiredService<ITargetProfiles>();
        var tags = scope.GetRequiredService<ISkillTags>();
        var skill = await skills.CreateAsync(Token);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            skills.PublishAsync(skill.Slug, skill.Version, Token)
        );
        skill = await skills.SaveDraftAsync(skill.Slug, new(Complete(), skill.Version), Token);
        skill = await skills.PublishAsync(skill.Slug, skill.Version, Token);
        Assert.Null(skill.Draft);
        await FrameworkSourceProvenance.SetSkillSourceAsync(
            fixture,
            organization.Id,
            skill.Id,
            1,
            Source
        );
        var profile = await profiles.CreateAsync(Token);
        var profileContent = new TargetProfileDraft(
            "Backend Engineer/Senior",
            "Career expectations",
            [new(skill.Slug, 1, "advanced")]
        );
        profile = await profiles.SaveDraftAsync(
            profile.Slug,
            new(profileContent, profile.Version),
            Token
        );
        profile = await profiles.PublishAsync(profile.Slug, profile.Version, Token);
        await FrameworkSourceProvenance.SetProfileSourceAsync(
            fixture,
            organization.Id,
            profile.Id,
            1,
            "Exact profile source"
        );
        // Provenance is seeded outside EF; drop tracked rows so revisions copy the stored values.
        scope.GetRequiredService<GrowthDbContext>().ChangeTracker.Clear();
        var tag = await tags.CreateAsync(new(".NET", "Technology"), Token);
        skill = await skills.SetTagsAsync(skill.Slug, new([tag.Id], skill.Version), Token);
        await tags.SaveAsync(tag.Id, new("Dotnet", "Platform", tag.Version), Token);
        skill = await skills.ReviseAsync(skill.Slug, skill.Version, Token);
        var renamed = Complete("Revised .NET");
        skill = await skills.SaveDraftAsync(
            skill.Slug,
            new(
                renamed with
                {
                    Levels = [renamed.Levels[0], renamed.Levels[1] with { Label = "Expert" }],
                },
                skill.Version
            ),
            Token
        );
        skill = await skills.PublishAsync(skill.Slug, skill.Version, Token);
        Assert.Equal(2, skill.Published!.Number);
        Assert.Equal(
            ".NET platform",
            (await skills.GetRevisionAsync(skill.Slug, 1, Token)).Content.Name
        );
        foreach (var number in new[] { 1, 2 })
            Assert.Equal(
                Source,
                await FrameworkSourceProvenance.SkillSourceAsync(
                    fixture,
                    organization.Id,
                    skill.Id,
                    number
                )
            );

        var current = await profiles.GetAsync(profile.Slug, Token);
        var requirement = Assert.Single(current.Published!.Content.Requirements);
        Assert.Equal(1, requirement.Revision);
        Assert.Equal("advanced", requirement.LevelKey);
        var pinned = new ProfileRequirementDetail(
            skill.Slug,
            1,
            "advanced",
            ".NET platform",
            "Advanced"
        );
        Assert.Equal<ProfileRequirementDetail>([pinned], current.Published.Requirements);
        Assert.Equal<ProfileRequirementDetail>(
            [pinned],
            (await profiles.GetRevisionAsync(profile.Slug, 1, Token)).Requirements
        );
        var profileHistory = await profiles.HistoryAsync(profile.Slug, new(0, 100), Token);
        var profilePublished = await profiles.HistoryEntryAsync(
            profile.Slug,
            Assert.Single(profileHistory.Items, x => x.Action == "target-profile.published").Id,
            Token
        );
        var snapshotRequirement = Assert.Single(
            profilePublished
                .Details.GetProperty("Snapshot")
                .GetProperty("Requirements")
                .EnumerateArray()
        );
        Assert.Equal(".NET platform", snapshotRequirement.GetProperty("SkillName").GetString());
        Assert.Equal("Advanced", snapshotRequirement.GetProperty("LevelLabel").GetString());
        var nextProfile = await profiles.ReviseAsync(profile.Slug, profile.Version, Token);
        Assert.Equal(1, Assert.Single(nextProfile.Draft!.Content.Requirements).Revision);
        Assert.Equal<ProfileRequirementDetail>([pinned], nextProfile.Draft.Requirements);
        Assert.Equal(
            "Exact profile source",
            await FrameworkSourceProvenance.ProfileSourceAsync(
                fixture,
                organization.Id,
                profile.Id,
                2
            )
        );
        var history = await skills.HistoryAsync(skill.Slug, new(0, 100), Token);
        Assert.Equal(7, history.TotalCount);
        var published = new List<GrowthHistoryEntry>();
        foreach (var item in history.Items.Where(x => x.Action == "skill.published"))
            published.Add(await skills.HistoryEntryAsync(skill.Slug, item.Id, Token));

        Assert.Contains(published, x =>
            x.Details.GetProperty("Snapshot").GetProperty("Content").GetProperty("Name").GetString()
            == ".NET platform"
        );
        Assert.All(published, x =>
            Assert.False(
                x.Details.GetProperty("Snapshot")
                    .GetProperty("Content")
                    .TryGetProperty("SourceText", out _)
            )
        );
        Assert.False(scope.GetRequiredService<GrowthDbContext>().Database.HasPendingModelChanges());
        Assert.Single((await profiles.ListAsync(new(), "backend", Token)).Items);
    }

    [Fact]
    public async Task Framework_StaleWritesAndInvalidRequirements_RejectsWithoutAppendingAcceptedHistory()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var skills = scope.GetRequiredService<ISkills>();
        var profiles = scope.GetRequiredService<ITargetProfiles>();
        var skill = await skills.CreateAsync(Token);
        var saved = await skills.SaveDraftAsync(skill.Slug, new(Complete(), skill.Version), Token);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            skills.SaveDraftAsync(skill.Slug, new(Complete("Lost edit"), skill.Version), Token)
        );
        var profile = await profiles.CreateAsync(Token);
        var content = new TargetProfileDraft("Backend", "", [new(skill.Slug, 1, "advanced")]);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            profiles.SaveDraftAsync(profile.Slug, new(content, profile.Version), Token)
        );
        saved = await skills.PublishAsync(skill.Slug, saved.Version, Token);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            profiles.SaveDraftAsync(
                profile.Slug,
                new(
                    content with
                    {
                        Requirements = [new(skill.Slug, 1, "missing")],
                    },
                    profile.Version
                ),
                Token
            )
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            profiles.SaveDraftAsync(
                profile.Slug,
                new(
                    content with
                    {
                        Requirements =
                        [
                            new(skill.Slug, 1, "advanced"),
                            new(skill.Slug, 1, "basic"),
                        ],
                    },
                    profile.Version
                ),
                Token
            )
        );
        Assert.Equal(1, (await profiles.HistoryAsync(profile.Slug, new(), Token)).TotalCount);
        Assert.Equal(
            ".NET platform",
            (await skills.GetAsync(saved.Slug, Token)).Published!.Content.Name
        );
    }

    [Fact]
    public async Task Framework_PermissionsRevocationAndForeignTenantReferences_EnforcesCurrentAdmission()
    {
        var (owner, organization) = await OrganizationAsync(false);
        await using var scope = fixture.Services(owner, organization.Id);
        var skills = scope.GetRequiredService<ISkills>();
        var profiles = scope.GetRequiredService<ITargetProfiles>();
        var tags = scope.GetRequiredService<ISkillTags>();
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            skills.ListAsync(new(), null, null, null, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() => profiles.CreateAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            tags.CreateAsync(new("Hard", "Kind"), Token)
        );
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        var grant = await permissions.ChangeAsync(
            owner,
            new(GrowthPermissions.MaintainFramework, true, 0),
            Token
        );
        var skill = await skills.CreateAsync(Token);
        skill = await skills.SaveDraftAsync(skill.Slug, new(Complete(), skill.Version), Token);
        skill = await skills.PublishAsync(skill.Slug, skill.Version, Token);
        var tag = await tags.CreateAsync(new("Hard", "Kind"), Token);
        var (otherOwner, other) = await OrganizationAsync();
        await using var foreign = fixture.Services(otherOwner, other.Id);
        var foreignSkills = foreign.GetRequiredService<ISkills>();
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            foreignSkills.GetAsync(skill.Slug, Token)
        );
        var ownSkill = await foreignSkills.CreateAsync(Token);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            foreignSkills.SetTagsAsync(ownSkill.Slug, new([tag.Id], ownSkill.Version), Token)
        );
        var foreignProfiles = foreign.GetRequiredService<ITargetProfiles>();
        var ownProfile = await foreignProfiles.CreateAsync(Token);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            foreignProfiles.SaveDraftAsync(
                ownProfile.Slug,
                new(new("Foreign", "", [new(skill.Slug, 1, "basic")]), ownProfile.Version),
                Token
            )
        );
        await permissions.ChangeAsync(
            owner,
            new(GrowthPermissions.MaintainFramework, false, grant.Version),
            Token
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() => skills.GetAsync(skill.Slug, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            skills.HistoryAsync(skill.Slug, new(), Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() => tags.ListAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            profiles.ListAsync(new(), null, Token)
        );
    }

    [Fact]
    public async Task SkillHistory_EntryReads_ReadOneSnapshotBehindTheListAdmission()
    {
        var subject = "growth-history-" + Guid.NewGuid();
        var owner = (await fixture.Account(subject)).Id;
        OrganizationSummary organization;
        await using (var global = fixture.Services(owner, null))
            organization = await global
                .GetRequiredService<IOrganizationAccess>()
                .CreateAsync("Growth history", Token);

        await using var scope = fixture.Services(owner, organization.Id);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        var grant = await permissions.ChangeAsync(
            owner,
            new(GrowthPermissions.MaintainFramework, true, 0),
            Token
        );
        var skills = scope.GetRequiredService<ISkills>();
        var large = Complete() with { Description = new string('s', 16_000) };
        var skill = await skills.CreateAsync(Token);
        skill = await skills.SaveDraftAsync(skill.Slug, new(large, skill.Version), Token);
        skill = await skills.PublishAsync(skill.Slug, skill.Version, Token);
        var other = await skills.CreateAsync(Token);
        var profiles = scope.GetRequiredService<ITargetProfiles>();
        var profile = await profiles.CreateAsync(Token);

        var reads = new AuditPayloadReads();
        await using var observed = fixture.Services(
            owner,
            organization.Id,
            configureServices: services =>
                services.AddDbContext<GrowthDbContext>(options => options.AddInterceptors(reads))
        );
        var history = await observed
            .GetRequiredService<ISkills>()
            .HistoryAsync(skill.Slug, new(0, 100), Token);
        var profileHistory = await observed
            .GetRequiredService<ITargetProfiles>()
            .HistoryAsync(profile.Slug, new(0, 100), Token);
        Assert.Equal(3, history.TotalCount);
        Assert.Single(profileHistory.Items);
        Assert.Equal(0, reads.FullSnapshots);
        Assert.Equal(0, reads.SnapshotReferences);

        var published = Assert.Single(history.Items, x => x.Action == "skill.published");
        var entry = await observed
            .GetRequiredService<ISkills>()
            .HistoryEntryAsync(skill.Slug, published.Id, Token);
        Assert.Equal(published.Id, entry.Id);
        Assert.Equal(owner.ToString("D"), entry.ActorId);
        Assert.Equal(
            large.Description,
            entry
                .Details.GetProperty("Snapshot")
                .GetProperty("Content")
                .GetProperty("Description")
                .GetString()
        );
        Assert.Equal(1, reads.FullSnapshots);
        var otherEntry = Assert.Single((await skills.HistoryAsync(other.Slug, new(), Token)).Items);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            skills.HistoryEntryAsync(skill.Slug, otherEntry.Id, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            skills.HistoryEntryAsync(skill.Slug, Guid.CreateVersion7(), Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            profiles.HistoryEntryAsync(profile.Slug, published.Id, Token)
        );
        Assert.Equal(
            "target-profile.created",
            (
                await profiles.HistoryEntryAsync(
                    profile.Slug,
                    Assert.Single(profileHistory.Items).Id,
                    Token
                )
            ).Action
        );

        using (var client = fixture.Client(subject))
        {
            var path = $"/api/organizations/{organization.Slug}/growth/skills/{skill.Slug}/history";
            Assert.Equal(
                published.Id,
                (
                    await client.GetFromJsonAsync<GrowthHistoryEntry>(
                        $"{path}/{published.Id}",
                        Token
                    )
                )!.Id
            );
            Assert.Equal(
                HttpStatusCode.NotFound,
                (await client.GetAsync($"{path}/{otherEntry.Id}", Token)).StatusCode
            );
        }

        var (foreignOwner, foreign) = await OrganizationAsync();
        await using (var foreignScope = fixture.Services(foreignOwner, foreign.Id))
        {
            var foreignSkills = foreignScope.GetRequiredService<ISkills>();
            var foreignSkill = await foreignSkills.CreateAsync(Token);
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                foreignSkills.HistoryEntryAsync(skill.Slug, published.Id, Token)
            );
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                foreignSkills.HistoryEntryAsync(foreignSkill.Slug, published.Id, Token)
            );
        }

        await permissions.ChangeAsync(
            owner,
            new(GrowthPermissions.MaintainFramework, false, grant.Version),
            Token
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            skills.HistoryEntryAsync(skill.Slug, published.Id, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            profiles.HistoryEntryAsync(profile.Slug, published.Id, Token)
        );
    }

    [Fact]
    public async Task Skills_GroupedTagFiltersAndLiteralSearch_ReturnsStableAuthorizedPages()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var skills = scope.GetRequiredService<ISkills>();
        var tags = scope.GetRequiredService<ISkillTags>();
        var hard = await tags.CreateAsync(new("Hard", "Kind"), Token);
        var soft = await tags.CreateAsync(new("Soft", "kind"), Token);
        var dotnet = await tags.CreateAsync(new(".NET", "Technology"), Token);
        for (var index = 0; index < 3; index++)
        {
            var skill = await skills.CreateAsync(Token);
            skill = await skills.SaveDraftAsync(
                skill.Slug,
                new(Complete("Skill " + index), skill.Version),
                Token
            );
            await skills.SetTagsAsync(
                skill.Slug,
                new(index < 2 ? [hard.Id, dotnet.Id] : [soft.Id], skill.Version),
                Token
            );
        }

        var first = await skills.ListAsync(new(0, 1), "skill", null, [hard.Id, soft.Id], Token);
        var second = await skills.ListAsync(new(1, 1), "skill", null, [hard.Id, soft.Id], Token);
        Assert.Equal(3, first.TotalCount);
        Assert.NotEqual(first.Items[0].Slug, second.Items[0].Slug);
        Assert.Equal(
            2,
            (
                await skills.ListAsync(new(), null, null, [hard.Id, soft.Id, dotnet.Id], Token)
            ).TotalCount
        );
        Assert.Empty((await skills.ListAsync(new(), "%", null, null, Token)).Items);
        await Assert.ThrowsAsync<InvalidPageException>(() =>
            skills.ListAsync(new(0, 101), null, null, null, Token)
        );
    }

    [Fact]
    public async Task Tags_CaseInsensitiveDuplicateVocabulary_RejectsDuplicateGroupAndName()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var tags = scope.GetRequiredService<ISkillTags>();
        await tags.CreateAsync(new("Hard", "Kind"), Token);
        var error = await Assert.ThrowsAsync<GrowthValidationException>(() =>
            tags.CreateAsync(new(" hard ", "kind"), Token)
        );
        Assert.Equal("growth.tag.duplicate", error.Code);
    }

    [Fact]
    public async Task Tags_DeleteAssignedTag_PreservesRequirementsAndHistoryWhileInvalidatingSkillVersions()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var tags = scope.GetRequiredService<ISkillTags>();
        var skills = scope.GetRequiredService<ISkills>();
        var profiles = scope.GetRequiredService<ITargetProfiles>();
        var removed = await tags.CreateAsync(new("Hard", "Kind"), Token);
        var retained = await tags.CreateAsync(new(".NET", "Technology"), Token);
        var skill = await skills.CreateAsync(Token);
        skill = await skills.SaveDraftAsync(skill.Slug, new(Complete(), skill.Version), Token);
        skill = await skills.PublishAsync(skill.Slug, skill.Version, Token);
        skill = await skills.SetTagsAsync(
            skill.Slug,
            new([removed.Id, retained.Id], skill.Version),
            Token
        );
        var profile = await profiles.CreateAsync(Token);
        profile = await profiles.SaveDraftAsync(
            profile.Slug,
            new(new("Senior", "", [new(skill.Slug, 1, "advanced")]), profile.Version),
            Token
        );
        profile = await profiles.PublishAsync(profile.Slug, profile.Version, Token);

        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            tags.DeleteAsync(removed.Id, removed.Version + 1, Token)
        );
        Assert.Equal(2, (await tags.ListAsync(Token)).Count);
        var (foreignOwner, foreignOrganization) = await OrganizationAsync();
        await using var foreign = fixture.Services(foreignOwner, foreignOrganization.Id);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            foreign.GetRequiredService<ISkillTags>().DeleteAsync(removed.Id, removed.Version, Token)
        );
        await using var viewer = fixture.Services(owner, organization.Id);
        var permissions = viewer.GetRequiredService<IBusinessPermissions>();
        var grant = Assert.Single((await permissions.GetAdministrationAsync(Token)).Grants, x =>
            x.UserId == owner && x.Permission == GrowthPermissions.MaintainFramework
        );
        await permissions.ChangeAsync(
            owner,
            new(GrowthPermissions.MaintainFramework, false, grant.Version),
            Token
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            tags.DeleteAsync(removed.Id, removed.Version, Token)
        );
        await permissions.ChangeAsync(
            owner,
            new(GrowthPermissions.MaintainFramework, true, grant.Version + 1),
            Token
        );

        await using var deletion = fixture.Services(owner, organization.Id);
        await deletion
            .GetRequiredService<ISkillTags>()
            .DeleteAsync(removed.Id, removed.Version, Token);
        await using var fresh = fixture.Services(owner, organization.Id);
        var freshSkills = fresh.GetRequiredService<ISkills>();
        var current = await freshSkills.GetAsync(skill.Slug, Token);
        Assert.Equal(skill.Version + 1, current.Version);
        Assert.Equal([retained.Id], current.TagIds);
        Assert.Equal(Complete().Description, current.Published!.Content.Description);
        Assert.Equal(
            retained.Id,
            Assert.Single(await fresh.GetRequiredService<ISkillTags>().ListAsync(Token)).Id
        );
        Assert.Equal(
            1,
            Assert
                .Single(
                    (
                        await fresh
                            .GetRequiredService<ITargetProfiles>()
                            .GetAsync(profile.Slug, Token)
                    )
                        .Published!
                        .Content
                        .Requirements
                )
                .Revision
        );
        var history = await freshSkills.HistoryAsync(skill.Slug, new(), Token);
        Assert.Equal(
            "Hard",
            (await freshSkills.HistoryEntryAsync(skill.Slug, history.Items[0].Id, Token))
                .Details.GetProperty("Snapshot")
                .GetProperty("RemovedTag")
                .GetProperty("Name")
                .GetString()
        );
        Assert.Equal(
            2,
            (await freshSkills.HistoryEntryAsync(skill.Slug, history.Items[1].Id, Token))
                .Details.GetProperty("Snapshot")
                .GetProperty("Tags")
                .GetArrayLength()
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            skills.SetTagsAsync(skill.Slug, new([], skill.Version), Token)
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            freshSkills.SetTagsAsync(skill.Slug, new([removed.Id], current.Version), Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            fresh.GetRequiredService<ISkillTags>().DeleteAsync(removed.Id, removed.Version, Token)
        );
        var unused = await fresh
            .GetRequiredService<ISkillTags>()
            .CreateAsync(new("Hard", "Kind"), Token);
        await fresh.GetRequiredService<ISkillTags>().DeleteAsync(unused.Id, unused.Version, Token);
        await fresh
            .GetRequiredService<ISkillTags>()
            .DeleteAsync(retained.Id, retained.Version, Token);
        await using var final = fixture.Services(owner, organization.Id);
        Assert.Empty(
            (await final.GetRequiredService<ISkills>().GetAsync(skill.Slug, Token)).TagIds
        );
    }

    [Fact]
    public async Task Tags_DeleteAuditFailure_RollsBackVocabularyAssignmentsAndSkillVersions()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var tags = scope.GetRequiredService<ISkillTags>();
        var skills = scope.GetRequiredService<ISkills>();
        var tag = await tags.CreateAsync(new("Hard", "Kind"), Token);
        var skill = await skills.CreateAsync(Token);
        skill = await skills.SetTagsAsync(skill.Slug, new([tag.Id], skill.Version), Token);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var install = new NpgsqlCommand(
            """
            CREATE FUNCTION growth.reject_tag_history() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN RAISE EXCEPTION 'fixture history failure'; END; $$;
            CREATE TRIGGER reject_tag_history BEFORE INSERT ON growth.history FOR EACH ROW EXECUTE FUNCTION growth.reject_tag_history();
            """,
            connection
        );
        await install.ExecuteNonQueryAsync(Token);
        try
        {
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                tags.DeleteAsync(tag.Id, tag.Version, Token)
            );
            await using var fresh = fixture.Services(owner, organization.Id);
            Assert.Equal(
                tag.Id,
                Assert.Single(await fresh.GetRequiredService<ISkillTags>().ListAsync(Token)).Id
            );
            var unchanged = await fresh.GetRequiredService<ISkills>().GetAsync(skill.Slug, Token);
            Assert.Equal(skill.Version, unchanged.Version);
            Assert.Equal([tag.Id], unchanged.TagIds);
            Assert.Equal(
                2,
                (
                    await fresh.GetRequiredService<ISkills>().HistoryAsync(skill.Slug, new(), Token)
                ).TotalCount
            );
        }
        finally
        {
            await using var remove = new NpgsqlCommand(
                "DROP TRIGGER reject_tag_history ON growth.history; DROP FUNCTION growth.reject_tag_history();",
                connection
            );
            await remove.ExecuteNonQueryAsync(Token);
        }
    }

    [Theory]
    [InlineData("SkillRevisionRow", "Name")]
    [InlineData("SkillLevel", "Description")]
    [InlineData("SkillPoint", "Description")]
    [InlineData("TargetProfileRevisionRow", "Name")]
    [InlineData("TargetProfileRequirement", "SkillSlug")]
    public async Task GrowthDbContext_PublishedRootOrChildMutation_RejectsTrackedChanges(
        string type,
        string property
    )
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var skills = scope.GetRequiredService<ISkills>();
        var skill = await skills.CreateAsync(Token);
        skill = await skills.SaveDraftAsync(skill.Slug, new(Complete(), skill.Version), Token);
        await skills.PublishAsync(skill.Slug, skill.Version, Token);
        var profiles = scope.GetRequiredService<ITargetProfiles>();
        var profile = await profiles.CreateAsync(Token);
        profile = await profiles.SaveDraftAsync(
            profile.Slug,
            new(new("Senior", "", [new(skill.Slug, 1, "advanced")]), profile.Version),
            Token
        );
        await profiles.PublishAsync(profile.Slug, profile.Version, Token);
        var db = scope.GetRequiredService<GrowthDbContext>();
        var entry = db.ChangeTracker.Entries().First(x => x.Metadata.ClrType.Name == type);
        entry.Property(property).CurrentValue = "Unexpected mutation";
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(Token));
    }

    [Fact]
    public async Task Framework_RuntimeGrants_ProtectsAuditAndSchema()
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(Token);
        foreach (
            var sql in new[]
            {
                "DELETE FROM growth.history",
                "UPDATE growth.history SET action = 'rewritten'",
                "ALTER TABLE growth.skills ADD COLUMN forbidden text",
                "SELECT * FROM growth.__migrations",
            }
        )
        {
            var error = await Assert.ThrowsAsync<PostgresException>(async () =>
            {
                await using var command = new NpgsqlCommand(sql, connection);
                await command.ExecuteNonQueryAsync(Token);
            });
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
        }
    }

    [Fact]
    public async Task GrowthEndpoints_CsrfValidationAndCanonicalOrganizationAddress_EnforcesHttpBoundary()
    {
        var subject = "growth-http-" + Guid.NewGuid();
        var owner = await fixture.Account(subject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Growth HTTP", Token);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner.Id, new(GrowthPermissions.MaintainFramework, true, 0), Token);
        using var client = fixture.Client(subject);
        var path = $"/api/organizations/{organization.Slug}/growth/skills";
        var tag = await scope
            .GetRequiredService<ISkillTags>()
            .CreateAsync(new("Temporary", ""), Token);
        var deletionPath =
            $"/api/organizations/{organization.Slug}/growth/tags/{tag.Id}?expectedVersion={tag.Version}";
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.DeleteAsync(deletionPath, Token)).StatusCode
        );

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync(path, null, Token)).StatusCode
        );
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.DeleteAsync(deletionPath, Token)).StatusCode
        );

        var response = await client.PostAsync(path, null, Token);
        response.EnsureSuccessStatusCode();
        var skill = (await response.Content.ReadFromJsonAsync<SkillDetail>(Token))!;
        Assert.NotNull(skill.Draft);
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await client.DeleteAsync(
                    path + "/" + skill.Slug + "?expectedVersion=" + skill.Version,
                    Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await client.PostAsJsonAsync(
                    path + "/" + skill.Slug + "/archive",
                    new GrowthVersion(skill.Version),
                    Token
                )
            ).StatusCode
        );
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await client.PostAsJsonAsync(
                    path + "/" + skill.Slug + "/archive",
                    new GrowthVersion(skill.Version),
                    Token
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            (
                await client.DeleteAsync(
                    path + "/" + skill.Slug + "?expectedVersion=" + skill.Version,
                    Token
                )
            ).StatusCode
        );

        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (await client.GetAsync(path + "?pageSize=101", Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await client.GetAsync($"/api/organizations/{organization.Id}/growth/skills", Token)
            ).StatusCode
        );
    }

    [Fact]
    public async Task Framework_AuditInsertFailure_RollsBackDefinitionAndVersion()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var skills = scope.GetRequiredService<ISkills>();
        var skill = await skills.CreateAsync(Token);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var install = new NpgsqlCommand(
            """
            CREATE FUNCTION growth.reject_history() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN RAISE EXCEPTION 'fixture history failure'; END; $$;
            CREATE TRIGGER reject_history BEFORE INSERT ON growth.history FOR EACH ROW EXECUTE FUNCTION growth.reject_history();
            """,
            connection
        );
        await install.ExecuteNonQueryAsync(Token);
        try
        {
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                skills.SaveDraftAsync(
                    skill.Slug,
                    new(Complete("Should roll back"), skill.Version),
                    Token
                )
            );
            await using var fresh = fixture.Services(owner, organization.Id);
            var unchanged = await fresh.GetRequiredService<ISkills>().GetAsync(skill.Slug, Token);
            Assert.Equal(skill.Version, unchanged.Version);
            Assert.Equal("", unchanged.Draft!.Content.Name);
            Assert.Equal(
                1,
                (
                    await fresh.GetRequiredService<ISkills>().HistoryAsync(skill.Slug, new(), Token)
                ).TotalCount
            );
        }
        finally
        {
            await using var remove = new NpgsqlCommand(
                "DROP TRIGGER reject_history ON growth.history; DROP FUNCTION growth.reject_history();",
                connection
            );
            await remove.ExecuteNonQueryAsync(Token);
        }
    }

    [Fact]
    public async Task Skills_ArchiveRestoreAndDraftDeletion_PreservesPublishedReferencesAndRetainedAudit()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var skills = scope.GetRequiredService<ISkills>();
        var skill = await skills.CreateAsync(Token);
        skill = await skills.SaveDraftAsync(
            skill.Slug,
            new(Complete("Archived skill"), skill.Version),
            Token
        );
        skill = await skills.PublishAsync(skill.Slug, skill.Version, Token);
        var profiles = scope.GetRequiredService<ITargetProfiles>();
        var profile = await profiles.CreateAsync(Token);
        profile = await profiles.SaveDraftAsync(
            profile.Slug,
            new(
                new(
                    "Pinned role",
                    "",
                    [new(skill.Slug, 1, skill.Published!.Content.Levels[0].Key)]
                ),
                profile.Version
            ),
            Token
        );
        profile = await profiles.PublishAsync(profile.Slug, profile.Version, Token);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            skills.DeleteAsync(skill.Slug, skill.Version, Token)
        );
        var original = skill.Version;
        skill = await skills.ArchiveAsync(skill.Slug, skill.Version, Token);
        Assert.True(skill.IsArchived);
        Assert.Empty((await skills.ListAsync(new(), null, null, null, Token)).Items);
        Assert.True(
            Assert
                .Single((await skills.ListAsync(new(), null, "archived", null, Token)).Items)
                .IsArchived
        );
        Assert.Equal(1, (await skills.GetRevisionAsync(skill.Slug, 1, Token)).Number);
        Assert.Equal(
            1,
            Assert
                .Single(
                    (await profiles.GetAsync(profile.Slug, Token)).Published!.Content.Requirements
                )
                .Revision
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            skills.RestoreAsync(skill.Slug, original, Token)
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            skills.ReviseAsync(skill.Slug, skill.Version, Token)
        );
        skill = await skills.RestoreAsync(skill.Slug, skill.Version, Token);
        Assert.False(skill.IsArchived);
        Assert.Equal(
            skill.Slug,
            Assert.Single((await skills.ListAsync(new(), null, null, null, Token)).Items).Slug
        );
        Assert.Contains((await skills.HistoryAsync(skill.Slug, new(), Token)).Items, x =>
            x.Action == "skill.archived"
        );

        var draft = await skills.CreateAsync(Token);
        var tag = await scope
            .GetRequiredService<ISkillTags>()
            .CreateAsync(new("Temporary", "Kind"), Token);
        draft = await skills.SetTagsAsync(draft.Slug, new([tag.Id], draft.Version), Token);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            skills.DeleteAsync(draft.Slug, 1, Token)
        );
        await skills.DeleteAsync(draft.Slug, draft.Version, Token);
        await using var verify = fixture.Services(owner, organization.Id);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            verify.GetRequiredService<ISkills>().GetAsync(draft.Slug, Token)
        );
        Assert.Contains(await verify.GetRequiredService<ISkillTags>().ListAsync(Token), x =>
            x.Id == tag.Id
        );
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var audit = new NpgsqlCommand(
            "SELECT count(*) FROM growth.history WHERE subject_key = @id AND action = 'skill.deleted'",
            connection
        );
        audit.Parameters.AddWithValue("id", draft.Id.ToString("D"));
        Assert.Equal(1L, await audit.ExecuteScalarAsync(Token));
    }

    [Fact]
    public async Task Skills_LifecyclePermissionsAndTenant_RejectsForeignAndRevokedWrites()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var skills = scope.GetRequiredService<ISkills>();
        var skill = await skills.CreateAsync(Token);
        var (other, foreign) = await OrganizationAsync();
        await using var foreignScope = fixture.Services(other, foreign.Id);
        var foreignSkills = foreignScope.GetRequiredService<ISkills>();
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            foreignSkills.DeleteAsync(skill.Slug, skill.Version, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            foreignSkills.ArchiveAsync(skill.Slug, skill.Version, Token)
        );
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(GrowthPermissions.MaintainFramework, false, 1), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            skills.DeleteAsync(skill.Slug, skill.Version, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            skills.ArchiveAsync(skill.Slug, skill.Version, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            skills.RestoreAsync(skill.Slug, skill.Version, Token)
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Skills_LifecycleAuditFailure_RollsBackDeletionOrArchive(bool published)
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var skills = scope.GetRequiredService<ISkills>();
        var skill = await skills.CreateAsync(Token);
        skill = await skills.SaveDraftAsync(
            skill.Slug,
            new(Complete("Keep source"), skill.Version),
            Token
        );
        if (published)
            skill = await skills.PublishAsync(skill.Slug, skill.Version, Token);

        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var setup = new NpgsqlCommand(
            """
            CREATE FUNCTION growth.reject_lifecycle() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'fixture audit failure'; END $$;
            CREATE TRIGGER reject_lifecycle BEFORE INSERT ON growth.history FOR EACH ROW EXECUTE FUNCTION growth.reject_lifecycle();
            """,
            connection
        );
        await setup.ExecuteNonQueryAsync(Token);
        try
        {
            await Assert.ThrowsAsync<DbUpdateException>(async () =>
            {
                if (published)
                    await skills.ArchiveAsync(skill.Slug, skill.Version, Token);
                else
                    await skills.DeleteAsync(skill.Slug, skill.Version, Token);
            });
            await using var verify = fixture.Services(owner, organization.Id);
            var retained = await verify.GetRequiredService<ISkills>().GetAsync(skill.Slug, Token);
            Assert.False(retained.IsArchived);
            Assert.Equal(published ? 3 : 2, retained.Version);
            Assert.Equal("Keep source", (retained.Draft ?? retained.Published!).Content.Name);
        }
        finally
        {
            await using var cleanup = new NpgsqlCommand(
                "DROP TRIGGER reject_lifecycle ON growth.history; DROP FUNCTION growth.reject_lifecycle();",
                connection
            );
            await cleanup.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Framework_CollectionSortingAndState_FiltersBeforePagingAndRejectsUnknownSort()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var skills = scope.GetRequiredService<ISkills>();
        foreach (var name in new[] { "Alpha", "Bravo", "Charlie" })
        {
            var skill = await skills.CreateAsync(Token);
            await skills.SaveDraftAsync(skill.Slug, new(Complete(name), skill.Version), Token);
        }

        var page = await skills.ListAsync(new(0, 1), null, "draft", null, Token, "name", true);
        Assert.Equal("Charlie", Assert.Single(page.Items).Name);
        Assert.Equal(3, page.TotalCount);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            skills.ListAsync(new(), null, null, null, Token, "invented")
        );
        var profiles = scope.GetRequiredService<ITargetProfiles>();
        foreach (var name in new[] { "Alpha role", "Bravo role" })
        {
            var profile = await profiles.CreateAsync(Token);
            await profiles.SaveDraftAsync(
                profile.Slug,
                new(new(name, "", []), profile.Version),
                Token
            );
        }

        Assert.Empty((await profiles.ListAsync(new(), null, Token, "published")).Items);
        Assert.Equal(
            "Bravo role",
            Assert
                .Single(
                    (await profiles.ListAsync(new(0, 1), null, Token, "draft", "name", true)).Items
                )
                .Name
        );
    }

    [Fact]
    public async Task TargetProfiles_MaximumRequirements_ResolvesLabelsWithBoundedReads()
    {
        var subject = "growth-labels-" + Guid.NewGuid();
        var owner = (await fixture.Account(subject)).Id;
        OrganizationSummary organization;
        await using (var global = fixture.Services(owner, null))
            organization = await global
                .GetRequiredService<IOrganizationAccess>()
                .CreateAsync("Growth profile labels", Token);

        await using var scope = fixture.Services(owner, organization.Id);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(GrowthPermissions.MaintainFramework, true, 0), Token);
        var skills = scope.GetRequiredService<ISkills>();
        var profiles = scope.GetRequiredService<ITargetProfiles>();
        var expected = new List<(string Slug, string Name, string Label)>();
        for (var index = 0; index < 500; index++)
        {
            var name = $"Pinned skill {index:000}";
            var label = $"Pinned level {index:000}";
            var skill = await skills.CreateAsync(Token);
            skill = await skills.SaveDraftAsync(
                skill.Slug,
                new(
                    new(name, "", [new("applied", label, "", [new("work", "Apply it.", null)])]),
                    skill.Version
                ),
                Token
            );
            skill = await skills.PublishAsync(skill.Slug, skill.Version, Token);
            expected.Add((skill.Slug, name, label));
        }

        async Task<TargetProfileDetail> PublishAsync(string name, int count)
        {
            var profile = await profiles.CreateAsync(Token);
            profile = await profiles.SaveDraftAsync(
                profile.Slug,
                new(
                    new(
                        name,
                        "",
                        expected
                            .Take(count)
                            .Select(x => new ProfileRequirement(x.Slug, 1, "applied"))
                            .ToArray()
                    ),
                    profile.Version
                ),
                Token
            );
            return await profiles.PublishAsync(profile.Slug, profile.Version, Token);
        }

        var large = await PublishAsync("Maximum profile", 500);
        var small = await PublishAsync("Single requirement profile", 1);

        var reads = new FrameworkCommandReads();
        await using var observed = fixture.Services(
            owner,
            organization.Id,
            configureServices: services =>
                services.AddDbContext<GrowthDbContext>(options => options.AddInterceptors(reads))
        );
        var measured = observed.GetRequiredService<ITargetProfiles>();
        await measured.GetAsync(small.Slug, Token);
        var single = reads.Count;
        reads.Clear();
        await measured.GetAsync(large.Slug, Token);
        Assert.Equal(single, reads.Count);
        Assert.InRange(reads.Count, 1, 8);
        var labelRead = Assert.Single(reads.From("growth.skill_levels"));
        Assert.Single(reads.From("growth.skill_revisions"));
        Assert.Empty(reads.From("growth.skill_points"));
        Assert.DoesNotContain("SourceText", labelRead.Fields);
        reads.Clear();
        await measured.GetRevisionAsync(large.Slug, 1, Token);
        Assert.Single(reads.From("growth.skill_levels"));

        var growth = $"/api/organizations/{organization.Slug}/growth/target-profiles/{large.Slug}";
        using var client = fixture.Client(subject);
        // Responses use camelCase; retained audit snapshots keep the contract's PascalCase names.
        static string? Read(JsonElement item, string name) =>
            item.EnumerateObject()
                .Single(property => property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                .Value.GetString();

        void AssertLabels(JsonElement requirements)
        {
            Assert.Equal(500, requirements.GetArrayLength());
            foreach (var (item, (slug, name, label)) in requirements.EnumerateArray().Zip(expected))
            {
                Assert.Equal(slug, Read(item, "skillSlug"));
                Assert.Equal(name, Read(item, "skillName"));
                Assert.Equal(label, Read(item, "levelLabel"));
            }
        }

        var detail = await client.GetFromJsonAsync<JsonElement>(growth, Token);
        AssertLabels(detail.GetProperty("published").GetProperty("requirements"));
        var revision = await client.GetFromJsonAsync<JsonElement>($"{growth}/revisions/1", Token);
        AssertLabels(revision.GetProperty("requirements"));
        var published = Assert.Single(
            (await profiles.HistoryAsync(large.Slug, new(0, 100), Token)).Items,
            x => x.Action == "target-profile.published"
        );
        var entry = await client.GetFromJsonAsync<JsonElement>(
            $"{growth}/history/{published.Id}",
            Token
        );
        AssertLabels(
            entry.GetProperty("details").GetProperty("Snapshot").GetProperty("Requirements")
        );
    }

    private async Task<(Guid Owner, OrganizationSummary Organization)> OrganizationAsync(
        bool maintain = true
    )
    {
        var owner = (await fixture.Account("growth-" + Guid.NewGuid())).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Growth framework", Token);
        if (maintain)
        {
            await using var scope = fixture.Services(owner, organization.Id);
            await scope
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(owner, new(GrowthPermissions.MaintainFramework, true, 0), Token);
        }

        return (owner, organization);
    }

    private sealed record Session(string CsrfToken);
}

using System.Net;
using System.Net.Http.Json;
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
            Source,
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
        Assert.Equal(Source, skill.Published!.Content.SourceText);
        var profile = await profiles.CreateAsync(Token);
        var profileContent = new TargetProfileDraft(
            "Backend Engineer/Senior",
            "Career expectations",
            "Exact profile source",
            [new(skill.Slug, 1, "advanced")]
        );
        profile = await profiles.SaveDraftAsync(
            profile.Slug,
            new(profileContent, profile.Version),
            Token
        );
        profile = await profiles.PublishAsync(profile.Slug, profile.Version, Token);
        var tag = await tags.CreateAsync(new(".NET", "Technology"), Token);
        skill = await skills.SetTagsAsync(skill.Slug, new([tag.Id], skill.Version), Token);
        await tags.SaveAsync(tag.Id, new("Dotnet", "Platform", tag.Version), Token);
        skill = await skills.ReviseAsync(skill.Slug, skill.Version, Token);
        skill = await skills.SaveDraftAsync(
            skill.Slug,
            new(Complete("Revised .NET") with { SourceText = "New source" }, skill.Version),
            Token
        );
        skill = await skills.PublishAsync(skill.Slug, skill.Version, Token);
        Assert.Equal(2, skill.Published!.Number);
        Assert.Equal(
            Source,
            (await skills.GetRevisionAsync(skill.Slug, 1, Token)).Content.SourceText
        );
        var requirement = Assert.Single(
            (await profiles.GetAsync(profile.Slug, Token)).Published!.Content.Requirements
        );
        Assert.Equal(1, requirement.Revision);
        Assert.Equal("advanced", requirement.LevelKey);
        var nextProfile = await profiles.ReviseAsync(profile.Slug, profile.Version, Token);
        Assert.Equal(1, Assert.Single(nextProfile.Draft!.Content.Requirements).Revision);
        var history = await skills.HistoryAsync(skill.Slug, new(0, 100), Token);
        Assert.Equal(7, history.TotalCount);
        Assert.Contains(
            history.Items,
            x =>
                x.Action == "skill.published"
                && x.Details.GetProperty("Snapshot")
                    .GetProperty("Content")
                    .GetProperty("SourceText")
                    .GetString() == Source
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
        var content = new TargetProfileDraft("Backend", "", "", [new(skill.Slug, 1, "advanced")]);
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
                new(new("Foreign", "", "", [new(skill.Slug, 1, "basic")]), ownProfile.Version),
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
            new(new("Senior", "", "", [new(skill.Slug, 1, "advanced")]), profile.Version),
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
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync(path, null, Token)).StatusCode
        );
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        var response = await client.PostAsync(path, null, Token);
        response.EnsureSuccessStatusCode();
        var skill = (await response.Content.ReadFromJsonAsync<SkillDetail>(Token))!;
        Assert.NotNull(skill.Draft);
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

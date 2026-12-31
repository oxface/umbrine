using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed partial class GrowthRoadmapTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Roadmap_SkillRevisionOptions_RequiresSelfAndExcludesDraftsAndOtherTenants()
    {
        var (owner, organization) = await OrganizationAsync();
        await PersonAsync(owner, organization.Id, owner);
        var (skill, _) = await FrameworkAsync(owner, organization.Id);
        await using var scope = fixture.Services(owner, organization.Id);
        var skills = scope.GetRequiredService<ISkills>();
        skill = await skills.ReviseAsync(skill.Slug, skill.Version, Token);
        skill = await skills.PublishAsync(skill.Slug, skill.Version, Token);
        skill = await skills.ReviseAsync(skill.Slug, skill.Version, Token);
        var definitions = scope.GetRequiredService<IMyRoadmapFramework>();
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            definitions.SkillRevisionsAsync(skill.Slug, Token)
        );

        await GrantAsync(owner, organization.Id, owner, GrowthPermissions.ManageOwnRoadmap);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(GrowthPermissions.MaintainFramework, false, 1), Token);
        Assert.Equal([2, 1], await definitions.SkillRevisionsAsync(skill.Slug, Token));

        var (otherOwner, otherOrganization) = await OrganizationAsync();
        var (foreign, _) = await FrameworkAsync(otherOwner, otherOrganization.Id);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            definitions.SkillRevisionsAsync(foreign.Slug, Token)
        );
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(GrowthPermissions.ManageOwnRoadmap, false, 1), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            definitions.SkillRevisionsAsync(skill.Slug, Token)
        );
    }

    [Fact]
    public async Task Roadmap_AdmissionAndPublishedContext_RequiresOwnPermissionAndTrustedLinkWithoutCatalogueGrants()
    {
        var (owner, organization) = await OrganizationAsync();
        await using var scope = fixture.Services(owner, organization.Id);
        var roadmap = scope.GetRequiredService<IMyRoadmap>();
        await Assert.ThrowsAsync<AccessDeniedException>(() => roadmap.GetAsync(Token));
        await GrantAsync(owner, organization.Id, owner, GrowthPermissions.ManageOwnRoadmap);
        Assert.Equal(
            "growth.roadmap.person-link-required",
            (
                await Assert.ThrowsAsync<GrowthValidationException>(() => roadmap.GetAsync(Token))
            ).Code
        );
        var person = await PersonAsync(owner, organization.Id, owner);
        var workspace = await roadmap.GetAsync(Token);
        Assert.Equal(person.Slug, workspace.PersonSlug);
        Assert.Null(workspace.Roadmap);
        var record = await roadmap.CreateAsync(Token);
        Assert.Empty(record.Content.Baselines);
        await Assert.ThrowsAsync<GrowthConflictException>(() => roadmap.CreateAsync(Token));
        Assert.Equal(record.Id, (await roadmap.GetAsync(Token)).Roadmap!.Id);
        var (skill, profile) = await FrameworkAsync(owner, organization.Id);
        skill = await scope
            .GetRequiredService<ISkills>()
            .ReviseAsync(skill.Slug, skill.Version, Token);
        skill = await scope
            .GetRequiredService<ISkills>()
            .SaveDraftAsync(
                skill.Slug,
                new(
                    skill.Draft!.Content with
                    {
                        Description = "Unpublished expectations",
                    },
                    skill.Version
                ),
                Token
            );
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(GrowthPermissions.MaintainFramework, false, 1), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            scope.GetRequiredService<ISkills>().GetAsync(skill.Slug, Token)
        );
        var definitions = scope.GetRequiredService<IMyRoadmapFramework>();
        Assert.Equal(
            skill.Slug,
            Assert.Single((await definitions.SkillsAsync(new(), ".NET", Token)).Items).Slug
        );
        Assert.Equal(
            profile.Slug,
            Assert.Single((await definitions.ProfilesAsync(new(), "Backend", Token)).Items).Slug
        );
        Assert.Equal(
            "Original expectations",
            (await definitions.SkillAsync(skill.Slug, 1, Token)).Content.Description
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            definitions.SkillAsync(skill.Slug, 2, Token)
        );
        Assert.Equal(
            new ProfileRequirementDetail(skill.Slug, 1, "basic", ".NET platform", "Basic"),
            Assert.Single((await definitions.ProfileAsync(profile.Slug, 1, Token)).Requirements)
        );
    }

    [Fact]
    public async Task FrameworkDefinitionReads_StoredSourceText_OmittedFromResponsesAndPreservedAcrossRevisions()
    {
        const string SkillSource = "Imported skill spreadsheet row";
        const string ProfileSource = "Imported job description";
        var subject = "roadmap-source-" + Guid.NewGuid();
        var owner = (await fixture.Account(subject)).Id;
        OrganizationSummary organization;
        await using (var global = fixture.Services(owner, null))
            organization = await global
                .GetRequiredService<IOrganizationAccess>()
                .CreateAsync("Growth source provenance", Token);

        await GrantAsync(owner, organization.Id, owner, PersonnelPermissions.Manage);
        await GrantAsync(owner, organization.Id, owner, PersonnelPermissions.LinkAccounts);
        await GrantAsync(owner, organization.Id, owner, GrowthPermissions.ManageOwnRoadmap);
        await PersonAsync(owner, organization.Id, owner);
        var (skill, profile) = await FrameworkAsync(owner, organization.Id);
        await FrameworkSourceProvenance.SetSkillSourceAsync(
            fixture,
            organization.Id,
            skill.Id,
            1,
            SkillSource
        );
        await FrameworkSourceProvenance.SetProfileSourceAsync(
            fixture,
            organization.Id,
            profile.Id,
            1,
            ProfileSource
        );

        var growth = $"/api/organizations/{organization.Slug}/growth";
        using var client = fixture.Client(subject);
        async Task AssertOmittedAsync(string route)
        {
            var response = await client.GetAsync(route, Token);
            response.EnsureSuccessStatusCode();
            FrameworkSourceProvenance.AssertNoSourceText(
                await response.Content.ReadAsStringAsync(Token),
                route
            );
        }

        await AssertOmittedAsync($"{growth}/me/roadmap/framework/skills/{skill.Slug}/revisions/1");
        await AssertOmittedAsync(
            $"{growth}/me/roadmap/framework/target-profiles/{profile.Slug}/revisions/1"
        );
        await AssertOmittedAsync($"{growth}/skills/{skill.Slug}/revisions/1");
        await AssertOmittedAsync($"{growth}/target-profiles/{profile.Slug}/revisions/1");

        await using var scope = fixture.Services(owner, organization.Id);
        var skills = scope.GetRequiredService<ISkills>();
        var profiles = scope.GetRequiredService<ITargetProfiles>();
        skill = await skills.ReviseAsync(skill.Slug, skill.Version, Token);
        profile = await profiles.ReviseAsync(profile.Slug, profile.Version, Token);
        skill = await skills.SaveDraftAsync(
            skill.Slug,
            new(skill.Draft!.Content with { Description = "Edited skill" }, skill.Version),
            Token
        );
        profile = await profiles.SaveDraftAsync(
            profile.Slug,
            new(profile.Draft!.Content with { Description = "Edited profile" }, profile.Version),
            Token
        );
        await AssertOmittedAsync($"{growth}/skills/{skill.Slug}");
        await AssertOmittedAsync($"{growth}/target-profiles/{profile.Slug}");
        Assert.Equal(
            SkillSource,
            await FrameworkSourceProvenance.SkillSourceAsync(fixture, organization.Id, skill.Id, 2)
        );
        Assert.Equal(
            ProfileSource,
            await FrameworkSourceProvenance.ProfileSourceAsync(
                fixture,
                organization.Id,
                profile.Id,
                2
            )
        );

        skill = await skills.PublishAsync(skill.Slug, skill.Version, Token);
        profile = await profiles.PublishAsync(profile.Slug, profile.Version, Token);
        Assert.Equal("Edited skill", skill.Published!.Content.Description);
        Assert.Equal("Edited profile", profile.Published!.Content.Description);
        foreach (var number in new[] { 1, 2 })
        {
            Assert.Equal(
                SkillSource,
                await FrameworkSourceProvenance.SkillSourceAsync(
                    fixture,
                    organization.Id,
                    skill.Id,
                    number
                )
            );
            Assert.Equal(
                ProfileSource,
                await FrameworkSourceProvenance.ProfileSourceAsync(
                    fixture,
                    organization.Id,
                    profile.Id,
                    number
                )
            );
        }

        await AssertOmittedAsync($"{growth}/skills/{skill.Slug}");
        await AssertOmittedAsync($"{growth}/target-profiles/{profile.Slug}");
        await AssertOmittedAsync($"{growth}/me/roadmap/framework/skills/{skill.Slug}/revisions/2");
        foreach (var entry in (await skills.HistoryAsync(skill.Slug, new(0, 100), Token)).Items)
            await AssertOmittedAsync($"{growth}/skills/{skill.Slug}/history/{entry.Id}");
        foreach (var entry in (await profiles.HistoryAsync(profile.Slug, new(0, 100), Token)).Items)
            await AssertOmittedAsync($"{growth}/target-profiles/{profile.Slug}/history/{entry.Id}");
    }

    [Fact]
    public async Task Roadmap_PlanningNotesAndSelfCompletion_RetainsPinnedContextAndUnconfirmedSnapshots()
    {
        var (owner, organization) = await OrganizationAsync();
        await PersonAsync(owner, organization.Id, owner);
        await GrantAsync(owner, organization.Id, owner, GrowthPermissions.ManageOwnRoadmap);
        var (skill, profile) = await FrameworkAsync(owner, organization.Id);
        await using var scope = fixture.Services(owner, organization.Id);
        var service = scope.GetRequiredService<IMyRoadmap>();
        var roadmap = await service.CreateAsync(Token);
        roadmap = await service.SaveAsync(
            roadmap.Id,
            new(
                new(
                    new(profile.Slug, 1),
                    new(2026, 1, 1),
                    new(2026, 12, 31),
                    null,
                    "  My plan\r\n",
                    [
                        new(
                            skill.Slug,
                            1,
                            "basic",
                            new(2026, 1, 2),
                            "Previous company PPR",
                            "Point findings were not recorded."
                        ),
                    ]
                ),
                roadmap.Version
            ),
            Token
        );
        var objective = await service.CreateObjectiveAsync(
            (await service.GetAsync(Token)).Roadmap!.Id,
            Token
        );
        var original = Objective(skill.Slug);
        objective = await service.SaveObjectiveAsync(
            objective.Slug,
            new(original, objective.Version),
            Token
        );
        objective = await service.StartObjectiveAsync(objective.Slug, objective.Version, Token);
        Assert.Equal(RoadmapObjectiveState.InProgress, objective.State);
        // Independent roadmap editing does not stale an objective's version.
        roadmap = await service.SaveAsync(
            roadmap.Id,
            new(roadmap.Content with { NextReviewOn = new(2027, 1, 15) }, roadmap.Version),
            Token
        );
        objective = await service.CompleteObjectiveAsync(
            objective.Slug,
            new(
                "I practiced the rollback; no independent assessor has confirmed it.",
                objective.Version
            ),
            Token
        );
        Assert.Equal(RoadmapObjectiveState.SelfCompleted, objective.State);
        Assert.NotNull(objective.CompletedAt);
        Assert.Equal(original.Progress[0].Notes, objective.Content.Progress[0].Notes);
        Assert.Equal(original.Requirements[0], Assert.Single(objective.Content.Requirements));
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            service.SaveObjectiveAsync(
                objective.Slug,
                new(original with { Title = "Rewrite completed work" }, objective.Version),
                Token
            )
        );
        var completedVersion = objective.Version;
        objective = await service.ReopenObjectiveAsync(objective.Slug, objective.Version, Token);
        objective = await service.SaveObjectiveAsync(
            objective.Slug,
            new(
                original with
                {
                    Progress = [new("first", new(2026, 2, 1), "Corrected notes", [])],
                },
                objective.Version
            ),
            Token
        );
        var history = await service.ObjectiveHistoryAsync(objective.Slug, new(0, 100), Token);
        var completed = await service.ObjectiveHistoryEntryAsync(
            objective.Slug,
            Assert.Single(history.Items, x => x.Action == "roadmap-objective.self-completed").Id,
            Token
        );
        Assert.Equal(completedVersion, completed.Details.GetProperty("Version").GetInt64());
        Assert.Equal(
            "  Rollback notes\r\nKeep original proof wording.  ",
            completed
                .Details.GetProperty("Snapshot")
                .GetProperty("Content")
                .GetProperty("Progress")[0]
                .GetProperty("Notes")
                .GetString()
        );
        Assert.Equal(RoadmapObjectiveState.InProgress, objective.State);
        Assert.Null(objective.CompletedAt);
        var skills = scope.GetRequiredService<ISkills>();
        skill = await skills.ReviseAsync(skill.Slug, skill.Version, Token);
        skill = await skills.SaveDraftAsync(
            skill.Slug,
            new(skill.Draft!.Content with { Name = "Changed expectations" }, skill.Version),
            Token
        );
        await skills.PublishAsync(skill.Slug, skill.Version, Token);
        var loaded = (await service.GetAsync(Token)).Roadmap!;
        Assert.Equal(1, loaded.Content.TargetProfile!.Revision);
        Assert.Equal(1, Assert.Single(loaded.Content.Baselines).Revision);
        Assert.Equal(1, Assert.Single(objective.Content.Requirements).Revision);
        Assert.Equal("  My plan\r\n", loaded.Content.Notes);
        Assert.Single(
            (
                await service.ObjectivesAsync(
                    null,
                    new(),
                    skill.Slug,
                    RoadmapObjectiveState.InProgress,
                    Token
                )
            ).Items
        );
        Assert.Empty(
            (await service.ObjectivesAsync(null, new(), "other-skill", null, Token)).Items
        );
        Assert.Equal(3, (await service.HistoryAsync(null, new(), Token)).TotalCount);
    }

    [Fact]
    public async Task Roadmap_StaleInvalidAndTerminalActions_RejectWithoutReplacingSavedWork()
    {
        var (owner, organization) = await OrganizationAsync();
        await PersonAsync(owner, organization.Id, owner);
        await GrantAsync(owner, organization.Id, owner, GrowthPermissions.ManageOwnRoadmap);
        var (skill, _) = await FrameworkAsync(owner, organization.Id);
        await using var scope = fixture.Services(owner, organization.Id);
        var service = scope.GetRequiredService<IMyRoadmap>();
        var roadmap = await service.CreateAsync(Token);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            service.SaveAsync(
                roadmap.Id,
                new(
                    roadmap.Content with
                    {
                        StartsOn = new(2026, 12, 1),
                        EndsOn = new(2026, 1, 1),
                    },
                    roadmap.Version
                ),
                Token
            )
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            service.SaveAsync(
                roadmap.Id,
                new(roadmap.Content with { TargetProfile = new("missing", 1) }, roadmap.Version),
                Token
            )
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            service.SaveAsync(
                roadmap.Id,
                new(
                    roadmap.Content with
                    {
                        Baselines =
                        [
                            new(skill.Slug, 1, "basic", new(2099, 1, 1), "Future assessment", ""),
                        ],
                    },
                    roadmap.Version
                ),
                Token
            )
        );
        var objective = await service.CreateObjectiveAsync(
            (await service.GetAsync(Token)).Roadmap!.Id,
            Token
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            service.CompleteObjectiveAsync(objective.Slug, new("", objective.Version), Token)
        );
        var content = Objective(skill.Slug);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            service.SaveObjectiveAsync(
                objective.Slug,
                new(
                    content with
                    {
                        Requirements = [new(skill.Slug, 1, "basic", "missing-point")],
                    },
                    objective.Version
                ),
                Token
            )
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            service.SaveObjectiveAsync(
                objective.Slug,
                new(
                    content with
                    {
                        Progress =
                        [
                            new(
                                "x",
                                new(2026, 1, 1),
                                "",
                                [new("unsafe", "javascript:alert(1)", "")]
                            ),
                        ],
                    },
                    objective.Version
                ),
                Token
            )
        );
        var stale = objective.Version;
        objective = await service.SaveObjectiveAsync(
            objective.Slug,
            new(content, objective.Version),
            Token
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            service.StartObjectiveAsync(objective.Slug, stale, Token)
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            service.ReopenObjectiveAsync(objective.Slug, objective.Version, Token)
        );
        objective = await service.CancelObjectiveAsync(
            objective.Slug,
            new("No longer relevant", objective.Version),
            Token
        );
        Assert.Equal(RoadmapObjectiveState.Cancelled, objective.State);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            service.CompleteObjectiveAsync(objective.Slug, new("Done", objective.Version), Token)
        );
        Assert.Equal(1, (await service.HistoryAsync(null, new(), Token)).TotalCount);
        Assert.Equal(
            3,
            (await service.ObjectiveHistoryAsync(objective.Slug, new(), Token)).TotalCount
        );
        await using var fresh = fixture.Services(owner, organization.Id);
        Assert.Equal(
            "No longer relevant",
            (
                await fresh
                    .GetRequiredService<IMyRoadmap>()
                    .GetObjectiveAsync(objective.Slug, Token)
            ).CancellationReason
        );
    }

    [Fact]
    public async Task Roadmap_OtherOwnersAndChangedPersonnelLink_EnforcesCurrentPersonOwnershipAndLiveRevocation()
    {
        var (owner, organization) = await OrganizationAsync();
        var other = await MemberAsync(owner, organization.Id);
        var person = await PersonAsync(owner, organization.Id, owner);
        var otherPerson = await PersonAsync(owner, organization.Id, other);
        await GrantAsync(owner, organization.Id, owner, GrowthPermissions.ManageOwnRoadmap);
        await GrantAsync(owner, organization.Id, other, GrowthPermissions.ManageOwnRoadmap);
        await using var scope = fixture.Services(owner, organization.Id);
        var service = scope.GetRequiredService<IMyRoadmap>();
        var roadmap = await service.CreateAsync(Token);
        var objective = await service.CreateObjectiveAsync(
            (await service.GetAsync(Token)).Roadmap!.Id,
            Token
        );
        await using (var outsider = fixture.Services(other, organization.Id))
        {
            var ownService = outsider.GetRequiredService<IMyRoadmap>();
            await ownService.CreateAsync(Token);
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                ownService.GetObjectiveAsync(objective.Slug, Token)
            );
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                ownService.ObjectiveHistoryAsync(objective.Slug, new(), Token)
            );
        }

        var people = scope.GetRequiredService<IPeople>();
        await people.UnlinkAccountAsync(
            otherPerson.Slug,
            new("Relink the intended person", otherPerson.Version),
            Token
        );
        person = await people.UnlinkAccountAsync(
            person.Slug,
            new("Transfer trusted link", person.Version),
            Token
        );
        await people.LinkAccountAsync(person.Slug, new(other, person.Version), Token);
        await Assert.ThrowsAsync<GrowthValidationException>(() => service.GetAsync(Token));
        await using var replacement = fixture.Services(other, organization.Id);
        var replacementService = replacement.GetRequiredService<IMyRoadmap>();
        Assert.Equal(roadmap.Id, (await replacementService.GetAsync(Token)).Roadmap!.Id);
        Assert.Equal(
            objective.Slug,
            (await replacementService.GetObjectiveAsync(objective.Slug, Token)).Slug
        );
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(other, new(GrowthPermissions.ManageOwnRoadmap, false, 1), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() => replacementService.GetAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            replacement.GetRequiredService<IMyRoadmapFramework>().SkillsAsync(new(), null, Token)
        );
    }

    [Fact]
    public async Task Roadmap_AuditFailure_RollsBackContentAndVersion()
    {
        var (owner, organization) = await OrganizationAsync();
        await PersonAsync(owner, organization.Id, owner);
        await GrantAsync(owner, organization.Id, owner, GrowthPermissions.ManageOwnRoadmap);
        await using var scope = fixture.Services(owner, organization.Id);
        var service = scope.GetRequiredService<IMyRoadmap>();
        await service.CreateAsync(Token);
        var objective = await service.CreateObjectiveAsync(
            (await service.GetAsync(Token)).Roadmap!.Id,
            Token
        );
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var trigger = new NpgsqlCommand(
            """
            CREATE FUNCTION growth.reject_roadmap_history() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN RAISE EXCEPTION 'fixture history failure'; END; $$;
            CREATE TRIGGER reject_roadmap_history BEFORE INSERT ON growth.history FOR EACH ROW EXECUTE FUNCTION growth.reject_roadmap_history();
            """,
            connection
        );
        await trigger.ExecuteNonQueryAsync(Token);
        try
        {
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                service.SaveObjectiveAsync(
                    objective.Slug,
                    new(objective.Content with { Title = "Must roll back" }, objective.Version),
                    Token
                )
            );
            await using var fresh = fixture.Services(owner, organization.Id);
            var unchanged = await fresh
                .GetRequiredService<IMyRoadmap>()
                .GetObjectiveAsync(objective.Slug, Token);
            Assert.Equal(objective.Version, unchanged.Version);
            Assert.Equal("", unchanged.Content.Title);
        }
        finally
        {
            await using var cleanup = new NpgsqlCommand(
                "DROP TRIGGER reject_roadmap_history ON growth.history; DROP FUNCTION growth.reject_roadmap_history();",
                connection
            );
            await cleanup.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Roadmap_HttpWritesAndPrivateReads_RequiresCsrfAndRefusesForeignObjectives()
    {
        var subject = "roadmap-http-" + Guid.NewGuid();
        var owner = (await fixture.Account(subject)).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Roadmap HTTP", Token);
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
                GrowthPermissions.ManageOwnRoadmap,
            }
        )
            await GrantAsync(owner, organization.Id, owner, permission);
        await PersonAsync(owner, organization.Id, owner);
        using var client = fixture.Client(subject);
        var path = $"/api/organizations/{organization.Slug}/growth/me/roadmap";
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync(path, null, Token)).StatusCode
        );
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        var created = await client.PostAsync(path, null, Token);
        created.EnsureSuccessStatusCode();
        var plan = (await created.Content.ReadFromJsonAsync<RoadmapDetail>(Token))!;
        var response = await client.PostAsync(
            $"/api/organizations/{organization.Slug}/growth/me/roadmaps/{plan.Id}/objectives",
            null,
            Token
        );
        response.EnsureSuccessStatusCode();
        var objective = (await response.Content.ReadFromJsonAsync<RoadmapObjectiveDetail>(Token))!;
        Assert.Equal(RoadmapObjectiveState.Planned, objective.State);
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (await client.GetAsync(path + "/objectives?pageSize=101", Token)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            (await client.GetAsync(path + "/objectives?state=unknown", Token)).StatusCode
        );
        var (other, foreign) = await OrganizationAsync();
        await PersonAsync(other, foreign.Id, other);
        await GrantAsync(other, foreign.Id, other, GrowthPermissions.ManageOwnRoadmap);
        await using var foreignScope = fixture.Services(other, foreign.Id);
        await foreignScope.GetRequiredService<IMyRoadmap>().CreateAsync(Token);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            foreignScope.GetRequiredService<IMyRoadmap>().GetObjectiveAsync(objective.Slug, Token)
        );
    }

    [Fact]
    public async Task Roadmap_ArchivedSkill_RemovesDiscoveryButPreservesPinnedPlanningContext()
    {
        var (owner, organization) = await OrganizationAsync();
        await PersonAsync(owner, organization.Id, owner);
        await GrantAsync(owner, organization.Id, owner, GrowthPermissions.ManageOwnRoadmap);
        var (skill, _) = await FrameworkAsync(owner, organization.Id);
        await using var scope = fixture.Services(owner, organization.Id);
        var roadmap = scope.GetRequiredService<IMyRoadmap>();
        var plan = await roadmap.CreateAsync(Token);
        plan = await roadmap.SaveAsync(
            plan.Id,
            new(
                plan.Content with
                {
                    Baselines =
                    [
                        new(
                            skill.Slug,
                            1,
                            "basic",
                            new(2023, 4, 27),
                            "Previous assessment",
                            "Unconfirmed"
                        ),
                    ],
                },
                plan.Version
            ),
            Token
        );
        await scope.GetRequiredService<ISkills>().ArchiveAsync(skill.Slug, skill.Version, Token);
        var definitions = scope.GetRequiredService<IMyRoadmapFramework>();
        Assert.Empty((await definitions.SkillsAsync(new(), null, Token)).Items);
        Assert.Equal(
            ".NET platform",
            (await definitions.SkillAsync(skill.Slug, 1, Token)).Content.Name
        );
        plan = await roadmap.SaveAsync(
            plan.Id,
            new(plan.Content with { Notes = "Continue against the retained rubric" }, plan.Version),
            Token
        );
        Assert.Equal(skill.Slug, Assert.Single(plan.Content.Baselines).SkillSlug);
    }

    [Fact]
    public async Task Roadmap_CloseAndStartAnother_RetainsHistoryAndRejectsLateWrites()
    {
        var (owner, organization) = await OrganizationAsync();
        await PersonAsync(owner, organization.Id, owner);
        await GrantAsync(owner, organization.Id, owner, GrowthPermissions.ManageOwnRoadmap);
        await using var scope = fixture.Services(owner, organization.Id);
        var service = scope.GetRequiredService<IMyRoadmap>();
        var first = await service.CreateAsync(Token);
        first = await service.SaveAsync(
            first.Id,
            new(first.Content with { Notes = "First plan" }, first.Version, "2026 development"),
            Token
        );
        var objective = await service.CreateObjectiveAsync(first.Id, Token);
        objective = await service.SaveObjectiveAsync(
            objective.Slug,
            new(
                objective.Content with
                {
                    Title = "Unfinished work",
                    Activities = "Keep this in its original plan",
                    Progress =
                    [
                        new(
                            "note",
                            new(2026, 11, 1),
                            "Exact retained notes",
                            [new("Proof", null, "Original evidence")]
                        ),
                    ],
                },
                objective.Version
            ),
            Token
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            service.CloseAsync(first.Id, first.Version - 1, Token)
        );
        var closed = await service.CloseAsync(first.Id, first.Version, Token);
        Assert.Equal(RoadmapState.Closed, closed.State);
        Assert.NotNull(closed.ClosedAt);
        Assert.Null((await service.GetAsync(Token)).Roadmap);
        Assert.Equal(first.Id, (await service.GetRoadmapAsync(first.Id, Token)).Roadmap!.Id);
        Assert.Single((await service.ObjectivesAsync(first.Id, new(), null, null, Token)).Items);

        var next = await service.CreateAsync(Token);
        Assert.NotEqual(first.Id, next.Id);
        Assert.Equal(next.Id, (await service.GetAsync(Token)).Roadmap!.Id);
        Assert.Empty((await service.ObjectivesAsync(null, new(), null, null, Token)).Items);
        var history = await service.ListAsync(new(0, 1), Token);
        Assert.Equal(2, history.TotalCount);
        Assert.Equal(next.Id, Assert.Single(history.Items).Id);
        Assert.Equal(first.Id, Assert.Single((await service.ListAsync(new(1, 1), Token)).Items).Id);
        Assert.Equal(
            "2026 development",
            (await service.GetRoadmapAsync(first.Id, Token)).Roadmap!.Title
        );
        Assert.Contains((await service.HistoryAsync(first.Id, new(), Token)).Items, x =>
            x.Action == "roadmap.closed"
        );

        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            service.SaveAsync(
                first.Id,
                new(first.Content with { Notes = "Late save" }, closed.Version),
                Token
            )
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            service.CreateObjectiveAsync(first.Id, Token)
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            service.SaveObjectiveAsync(
                objective.Slug,
                new(objective.Content with { Title = "Late objective save" }, objective.Version),
                Token
            )
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            service.StartObjectiveAsync(objective.Slug, objective.Version, Token)
        );
        Assert.Equal("", (await service.GetAsync(Token)).Roadmap!.Content.Notes);
        var retained = await service.GetObjectiveAsync(objective.Slug, Token);
        Assert.Equal(first.Id, retained.RoadmapId);
        Assert.Equal(
            "Original evidence",
            Assert.Single(Assert.Single(retained.Content.Progress).Evidence).SuppliedText
        );
        Assert.Equal(RoadmapObjectiveState.Planned, retained.State);

        var other = await MemberAsync(owner, organization.Id);
        await PersonAsync(owner, organization.Id, other);
        await GrantAsync(owner, organization.Id, other, GrowthPermissions.ManageOwnRoadmap);
        await using var outsider = fixture.Services(other, organization.Id);
        var denied = outsider.GetRequiredService<IMyRoadmap>();
        Assert.Empty((await denied.ListAsync(new(), Token)).Items);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            denied.GetRoadmapAsync(first.Id, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            denied.ObjectivesAsync(first.Id, new(), null, null, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            denied.HistoryAsync(first.Id, new(), Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            denied.CloseAsync(next.Id, next.Version, Token)
        );
    }

    [Fact]
    public async Task Roadmap_ConcurrentCreation_AllowsOnlyOneActivePerPerson()
    {
        var (owner, organization) = await OrganizationAsync();
        await PersonAsync(owner, organization.Id, owner);
        await GrantAsync(owner, organization.Id, owner, GrowthPermissions.ManageOwnRoadmap);
        async Task<RoadmapDetail?> CreateAsync()
        {
            await using var scope = fixture.Services(owner, organization.Id);
            try
            {
                return await scope.GetRequiredService<IMyRoadmap>().CreateAsync(Token);
            }
            catch (GrowthConflictException)
            {
                return null;
            }
        }

        var attempts = await Task.WhenAll(CreateAsync(), CreateAsync());
        Assert.Single(attempts, x => x is not null);
        await using var fresh = fixture.Services(owner, organization.Id);
        var service = fresh.GetRequiredService<IMyRoadmap>();
        Assert.Single((await service.ListAsync(new(), Token)).Items);
        Assert.NotNull((await service.GetAsync(Token)).Roadmap);
    }

    private static RoadmapObjectiveDraft Objective(string skillSlug) =>
        new(
            "Practice rollback",
            "Run and discuss a tested rollback",
            "A runbook and supplied verification notes",
            new(2026, 12, 1),
            [new(skillSlug, 1, "basic", "rollback")],
            [
                new(
                    "first",
                    new(2026, 2, 1),
                    "  Rollback notes\r\nKeep original proof wording.  ",
                    [new("Runbook", "https://example.test/rollback", "Exact supplied evidence")]
                ),
            ]
        );

    private async Task<(Guid Owner, OrganizationSummary Organization)> OrganizationAsync()
    {
        var owner = (await fixture.Account("roadmap-" + Guid.NewGuid())).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Growth roadmap", Token);
        await GrantAsync(owner, organization.Id, owner, PersonnelPermissions.Manage);
        await GrantAsync(owner, organization.Id, owner, PersonnelPermissions.LinkAccounts);
        return (owner, organization);
    }

    private async Task GrantAsync(Guid owner, Guid organization, Guid user, string permission)
    {
        await using var scope = fixture.Services(owner, organization);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        if (user == owner && await permissions.IsAllowedAsync(permission, Token))
            return;
        await permissions.ChangeAsync(user, new(permission, true, 0), Token);
    }

    private async Task<PersonDetail> PersonAsync(Guid owner, Guid organization, Guid user)
    {
        await using var scope = fixture.Services(owner, organization);
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Roadmap person", null), Token);
        person = await people.ApplyAsync(person.Slug, person.Version, Token);
        return await people.LinkAccountAsync(person.Slug, new(user, person.Version), Token);
    }

    private async Task<Guid> MemberAsync(Guid owner, Guid organization)
    {
        var user = (await fixture.Account("roadmap-member-" + Guid.NewGuid())).Id;
        var email = $"{Guid.NewGuid():N}@example.test";
        await using var admin = fixture.Services(owner, organization);
        var invite = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using var recipient = fixture.Services(user, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invite.Token, Token);
        return user;
    }

    private async Task<(SkillDetail Skill, TargetProfileDetail Profile)> FrameworkAsync(
        Guid owner,
        Guid organization
    )
    {
        await GrantAsync(owner, organization, owner, GrowthPermissions.MaintainFramework);
        await using var scope = fixture.Services(owner, organization);
        var skills = scope.GetRequiredService<ISkills>();
        var skill = await skills.CreateAsync(Token);
        skill = await skills.SaveDraftAsync(
            skill.Slug,
            new(
                new(
                    ".NET platform",
                    "Original expectations",
                    [
                        new(
                            "basic",
                            "Basic",
                            "Rollback safely",
                            [new("rollback", "Demonstrate a rollback", 1)]
                        ),
                    ]
                ),
                skill.Version
            ),
            Token
        );
        skill = await skills.PublishAsync(skill.Slug, skill.Version, Token);
        var profiles = scope.GetRequiredService<ITargetProfiles>();
        var profile = await profiles.CreateAsync(Token);
        profile = await profiles.SaveDraftAsync(
            profile.Slug,
            new(new("Backend Engineer", "", [new(skill.Slug, 1, "basic")]), profile.Version),
            Token
        );
        profile = await profiles.PublishAsync(profile.Slug, profile.Version, Token);
        return (skill, profile);
    }

    private sealed record Session(string CsrfToken);
}

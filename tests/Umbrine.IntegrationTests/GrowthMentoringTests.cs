using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class GrowthMentoringTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Assignments_PreparedBeforeRoadmap_KeepIndependentVersionsAndAttributedHistory()
    {
        var setup = await SetupAsync();
        await using var coordinator = fixture.Services(setup.Owner, setup.Organization.Id);
        var assignments = coordinator.GetRequiredService<IMentoringAssignments>();
        var initial = await assignments.GetAsync(setup.Subject.Slug, Token);
        Assert.Equal(0, initial.Version);
        var set = await assignments.ChangeAsync(
            setup.Subject.Slug,
            new(setup.Mentor, RoadmapParticipantKind.Mentor, true, 0),
            Token
        );
        set = await assignments.ChangeAsync(
            setup.Subject.Slug,
            new(setup.Reader, RoadmapParticipantKind.Reader, true, set.Version),
            Token
        );
        Assert.Equal(2, set.Version);
        Assert.Equal(
            2,
            (await coordinator.GetRequiredService<IMyRoadmapParticipants>().GetAsync(Token))
                .Participants
                .Count
        );
        Assert.Null((await coordinator.GetRequiredService<IMyRoadmap>().GetAsync(Token)).Roadmap);
        await GrantAsync(setup, setup.Mentor, GrowthPermissions.ViewAssignedRoadmaps);
        await using var mentor = fixture.Services(setup.Mentor, setup.Organization.Id);
        Assert.Null(
            (
                await mentor
                    .GetRequiredService<ISharedRoadmaps>()
                    .GetAsync(setup.Subject.Slug, Token)
            ).Roadmap
        );
        Assert.False(
            Assert
                .Single(
                    (
                        await mentor
                            .GetRequiredService<ISharedRoadmaps>()
                            .ListAsync(new(), null, Token)
                    ).Items
                )
                .HasRoadmap
        );

        var roadmap = await coordinator.GetRequiredService<IMyRoadmap>().CreateAsync(Token);
        var duplicate = await assignments.ChangeAsync(
            setup.Subject.Slug,
            new(setup.Mentor, RoadmapParticipantKind.Mentor, true, set.Version),
            Token
        );
        Assert.Equal(set.Version, duplicate.Version);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            assignments.ChangeAsync(
                setup.Subject.Slug,
                new(setup.Mentor, RoadmapParticipantKind.Mentor, false, 1),
                Token
            )
        );
        set = await assignments.ChangeAsync(
            setup.Subject.Slug,
            new(setup.Reader, RoadmapParticipantKind.Reader, false, set.Version),
            Token
        );
        Assert.Single(set.Participants);
        Assert.Equal(
            3,
            (await assignments.HistoryAsync(setup.Subject.Slug, new(), Token)).TotalCount
        );
        Assert.Equal(
            roadmap.Version,
            (await coordinator.GetRequiredService<IMyRoadmap>().GetAsync(Token)).Roadmap!.Version
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            assignments.ChangeAsync(
                setup.Subject.Slug,
                new(setup.Owner, RoadmapParticipantKind.Mentor, true, set.Version),
                Token
            )
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            assignments.ChangeAsync(
                setup.Subject.Slug,
                new(Guid.NewGuid(), RoadmapParticipantKind.Reader, true, set.Version),
                Token
            )
        );
        var candidates = await assignments.CandidatesAsync(setup.Subject.Slug, new(), "", Token);
        Assert.DoesNotContain(candidates.Items, x => x.UserId == setup.Owner);
        Assert.Equal(2, candidates.TotalCount);

        await using (var concurrent = fixture.Services(setup.Owner, setup.Organization.Id))
        {
            await concurrent
                .GetRequiredService<IMentoringAssignments>()
                .ChangeAsync(
                    setup.Subject.Slug,
                    new(setup.Reader, RoadmapParticipantKind.Reader, true, set.Version),
                    Token
                );
        }

        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            assignments.ChangeAsync(
                setup.Subject.Slug,
                new(setup.Mentor, RoadmapParticipantKind.Mentor, true, set.Version),
                Token
            )
        );

        var people = coordinator.GetRequiredService<IPeople>();
        var unlinked = await people.CreateAsync(new("Future employee", null), Token);
        unlinked = await people.ApplyAsync(unlinked.Slug, unlinked.Version, Token);
        await assignments.ChangeAsync(
            unlinked.Slug,
            new(setup.Mentor, RoadmapParticipantKind.Mentor, true, 0),
            Token
        );
        Assert.Null(
            (
                await mentor.GetRequiredService<ISharedRoadmaps>().GetAsync(unlinked.Slug, Token)
            ).Roadmap
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            assignments.ChangeAsync(
                unlinked.Slug,
                new(setup.Reader, (RoadmapParticipantKind)99, true, 1),
                Token
            )
        );
    }

    [Fact]
    public async Task SharedReads_RequireBothAssignmentAndReadGrant_KeepCoordinationAndOwnershipSeparate()
    {
        var setup = await SetupAsync();
        await using var coordinator = fixture.Services(setup.Owner, setup.Organization.Id);
        var assignments = coordinator.GetRequiredService<IMentoringAssignments>();
        await assignments.ChangeAsync(
            setup.Subject.Slug,
            new(setup.Mentor, RoadmapParticipantKind.Mentor, true, 0),
            Token
        );
        var own = coordinator.GetRequiredService<IMyRoadmap>();
        var plan = await own.CreateAsync(Token);
        plan = await own.SaveAsync(
            plan.Id,
            new(plan.Content with { Notes = "Saved employee plan" }, plan.Version),
            Token
        );
        var objective = await own.CreateObjectiveAsync(
            (await own.GetAsync(Token)).Roadmap!.Id,
            Token
        );
        objective = await own.SaveObjectiveAsync(
            objective.Slug,
            new(
                objective.Content with
                {
                    Title = "Private rollback notes",
                    Activities = "Practice",
                },
                objective.Version
            ),
            Token
        );
        await using var mentor = fixture.Services(setup.Mentor, setup.Organization.Id);
        var shared = mentor.GetRequiredService<ISharedRoadmaps>();
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            shared.GetAsync(setup.Subject.Slug, Token)
        );
        await GrantAsync(setup, setup.Mentor, GrowthPermissions.ViewAssignedRoadmaps);
        Assert.Equal(
            "Saved employee plan",
            (await shared.GetAsync(setup.Subject.Slug, Token)).Roadmap!.Content.Notes
        );
        Assert.Equal(
            1,
            (
                await shared.ObjectivesAsync(setup.Subject.Slug, null, new(), null, null, Token)
            ).TotalCount
        );
        Assert.Equal(
            objective.Content.Title,
            (await shared.GetObjectiveAsync(setup.Subject.Slug, objective.Slug, Token))
                .Content
                .Title
        );
        Assert.Equal(
            2,
            (await shared.HistoryAsync(setup.Subject.Slug, null, new(), Token)).TotalCount
        );
        Assert.Equal(
            2,
            (
                await shared.ObjectiveHistoryAsync(setup.Subject.Slug, objective.Slug, new(), Token)
            ).TotalCount
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            mentor.GetRequiredService<IMentoringAssignments>().GetAsync(setup.Subject.Slug, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            coordinator.GetRequiredService<ISharedRoadmaps>().GetAsync(setup.Subject.Slug, Token)
        );
        await GrantAsync(setup, setup.Reader, GrowthPermissions.ViewAssignedRoadmaps);
        await using var outsider = fixture.Services(setup.Reader, setup.Organization.Id);
        Assert.Empty(
            (
                await outsider.GetRequiredService<ISharedRoadmaps>().ListAsync(new(), null, Token)
            ).Items
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            outsider.GetRequiredService<ISharedRoadmaps>().GetAsync(setup.Subject.Slug, Token)
        );
        await GrantAsync(setup, setup.Mentor, GrowthPermissions.ManageOwnRoadmap);
        await mentor.GetRequiredService<IMyRoadmap>().CreateAsync(Token);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            mentor
                .GetRequiredService<IMyRoadmap>()
                .SaveObjectiveAsync(
                    objective.Slug,
                    new(objective.Content, objective.Version),
                    Token
                )
        );
    }

    [Fact]
    public async Task RoadmapHistory_EntryReads_ReadOneSnapshotBehindTheSameRoadmapAdmission()
    {
        var setup = await SetupAsync();
        await using var coordinator = fixture.Services(setup.Owner, setup.Organization.Id);
        var assignments = coordinator.GetRequiredService<IMentoringAssignments>();
        var set = await assignments.ChangeAsync(
            setup.Subject.Slug,
            new(setup.Mentor, RoadmapParticipantKind.Mentor, true, 0),
            Token
        );
        await GrantAsync(setup, setup.Mentor, GrowthPermissions.ViewAssignedRoadmaps);
        await GrantAsync(setup, setup.Reader, GrowthPermissions.ViewAssignedRoadmaps);
        var own = coordinator.GetRequiredService<IMyRoadmap>();
        var notes = new string('n', 16_000);
        var plan = await own.CreateAsync(Token);
        plan = await own.SaveAsync(
            plan.Id,
            new(plan.Content with { Notes = notes }, plan.Version),
            Token
        );
        var objective = await own.CreateObjectiveAsync(plan.Id, Token);
        objective = await own.SaveObjectiveAsync(
            objective.Slug,
            new(objective.Content with { Title = "Retained objective" }, objective.Version),
            Token
        );

        var reads = new AuditPayloadReads();
        await using var observedMentor = fixture.Services(
            setup.Mentor,
            setup.Organization.Id,
            configureServices: services =>
                services.AddDbContext<GrowthDbContext>(options => options.AddInterceptors(reads))
        );
        await using var observedOwner = fixture.Services(
            setup.Owner,
            setup.Organization.Id,
            configureServices: services =>
                services.AddDbContext<GrowthDbContext>(options => options.AddInterceptors(reads))
        );
        var shared = observedMentor.GetRequiredService<ISharedRoadmaps>();
        var roadmapHistory = await shared.HistoryAsync(setup.Subject.Slug, null, new(), Token);
        var objectiveHistory = await shared.ObjectiveHistoryAsync(
            setup.Subject.Slug,
            objective.Slug,
            new(),
            Token
        );
        var ownHistory = await observedOwner
            .GetRequiredService<IMyRoadmap>()
            .HistoryAsync(null, new(), Token);
        var ownObjectiveHistory = await observedOwner
            .GetRequiredService<IMyRoadmap>()
            .ObjectiveHistoryAsync(objective.Slug, new(), Token);
        var assignmentHistory = await observedOwner
            .GetRequiredService<IMentoringAssignments>()
            .HistoryAsync(setup.Subject.Slug, new(), Token);
        Assert.Equal(2, roadmapHistory.TotalCount);
        Assert.Equal(2, objectiveHistory.TotalCount);
        Assert.Equal(roadmapHistory.TotalCount, ownHistory.TotalCount);
        Assert.Equal(objectiveHistory.TotalCount, ownObjectiveHistory.TotalCount);
        Assert.Single(assignmentHistory.Items);
        Assert.Equal(0, reads.FullSnapshots);
        Assert.Equal(0, reads.SnapshotReferences);

        var saved = Assert.Single(roadmapHistory.Items, x => x.Action == "roadmap.plan-saved");
        var savedObjective = objectiveHistory.Items[0];
        var assignment = Assert.Single(assignmentHistory.Items);
        Assert.Equal(
            notes,
            (await shared.HistoryEntryAsync(setup.Subject.Slug, null, saved.Id, Token))
                .Details.GetProperty("Snapshot")
                .GetProperty("Content")
                .GetProperty("Notes")
                .GetString()
        );
        Assert.Equal(
            "Retained objective",
            (
                await shared.ObjectiveHistoryEntryAsync(
                    setup.Subject.Slug,
                    objective.Slug,
                    savedObjective.Id,
                    Token
                )
            )
                .Details.GetProperty("Snapshot")
                .GetProperty("Content")
                .GetProperty("Title")
                .GetString()
        );
        Assert.Equal(saved.Id, (await own.HistoryEntryAsync(plan.Id, saved.Id, Token)).Id);
        Assert.Equal(
            savedObjective.Id,
            (await own.ObjectiveHistoryEntryAsync(objective.Slug, savedObjective.Id, Token)).Id
        );
        Assert.Equal(
            "roadmap-participant.added",
            (await assignments.HistoryEntryAsync(setup.Subject.Slug, assignment.Id, Token)).Action
        );
        Assert.Equal(2, reads.FullSnapshots);

        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.HistoryEntryAsync(setup.Subject.Slug, null, savedObjective.Id, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.ObjectiveHistoryEntryAsync(setup.Subject.Slug, objective.Slug, saved.Id, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            own.HistoryEntryAsync(null, assignment.Id, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            assignments.HistoryEntryAsync(setup.Subject.Slug, saved.Id, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            assignments.HistoryEntryAsync(setup.MentorPerson.Slug, assignment.Id, Token)
        );

        await using (var outsider = fixture.Services(setup.Reader, setup.Organization.Id))
        {
            var outsiderShared = outsider.GetRequiredService<ISharedRoadmaps>();
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                outsiderShared.HistoryEntryAsync(setup.Subject.Slug, null, saved.Id, Token)
            );
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                outsiderShared.ObjectiveHistoryEntryAsync(
                    setup.Subject.Slug,
                    objective.Slug,
                    savedObjective.Id,
                    Token
                )
            );
            await Assert.ThrowsAsync<AccessDeniedException>(() =>
                outsider
                    .GetRequiredService<IMentoringAssignments>()
                    .HistoryEntryAsync(setup.Subject.Slug, assignment.Id, Token)
            );
        }

        var other = await SetupAsync();
        await using (var foreign = fixture.Services(other.Owner, other.Organization.Id))
        {
            var foreignOwn = foreign.GetRequiredService<IMyRoadmap>();
            await foreignOwn.CreateAsync(Token);
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                foreignOwn.HistoryEntryAsync(null, saved.Id, Token)
            );
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                foreign
                    .GetRequiredService<IMentoringAssignments>()
                    .HistoryEntryAsync(other.Subject.Slug, assignment.Id, Token)
            );
        }

        await assignments.ChangeAsync(
            setup.Subject.Slug,
            new(setup.Mentor, RoadmapParticipantKind.Mentor, false, set.Version),
            Token
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.HistoryEntryAsync(setup.Subject.Slug, null, saved.Id, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.ObjectiveHistoryEntryAsync(
                setup.Subject.Slug,
                objective.Slug,
                savedObjective.Id,
                Token
            )
        );
    }

    [Fact]
    public async Task ExperienceHistory_EntryReads_ReadOneSnapshotBehindTheSameReadAdmission()
    {
        var setup = await SetupAsync();
        await using var coordinator = fixture.Services(setup.Owner, setup.Organization.Id);
        var assignments = coordinator.GetRequiredService<IMentoringAssignments>();
        var set = await assignments.ChangeAsync(
            setup.Subject.Slug,
            new(setup.Mentor, RoadmapParticipantKind.Mentor, true, 0),
            Token
        );
        await GrantAsync(setup, setup.Mentor, GrowthPermissions.ViewAssignedRoadmaps);
        await GrantAsync(setup, setup.Reader, GrowthPermissions.ViewAssignedRoadmaps);
        var own = coordinator.GetRequiredService<IPracticalExperience>();
        var record = await own.CreateAsync(Token);
        var evidence = Enumerable
            .Range(0, 20)
            .Select(index => new RoadmapEvidence($"Sample {index}", null, new string('e', 16_000)))
            .ToArray();
        record = await own.SaveAsync(
            record.Id,
            new(
                record.Version,
                new(
                    "Retained experience",
                    "Context",
                    new(2025, 1, 1),
                    new(2025, 6, 30),
                    "Weekly",
                    "Operated services",
                    [],
                    evidence
                )
            ),
            Token
        );
        var unrelated = await own.CreateAsync(Token);

        var reads = new AuditPayloadReads();
        await using var observed = fixture.Services(
            setup.Mentor,
            setup.Organization.Id,
            configureServices: services =>
                services.AddDbContext<GrowthDbContext>(options => options.AddInterceptors(reads))
        );
        var shared = observed.GetRequiredService<IPracticalExperience>();
        var history = await shared.HistoryAsync(record.Id, setup.Subject.Slug, new(), Token);
        Assert.Equal(2, history.TotalCount);
        Assert.Equal(0, reads.FullSnapshots);
        Assert.Equal(0, reads.SnapshotReferences);

        var saved = Assert.Single(history.Items, x => x.Action == "experience.saved");
        var entry = await shared.HistoryEntryAsync(record.Id, setup.Subject.Slug, saved.Id, Token);
        var content = entry.Details.GetProperty("Snapshot").GetProperty("Content");
        Assert.Equal("Retained experience", content.GetProperty("Title").GetString());
        Assert.Equal(20, content.GetProperty("Evidence").GetArrayLength());
        Assert.Equal(1, reads.FullSnapshots);
        Assert.Equal(saved.Id, (await own.HistoryEntryAsync(record.Id, null, saved.Id, Token)).Id);

        var unrelatedEntry = Assert.Single(
            (await own.HistoryAsync(unrelated.Id, null, new(), Token)).Items
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.HistoryEntryAsync(record.Id, setup.Subject.Slug, unrelatedEntry.Id, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.HistoryEntryAsync(unrelated.Id, setup.Subject.Slug, saved.Id, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.HistoryEntryAsync(record.Id, setup.MentorPerson.Slug, saved.Id, Token)
        );

        await using (var outsider = fixture.Services(setup.Reader, setup.Organization.Id))
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                outsider
                    .GetRequiredService<IPracticalExperience>()
                    .HistoryEntryAsync(record.Id, setup.Subject.Slug, saved.Id, Token)
            );

        var other = await SetupAsync();
        await using (var foreign = fixture.Services(other.Owner, other.Organization.Id))
        {
            var foreignExperience = foreign.GetRequiredService<IPracticalExperience>();
            var foreignRecord = await foreignExperience.CreateAsync(Token);
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                foreignExperience.HistoryEntryAsync(record.Id, null, saved.Id, Token)
            );
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                foreignExperience.HistoryEntryAsync(foreignRecord.Id, null, saved.Id, Token)
            );
        }

        await assignments.ChangeAsync(
            setup.Subject.Slug,
            new(setup.Mentor, RoadmapParticipantKind.Mentor, false, set.Version),
            Token
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.HistoryEntryAsync(record.Id, setup.Subject.Slug, saved.Id, Token)
        );
    }

    [Fact]
    public async Task SharedReads_RevocationAndRelinking_RecheckLiveRelationshipsWithoutTransferringAccess()
    {
        var setup = await SetupAsync();
        await using var admin = fixture.Services(setup.Owner, setup.Organization.Id);
        var assignments = admin.GetRequiredService<IMentoringAssignments>();
        var set = await assignments.ChangeAsync(
            setup.Subject.Slug,
            new(setup.Mentor, RoadmapParticipantKind.Mentor, true, 0),
            Token
        );
        await admin.GetRequiredService<IMyRoadmap>().CreateAsync(Token);
        var roles = admin.GetRequiredService<IBusinessRoles>();
        var role = await roles.CreateAsync(
            new("Mentors", [GrowthPermissions.ViewAssignedRoadmaps]),
            Token
        );
        await roles.ChangeMemberAsync(role.Slug, setup.Mentor, new(true, 0), Token);
        await using var reader = fixture.Services(setup.Mentor, setup.Organization.Id);
        var shared = reader.GetRequiredService<ISharedRoadmaps>();
        Assert.NotNull((await shared.GetAsync(setup.Subject.Slug, Token)).Roadmap);
        await roles.ChangeMemberAsync(role.Slug, setup.Mentor, new(false, 1), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            shared.GetAsync(setup.Subject.Slug, Token)
        );
        await GrantAsync(setup, setup.Mentor, GrowthPermissions.ViewAssignedRoadmaps);
        set = await assignments.ChangeAsync(
            setup.Subject.Slug,
            new(setup.Mentor, RoadmapParticipantKind.Mentor, false, set.Version),
            Token
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.HistoryAsync(setup.Subject.Slug, null, new(), Token)
        );
        await assignments.ChangeAsync(
            setup.Subject.Slug,
            new(setup.Mentor, RoadmapParticipantKind.Mentor, true, set.Version),
            Token
        );
        var people = admin.GetRequiredService<IPeople>();
        var mentor = await people.UnlinkAccountAsync(
            setup.MentorPerson.Slug,
            new("Account changed", setup.MentorPerson.Version),
            Token
        );
        var replacement = await PersonAsync(
            setup.Owner,
            setup.Organization.Id,
            setup.Mentor,
            "Replacement profile"
        );
        Assert.Empty((await shared.ListAsync(new(), null, Token)).Items);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.GetAsync(setup.Subject.Slug, Token)
        );
        Assert.False(
            Assert
                .Single((await assignments.GetAsync(setup.Subject.Slug, Token)).Participants)
                .IsAvailable
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            assignments.ChangeAsync(
                setup.Subject.Slug,
                new(setup.Mentor, RoadmapParticipantKind.Mentor, true, 3),
                Token
            )
        );
        Assert.NotEqual(mentor.Id, replacement.Id);
    }

    [Fact]
    public async Task SharedReads_PagingAndContextualDefinitions_ExcludeUnassignedPeopleAndUnreferencedRevisions()
    {
        var setup = await SetupAsync();
        await GrantAsync(setup, setup.Mentor, GrowthPermissions.ViewAssignedRoadmaps);
        await GrantAsync(setup, setup.Owner, GrowthPermissions.MaintainFramework);
        await using var admin = fixture.Services(setup.Owner, setup.Organization.Id);
        var assignment = await admin
            .GetRequiredService<IMentoringAssignments>()
            .ChangeAsync(
                setup.Subject.Slug,
                new(setup.Mentor, RoadmapParticipantKind.Reader, true, 0),
                Token
            );
        var skills = admin.GetRequiredService<ISkills>();
        var profileSkill = await skills.CreateAsync(Token);
        profileSkill = await skills.SaveDraftAsync(
            profileSkill.Slug,
            new(
                new("Restore from backup", "", "", [new("basic", "Basic", "Verify a restore", [])]),
                profileSkill.Version
            ),
            Token
        );
        profileSkill = await skills.PublishAsync(profileSkill.Slug, profileSkill.Version, Token);
        var skill = await skills.CreateAsync(Token);
        skill = await skills.SaveDraftAsync(
            skill.Slug,
            new(
                new("Rollback", "", "", [new("basic", "Basic", "Explain rollback", [])]),
                skill.Version
            ),
            Token
        );
        skill = await skills.PublishAsync(skill.Slug, skill.Version, Token);
        var profiles = admin.GetRequiredService<ITargetProfiles>();
        var profile = await profiles.CreateAsync(Token);
        profile = await profiles.SaveDraftAsync(
            profile.Slug,
            new(
                new("Pinned profile", "", "", [new(profileSkill.Slug, 1, "basic")]),
                profile.Version
            ),
            Token
        );
        profile = await profiles.PublishAsync(profile.Slug, profile.Version, Token);
        var own = admin.GetRequiredService<IMyRoadmap>();
        var plan = await own.CreateAsync(Token);
        plan = await own.SaveAsync(
            plan.Id,
            new(
                plan.Content with
                {
                    TargetProfile = new(profile.Slug, 1),
                    Baselines = [new(skill.Slug, 1, "basic", new(2024, 1, 1), "Prior result", "")],
                },
                plan.Version
            ),
            Token
        );
        await own.SaveAsync(
            plan.Id,
            new(plan.Content with { Baselines = [], TargetProfile = null }, plan.Version),
            Token
        );
        skill = await skills.ReviseAsync(skill.Slug, skill.Version, Token);
        skill = await skills.PublishAsync(skill.Slug, skill.Version, Token);
        skill = await skills.ReviseAsync(skill.Slug, skill.Version, Token);
        await skills.ArchiveAsync(skill.Slug, skill.Version, Token);
        await using var mentor = fixture.Services(setup.Mentor, setup.Organization.Id);
        var shared = mentor.GetRequiredService<ISharedRoadmaps>();
        var first = await shared.ListAsync(new(0, 1), "Employee", Token);
        Assert.Equal(1, first.TotalCount);
        Assert.Single(first.Items);
        Assert.Equal(1, (await shared.ListAsync(new(1, 1), "Employee", Token)).TotalCount);
        Assert.Empty((await shared.ListAsync(new(1, 1), "Employee", Token)).Items);
        Assert.Empty((await shared.ListAsync(new(), "Reader", Token)).Items);
        var reads = new AuditPayloadReads();
        await using var observed = fixture.Services(
            setup.Mentor,
            setup.Organization.Id,
            configureServices: services =>
                services.AddDbContext<GrowthDbContext>(options => options.AddInterceptors(reads))
        );
        var contextual = observed.GetRequiredService<ISharedRoadmaps>();
        Assert.Equal(
            "Rollback",
            (await contextual.SkillAsync(setup.Subject.Slug, skill.Slug, 1, Token)).Content.Name
        );
        Assert.Equal(
            "Pinned profile",
            (await contextual.ProfileAsync(setup.Subject.Slug, profile.Slug, 1, Token)).Content.Name
        );
        Assert.Equal(
            "Restore from backup",
            (await contextual.SkillAsync(setup.Subject.Slug, profileSkill.Slug, 1, Token))
                .Content
                .Name
        );
        Assert.Equal(0, reads.FullSnapshots);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.SkillAsync(setup.Subject.Slug, skill.Slug, 2, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.SkillAsync(setup.Subject.Slug, skill.Slug, 3, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.ProfileAsync(setup.Subject.Slug, "other", 1, Token)
        );
        await admin
            .GetRequiredService<IMentoringAssignments>()
            .ChangeAsync(
                setup.Subject.Slug,
                new(setup.Mentor, RoadmapParticipantKind.Reader, false, assignment.Version),
                Token
            );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            contextual.SkillAsync(setup.Subject.Slug, profileSkill.Slug, 1, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            contextual.ProfileAsync(setup.Subject.Slug, profile.Slug, 1, Token)
        );

        var other = await SetupAsync();
        await using var foreign = fixture.Services(other.Owner, other.Organization.Id);
        await GrantAsync(other, other.Owner, GrowthPermissions.ViewAssignedRoadmaps);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            foreign.GetRequiredService<ISharedRoadmaps>().GetAsync(setup.Subject.Slug, Token)
        );
    }

    [Fact]
    public async Task Assignment_AuditFailure_RollsBackParticipantAndVersion()
    {
        var setup = await SetupAsync();
        await using var admin = fixture.Services(setup.Owner, setup.Organization.Id);
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var trigger = new NpgsqlCommand(
            """
            CREATE FUNCTION growth.reject_participant_history() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN RAISE EXCEPTION 'fixture history failure'; END; $$;
            CREATE TRIGGER reject_participant_history BEFORE INSERT ON growth.history FOR EACH ROW EXECUTE FUNCTION growth.reject_participant_history();
            """,
            connection
        );
        await trigger.ExecuteNonQueryAsync(Token);
        try
        {
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                admin
                    .GetRequiredService<IMentoringAssignments>()
                    .ChangeAsync(
                        setup.Subject.Slug,
                        new(setup.Mentor, RoadmapParticipantKind.Mentor, true, 0),
                        Token
                    )
            );
            await using var fresh = fixture.Services(setup.Owner, setup.Organization.Id);
            var set = await fresh
                .GetRequiredService<IMentoringAssignments>()
                .GetAsync(setup.Subject.Slug, Token);
            Assert.Equal(0, set.Version);
            Assert.Empty(set.Participants);
            Assert.Equal(
                0,
                (
                    await fresh
                        .GetRequiredService<IMentoringAssignments>()
                        .HistoryAsync(setup.Subject.Slug, new(), Token)
                ).TotalCount
            );
        }
        finally
        {
            await using var cleanup = new NpgsqlCommand(
                "DROP TRIGGER reject_participant_history ON growth.history; DROP FUNCTION growth.reject_participant_history();",
                connection
            );
            await cleanup.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Mentoring_HttpWritesAndSuspension_RequireCsrfAndLiveAdmission()
    {
        var setup = await SetupAsync();
        using var client = fixture.Client(setup.SubjectKey);
        var path =
            $"/api/organizations/{setup.Organization.Slug}/growth/mentoring/{setup.Subject.Slug}/participants";
        var request = new ChangeRoadmapParticipant(
            setup.Mentor,
            RoadmapParticipantKind.Mentor,
            true,
            0
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PutAsJsonAsync(path, request, Token)).StatusCode
        );
        var session = (await client.GetFromJsonAsync<Session>("/api/session", Token))!;
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.CsrfToken);
        (await client.PutAsJsonAsync(path, request, Token)).EnsureSuccessStatusCode();
        await GrantAsync(setup, setup.Mentor, GrowthPermissions.ViewAssignedRoadmaps);
        await using var mentor = fixture.Services(setup.Mentor, setup.Organization.Id);
        await mentor.GetRequiredService<ISharedRoadmaps>().GetAsync(setup.Subject.Slug, Token);
        await using var admin = fixture.Services(setup.Owner, setup.Organization.Id);
        var org = admin.GetRequiredService<IOrganizationAccess>();
        var membership = (await org.ListMembersAsync(Token)).Single(x => x.UserId == setup.Mentor);
        await org.SuspendMembershipAsync(setup.Mentor, membership.Version, Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            mentor.GetRequiredService<ISharedRoadmaps>().GetAsync(setup.Subject.Slug, Token)
        );
        Assert.False(
            Assert
                .Single(
                    (
                        await admin
                            .GetRequiredService<IMentoringAssignments>()
                            .GetAsync(setup.Subject.Slug, Token)
                    ).Participants
                )
                .IsAvailable
        );
    }

    [Fact]
    public async Task SharedRoadmap_ClosedHistory_RechecksAssignmentAndScopesEveryPlanToItsPerson()
    {
        var setup = await SetupAsync();
        await GrantAsync(setup, setup.Mentor, GrowthPermissions.ViewAssignedRoadmaps);
        await using var owner = fixture.Services(setup.Owner, setup.Organization.Id);
        var assignments = owner.GetRequiredService<IMentoringAssignments>();
        var set = await assignments.ChangeAsync(
            setup.Subject.Slug,
            new(setup.Mentor, RoadmapParticipantKind.Mentor, true, 0),
            Token
        );
        var own = owner.GetRequiredService<IMyRoadmap>();
        var first = await own.CreateAsync(Token);
        var objective = await own.CreateObjectiveAsync(first.Id, Token);
        await own.CloseAsync(first.Id, first.Version, Token);
        var next = await own.CreateAsync(Token);
        await using var mentor = fixture.Services(setup.Mentor, setup.Organization.Id);
        var shared = mentor.GetRequiredService<ISharedRoadmaps>();
        Assert.Equal(next.Id, (await shared.GetAsync(setup.Subject.Slug, Token)).Roadmap!.Id);
        Assert.Equal(2, (await shared.RoadmapsAsync(setup.Subject.Slug, new(), Token)).TotalCount);
        Assert.Equal(
            RoadmapState.Closed,
            (await shared.GetRoadmapAsync(setup.Subject.Slug, first.Id, Token)).Roadmap!.State
        );
        Assert.Equal(
            objective.Slug,
            Assert
                .Single(
                    (
                        await shared.ObjectivesAsync(
                            setup.Subject.Slug,
                            first.Id,
                            new(),
                            null,
                            null,
                            Token
                        )
                    ).Items
                )
                .Slug
        );
        Assert.Empty(
            (await shared.ObjectivesAsync(setup.Subject.Slug, null, new(), null, null, Token)).Items
        );
        Assert.Contains(
            (await shared.HistoryAsync(setup.Subject.Slug, first.Id, new(), Token)).Items,
            x => x.Action == "roadmap.closed"
        );
        Assert.Equal(
            first.Id,
            (await shared.GetObjectiveAsync(setup.Subject.Slug, objective.Slug, Token)).RoadmapId
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.GetRoadmapAsync(setup.Subject.Slug, Guid.NewGuid(), Token)
        );
        await assignments.ChangeAsync(
            setup.Subject.Slug,
            new(setup.Mentor, RoadmapParticipantKind.Mentor, false, set.Version),
            Token
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.RoadmapsAsync(setup.Subject.Slug, new(), Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.GetRoadmapAsync(setup.Subject.Slug, first.Id, Token)
        );
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            shared.GetObjectiveAsync(setup.Subject.Slug, objective.Slug, Token)
        );
    }

    private async Task<Setup> SetupAsync()
    {
        var subject = "mentoring-" + Guid.NewGuid();
        var owner = (await fixture.Account(subject)).Id;
        await using var global = fixture.Services(owner, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Growth mentoring", Token);
        var setup = new Setup(subject, owner, organization, null!, Guid.Empty, Guid.Empty, null!);
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
                GrowthPermissions.CoordinateMentoring,
                GrowthPermissions.ManageOwnRoadmap,
            }
        )
            await GrantAsync(setup, owner, permission);
        var person = await PersonAsync(owner, organization.Id, owner, "Employee");
        var mentor = await MemberAsync(owner, organization.Id);
        var reader = await MemberAsync(owner, organization.Id);
        var mentorPerson = await PersonAsync(owner, organization.Id, mentor, "Mentor");
        await PersonAsync(owner, organization.Id, reader, "Reader");
        return setup with
        {
            Subject = person,
            Mentor = mentor,
            Reader = reader,
            MentorPerson = mentorPerson,
        };
    }

    private async Task GrantAsync(Setup setup, Guid userId, string permission)
    {
        await using var scope = fixture.Services(setup.Owner, setup.Organization.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        if (userId == setup.Owner && await grants.IsAllowedAsync(permission, Token))
            return;
        await grants.ChangeAsync(userId, new(permission, true, 0), Token);
    }

    private async Task<PersonDetail> PersonAsync(
        Guid owner,
        Guid organizationId,
        Guid userId,
        string name
    )
    {
        await using var scope = fixture.Services(owner, organizationId);
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new(name, null), Token);
        person = await people.ApplyAsync(person.Slug, person.Version, Token);
        return await people.LinkAccountAsync(person.Slug, new(userId, person.Version), Token);
    }

    private async Task<Guid> MemberAsync(Guid owner, Guid organizationId)
    {
        var member = (await fixture.Account("mentoring-member-" + Guid.NewGuid())).Id;
        var email = $"{Guid.NewGuid():N}@example.test";
        await using var admin = fixture.Services(owner, organizationId);
        var invite = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using var recipient = fixture.Services(member, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invite.Token, Token);
        return member;
    }

    private sealed record Session(string CsrfToken);

    private sealed record Setup(
        string SubjectKey,
        Guid Owner,
        OrganizationSummary Organization,
        PersonDetail Subject,
        Guid Mentor,
        Guid Reader,
        PersonDetail MentorPerson
    );
}

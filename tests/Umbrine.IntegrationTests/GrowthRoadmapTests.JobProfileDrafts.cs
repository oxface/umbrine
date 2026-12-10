using Microsoft.Extensions.DependencyInjection;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthRoadmapTests
{
    [Fact]
    public async Task Unit_JobProfileDraft_RefineAndApply_PreservesPinnedRequirementsAndPublication()
    {
        var setup = await PlanningSetupAsync();
        await using var scope = fixture.Services(setup.Owner, setup.Organization);
        var profiles = scope.GetRequiredService<ITargetProfiles>();
        var profile = await profiles.ReviseAsync(setup.Profile.Slug, setup.Profile.Version, Token);
        var assistant = scope.GetRequiredService<IGrowthPlanningAssistance>();
        var target = new GrowthDraftTarget(GrowthDraftKind.JobProfile, null, null, profile.Slug);
        var conversation = await assistant.GenerateAsync(
            new(target, profile.Version, "Require Basic .NET platform capability.", []),
            Token
        );
        Assert.Equal("review", conversation.Status);
        Assert.Single(conversation.Proposal!.Profile!.Requirements);
        Assert.Equal(
            new ProfileRequirementDetail(setup.Skill.Slug, 1, "basic", ".NET platform", "Basic"),
            Assert.Single(conversation.Proposal.ProfileRequirements!)
        );
        Assert.Null(conversation.Proposal.Skill);
        var unchanged = await profiles.GetAsync(profile.Slug, Token);
        Assert.Equal(profile.Version, unchanged.Version);
        Assert.Equal("", unchanged.Draft!.Content.Description);

        var colleague = await MemberAsync(setup.Owner, setup.Organization);
        await GrantAsync(
            setup.Owner,
            setup.Organization,
            colleague,
            GrowthPermissions.MaintainFramework
        );
        await using (var other = fixture.Services(colleague, setup.Organization))
        {
            var privateAssistant = other.GetRequiredService<IGrowthPlanningAssistance>();
            Assert.Null(await privateAssistant.LatestAsync(target, Token));
            await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
                privateAssistant.RefineAsync(
                    conversation.Id,
                    new(conversation.Version, "Change"),
                    Token
                )
            );
        }

        var skills = scope.GetRequiredService<ISkills>();
        var revisedSkill = await skills.ReviseAsync(setup.Skill.Slug, setup.Skill.Version, Token);
        await skills.PublishAsync(revisedSkill.Slug, revisedSkill.Version, Token);
        Assert.True((await assistant.LatestAsync(target, Token))!.IsStale);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            assistant.ApplyAsync(
                conversation.Id,
                new(conversation.Version, profile.Version, []),
                Token
            )
        );

        await using var fresh = fixture.Services(setup.Owner, setup.Organization);
        var resumed = fresh.GetRequiredService<IGrowthPlanningAssistance>();
        const string refined = "Require Basic .NET platform capability for production support.";
        conversation = await resumed.RefineAsync(
            conversation.Id,
            new(conversation.Version, refined),
            Token
        );
        Assert.False(conversation.IsStale);
        Assert.Equal(1, Assert.Single(conversation.Proposal!.Profile!.Requirements).Revision);
        var calls = fixture.InferenceClients.Calls;
        var saved = (
            await resumed.ApplyAsync(
                conversation.Id,
                new(conversation.Version, profile.Version, []),
                Token
            )
        ).Profile!;
        Assert.Equal(calls, fixture.InferenceClients.Calls);
        Assert.Equal(1, saved.Published!.Number);
        Assert.Equal("", saved.Published.Content.Description);
        Assert.Equal(2, saved.Draft!.Number);
        Assert.Equal(refined, saved.Draft.Content.Description);
        Assert.Equal(1, Assert.Single(saved.Draft.Content.Requirements).Revision);
        Assert.Equal("applied", (await resumed.LatestAsync(target, Token))!.Status);
    }

    [Fact]
    public async Task Unit_JobProfileDraft_InventedLevel_RejectsOutputAndPreservesDraft()
    {
        var setup = await PlanningSetupAsync();
        await using var scope = fixture.Services(setup.Owner, setup.Organization);
        var profiles = scope.GetRequiredService<ITargetProfiles>();
        var profile = await profiles.CreateAsync(Token);
        var assistant = scope.GetRequiredService<IGrowthPlanningAssistance>();
        var target = new GrowthDraftTarget(GrowthDraftKind.JobProfile, null, null, profile.Slug);
        fixture.InferenceClients.TransformPlanningProposal = proposal =>
            proposal with
            {
                Profile = proposal.Profile! with
                {
                    Requirements = [new(setup.Skill.Slug, 1, "invented-level")],
                },
            };
        try
        {
            await Assert.ThrowsAsync<GrowthPlanningAssistanceUnavailableException>(() =>
                assistant.GenerateAsync(
                    new(target, profile.Version, "Prepare a profile.", []),
                    Token
                )
            );
            Assert.Empty(
                (await profiles.GetAsync(profile.Slug, Token)).Draft!.Content.Requirements
            );
        }
        finally
        {
            fixture.InferenceClients.TransformPlanningProposal = null;
        }
    }
}

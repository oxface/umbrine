using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthRoadmapTests
{
    [Fact]
    public async Task Unit_SkillTagSuggestions_ApplyOnlySelected_AddsTagsToAnUnchangedPublishedSkill()
    {
        var setup = await PlanningSetupAsync();
        await using var scope = fixture.Services(setup.Owner, setup.Organization);
        var tags = scope.GetRequiredService<ISkillTags>();
        var skills = scope.GetRequiredService<ISkills>();
        var skill = await skills.ReviseAsync(setup.Skill.Slug, setup.Skill.Version, Token);
        skill = await skills.SaveDraftAsync(
            skill.Slug,
            new(
                skill.Draft!.Content with
                {
                    Description = "Operate Kubernetes and Terraform.",
                },
                skill.Version
            ),
            Token
        );
        skill = await skills.PublishAsync(skill.Slug, skill.Version, Token);
        var existing = await tags.CreateAsync(new("Infrastructure", "Discipline"), Token);
        var kubernetes = await tags.CreateAsync(new("Kubernetes", "Technology"), Token);
        var terraform = await tags.CreateAsync(new("Terraform", "Technology"), Token);
        skill = await skills.SetTagsAsync(skill.Slug, new([existing.Id], skill.Version), Token);

        var target = new GrowthDraftTarget(GrowthDraftKind.SkillTags, null, skill.Slug);
        var assistant = scope.GetRequiredService<IGrowthPlanningAssistance>();
        var conversation = await assistant.GenerateAsync(new(target, skill.Version, "", []), Token);
        Assert.Equal(
            new[] { kubernetes.Id, terraform.Id }.Order().ToArray(),
            conversation.Proposal!.Tags!.Select(tag => tag.Id).Order().ToArray()
        );
        Assert.Equal([existing.Id], (await skills.GetAsync(skill.Slug, Token)).TagIds);

        var reader = await MemberAsync(setup.Owner, setup.Organization);
        await GrantAsync(setup.Owner, setup.Organization, reader, GrowthPermissions.ViewFramework);
        await using (var readScope = fixture.Services(reader, setup.Organization))
            await Assert.ThrowsAsync<AccessDeniedException>(() =>
                readScope.GetRequiredService<IGrowthPlanningAssistance>().StatusAsync(target, Token)
            );

        await tags.SaveAsync(
            terraform.Id,
            new("OpenTofu", terraform.Group, terraform.Version),
            Token
        );
        Assert.True((await assistant.LatestAsync(target, Token))!.IsStale);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            assistant.ApplyAsync(
                conversation.Id,
                new(conversation.Version, skill.Version, [0]),
                Token
            )
        );

        await using var fresh = fixture.Services(setup.Owner, setup.Organization);
        var resumed = fresh.GetRequiredService<IGrowthPlanningAssistance>();
        conversation = await resumed.RefineAsync(
            conversation.Id,
            new(conversation.Version, "Consider OpenTofu as well."),
            Token
        );
        Assert.False(conversation.IsStale);
        var choices = conversation.Proposal!.Tags!.ToList();
        Assert.Contains(choices, choice => choice.Id == terraform.Id && choice.Name == "OpenTofu");
        var selected = choices.FindIndex(choice => choice.Id == kubernetes.Id);
        var calls = fixture.InferenceClients.Calls;
        var result = await resumed.ApplyAsync(
            conversation.Id,
            new(conversation.Version, skill.Version, [selected]),
            Token
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
        Assert.Equal(
            new[] { existing.Id, kubernetes.Id }.Order().ToArray(),
            result.Skill!.TagIds.Order().ToArray()
        );
        Assert.Null(result.Skill.Draft);
        Assert.Equal(skill.Published!.Number, result.Skill.Published!.Number);
        Assert.Equal(
            skill.Published.Content.Description,
            result.Skill.Published.Content.Description
        );
    }

    [Fact]
    public async Task Unit_SkillTagSuggestions_UnknownTag_RejectsProposalWithoutChangingClassification()
    {
        var setup = await PlanningSetupAsync();
        await using var scope = fixture.Services(setup.Owner, setup.Organization);
        var tags = scope.GetRequiredService<ISkillTags>();
        await tags.CreateAsync(new("Kubernetes", "Technology"), Token);
        var assistant = scope.GetRequiredService<IGrowthPlanningAssistance>();
        var target = new GrowthDraftTarget(GrowthDraftKind.SkillTags, null, setup.Skill.Slug);
        fixture.InferenceClients.TransformPlanningProposal = proposal =>
            proposal with
            {
                Tags = [new(Guid.NewGuid(), "Invented", "Technology", "A fabricated tag.")],
            };
        try
        {
            await Assert.ThrowsAsync<GrowthPlanningAssistanceUnavailableException>(() =>
                assistant.GenerateAsync(
                    new(target, setup.Skill.Version, "Consider Kubernetes.", []),
                    Token
                )
            );
            var skill = await scope.GetRequiredService<ISkills>().GetAsync(setup.Skill.Slug, Token);
            Assert.Empty(skill.TagIds);
        }
        finally
        {
            fixture.InferenceClients.TransformPlanningProposal = null;
        }
    }
}

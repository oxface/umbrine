using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_AssessorCapabilities_DirectAndTagMatches_ProvideAdvisoryCoverageForAssignedHr()
    {
        var s = await SetupAsync();
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var grants = hr.GetRequiredService<IBusinessPermissions>();
        await LinkCapabilityAssessorAsync(hr, s.First);
        await grants.ChangeAsync(s.First, new(GrowthPermissions.ManageOwnRoadmap, true, 0), Token);
        await grants.ChangeAsync(
            s.Second,
            new(PerformanceReviewPermissions.Prepare, true, 0),
            Token
        );
        await grants.ChangeAsync(
            s.Employee,
            new(PerformanceReviewPermissions.Contribute, true, 0),
            Token
        );

        var skillService = hr.GetRequiredService<ISkills>();
        var tags = hr.GetRequiredService<ISkillTags>();
        var tag = await tags.CreateAsync(new("Infrastructure", "Discipline"), Token);
        var tagged = await PublishCapabilitySkillAsync(skillService, "Cluster recovery");
        tagged = await skillService.SetTagsAsync(tagged.Slug, new([tag.Id], tagged.Version), Token);
        var unmatched = await PublishCapabilitySkillAsync(skillService, "Incident writing");

        await using var assessor = fixture.Services(s.First, s.Organization);
        var capabilities = assessor.GetRequiredService<IMyAssessorCapabilities>();
        var direct = Assert.Single(
            (
                await capabilities.OptionsAsync(
                    AssessorCapabilityKind.Skill,
                    new(),
                    "ability",
                    Token
                )
            ).Items
        );
        Assert.Equal(
            tag.Id,
            Assert
                .Single(
                    (
                        await capabilities.OptionsAsync(
                            AssessorCapabilityKind.Tag,
                            new(),
                            "discipline",
                            Token
                        )
                    ).Items
                )
                .Id
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            capabilities.SaveAsync(new(0, [Guid.NewGuid()], [tag.Id]), Token)
        );
        var first = await capabilities.SaveAsync(new(0, [direct.Id], [tag.Id]), Token);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            capabilities.SaveAsync(new(0, [], []), Token)
        );
        Assert.Equal(first.Version, (await capabilities.GetAsync(Token)).Version);

        await using var employee = fixture.Services(s.Employee, s.Organization);
        var own = employee.GetRequiredService<IMyAssessorCapabilities>();
        await own.SaveAsync(new(0, [direct.Id], []), Token);
        var reviewService = hr.GetRequiredService<IPerformanceReviews>();
        var review = await reviewService.CreateAsync(new(s.Person.Slug), Token);
        review = await reviewService.SavePreparationAsync(
            review.Id,
            new(
                review.Preparation with
                {
                    Title = "Planning",
                    Skills =
                    [
                        new(s.Skill, 1, "basic", []),
                        new(tagged.Slug, 1, "basic", []),
                        new(unmatched.Slug, 1, "basic", []),
                    ],
                },
                review.Version
            ),
            Token
        );

        var coverage = await reviewService.AssessorCoverageAsync(review.Id, Token);
        Assert.Equal(3, coverage.Skills.Count);
        var match = Assert.Single(coverage.Matches);
        Assert.Equal(s.First, match.Person.UserId);
        Assert.Contains(s.Skill, match.SkillSlugs);
        Assert.Contains(tagged.Slug, match.SkillSlugs);
        Assert.DoesNotContain(unmatched.Slug, match.SkillSlugs);
        Assert.DoesNotContain(
            review.Preparation.Stages.SelectMany(stage => stage.Participants),
            p => p.UserId == s.First
        );

        await using var unrelatedHr = fixture.Services(s.Second, s.Organization);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            unrelatedHr
                .GetRequiredService<IPerformanceReviews>()
                .AssessorCoverageAsync(review.Id, Token)
        );

        await tags.DeleteAsync(tag.Id, tag.Version, Token);
        Assert.Empty((await capabilities.GetAsync(Token)).TaggedAreas);
        var remaining = Assert.Single(
            (await reviewService.AssessorCoverageAsync(review.Id, Token)).Matches
        );
        Assert.Equal(s.Skill, Assert.Single(remaining.SkillSlugs));

        await grants.ChangeAsync(
            s.First,
            new(PerformanceReviewPermissions.Contribute, false, 1),
            Token
        );
        Assert.Empty((await reviewService.AssessorCoverageAsync(review.Id, Token)).Matches);
    }

    private static async Task LinkCapabilityAssessorAsync(IServiceProvider scope, Guid member)
    {
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Independent assessor", null), Token);
        person = await people.ApplyAsync(person.Slug, person.Version, Token);
        await people.LinkAccountAsync(person.Slug, new(member, person.Version), Token);
    }

    private static async Task<SkillDetail> PublishCapabilitySkillAsync(ISkills service, string name)
    {
        var skill = await service.CreateAsync(Token);
        skill = await service.SaveDraftAsync(
            skill.Slug,
            new(
                new(
                    name,
                    "",
                    "",
                    [new("basic", "Basic", "", [new("practice", "Demonstrate the skill.", null)])]
                ),
                skill.Version
            ),
            Token
        );
        return await service.PublishAsync(skill.Slug, skill.Version, Token);
    }
}

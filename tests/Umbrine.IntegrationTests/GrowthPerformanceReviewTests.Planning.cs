using Microsoft.Extensions.DependencyInjection;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Roadmap_NewPlanAfterApprovedReview_CopiesCurrentStandingWithProvenanceAndRespectsWithdrawal()
    {
        var s = await SetupAsync();
        RoadmapDetail original;
        await using (var employee = fixture.Services(s.Employee, s.Organization))
            original = await employee.GetRequiredService<IMyRoadmap>().CreateAsync(Token);
        Assert.Empty(original.Content.Baselines);
        var review = await StartAsync(s);
        await AssessAsync(s, review.Id, Content(s, "Demonstrated"));
        review = await CloseAsync(
            s,
            review.Id,
            Content(s, "Confirmed", ReviewLevelDecision.Confirm)
        );
        RoadmapDetail next;
        await using (var employee = fixture.Services(s.Employee, s.Organization))
        {
            var roadmaps = employee.GetRequiredService<IMyRoadmap>();
            Assert.Empty(
                (await roadmaps.GetRoadmapAsync(original.Id, Token)).Roadmap!.Content.Baselines
            );
            await roadmaps.CloseAsync(original.Id, original.Version, Token);
            next = await roadmaps.CreateAsync(Token);
            var baseline = Assert.Single(next.Content.Baselines);
            Assert.Equal("basic", baseline.LevelKey);
            Assert.Equal(review.Id, baseline.SourceReviewId);
            Assert.Equal(s.Skill, baseline.SkillSlug);
            Assert.Equal(1, baseline.Revision);
            Assert.Equal("Approved performance review", baseline.Source);
            await Assert.ThrowsAsync<GrowthValidationException>(() =>
                roadmaps.SaveAsync(
                    next.Id,
                    new(
                        next.Content with
                        {
                            Baselines = [baseline with { SourceReviewId = Guid.NewGuid() }],
                        },
                        next.Version
                    ),
                    Token
                )
            );
            await roadmaps.CloseAsync(next.Id, next.Version, Token);
        }

        var withdrawal = await StartAsync(s);
        var failed = new ReviewContributionContent(
            [
                new(
                    s.Skill,
                    ReviewFindingOutcome.NotDemonstrated,
                    null,
                    "Assessed and not demonstrated",
                    ["practice"],
                    "",
                    ReviewLevelDecision.Retain
                ),
            ],
            "Below the first level"
        );
        await AssessAsync(s, withdrawal.Id, failed);
        await CloseAsync(
            s,
            withdrawal.Id,
            failed with
            {
                Skills = [failed.Skills[0] with { LevelDecision = ReviewLevelDecision.Withdraw }],
            }
        );
        await using var final = fixture.Services(s.Employee, s.Organization);
        var latest = await final.GetRequiredService<IMyRoadmap>().CreateAsync(Token);
        Assert.Empty(latest.Content.Baselines);
        Assert.Equal(
            review.Id,
            Assert
                .Single(
                    (await final.GetRequiredService<IMyRoadmap>().GetRoadmapAsync(next.Id, Token))
                        .Roadmap!
                        .Content
                        .Baselines
                )
                .SourceReviewId
        );
    }

    [Fact]
    public async Task Roadmap_ApprovedBaselineWithOwnerAttribution_RejectsSave()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s);
        await AssessAsync(s, review.Id, Content(s, "Demonstrated"));
        await CloseAsync(s, review.Id, Content(s, "Confirmed", ReviewLevelDecision.Confirm));

        await using var employee = fixture.Services(s.Employee, s.Organization);
        var roadmaps = employee.GetRequiredService<IMyRoadmap>();
        var roadmap = await roadmaps.CreateAsync(Token);
        var approved = Assert.Single(roadmap.Content.Baselines);
        Assert.NotNull(approved.SourceReviewId);

        Task<RoadmapDetail> SaveAsync(params RoadmapBaseline[] baselines) =>
            roadmaps.SaveAsync(
                roadmap.Id,
                new(roadmap.Content with { Baselines = baselines }, roadmap.Version),
                Token
            );

        async Task RejectsAsync(RoadmapBaseline forged) =>
            Assert.Equal(
                "growth.roadmap.reference-invalid",
                (await Assert.ThrowsAsync<GrowthValidationException>(() => SaveAsync(forged))).Code
            );

        await RejectsAsync(approved with { Source = "Signed off by the CTO" });
        await RejectsAsync(approved with { Notes = "Exceeds every expectation" });
        roadmap = await SaveAsync(approved);
        Assert.Equal(approved, Assert.Single(roadmap.Content.Baselines));

        var withdrawal = await StartAsync(s);
        var failed = new ReviewContributionContent(
            [
                new(
                    s.Skill,
                    ReviewFindingOutcome.NotDemonstrated,
                    null,
                    "Assessed and not demonstrated",
                    ["practice"],
                    "",
                    ReviewLevelDecision.Retain
                ),
            ],
            "Below the first level"
        );
        await AssessAsync(s, withdrawal.Id, failed);
        await CloseAsync(
            s,
            withdrawal.Id,
            failed with
            {
                Skills = [failed.Skills[0] with { LevelDecision = ReviewLevelDecision.Withdraw }],
            }
        );

        // The stored copy is now the only approved reference; it still cannot be relabelled.
        roadmap = (await roadmaps.GetRoadmapAsync(roadmap.Id, Token)).Roadmap!;
        await RejectsAsync(approved with { Source = "Signed off by the CTO" });
        await RejectsAsync(approved with { Notes = "Exceeds every expectation" });
        roadmap = await SaveAsync(approved);
        roadmap = await SaveAsync(
            approved with
            {
                Source = "Approved performance review",
                SourceReviewId = null,
            }
        );
        Assert.Null(Assert.Single(roadmap.Content.Baselines).SourceReviewId);
        roadmap = await SaveAsync();
        Assert.Empty(roadmap.Content.Baselines);
        await RejectsAsync(approved);
    }
}

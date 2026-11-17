using Microsoft.Extensions.DependencyInjection;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_SelfPreparationAfterExperienceCorrection_UsesLatestVersionDespiteEarlierEndDate()
    {
        var s = await SetupAsync();
        var experience = await ExperienceAsync(s);
        var review = await StartAsync(s, selfAssessment: true);
        review = await IncludeExperienceAsync(s, review.Id);
        var self = review.Participants.Single(item => item.Person.UserId == s.Employee);
        review = await SaveAsync(
            s,
            s.Employee,
            review.Id,
            self.Id,
            new(
                [
                    new(
                        s.Skill,
                        ReviewFindingOutcome.NotAssessed,
                        null,
                        "",
                        [],
                        "",
                        ReviewLevelDecision.Retain
                    ),
                ],
                ""
            )
        );

        await using var owner = fixture.Services(s.Employee, s.Organization);
        experience = await owner
            .GetRequiredService<IPracticalExperience>()
            .SaveAsync(
                experience.Id,
                new(
                    experience.Version,
                    experience.Content with
                    {
                        EndsOn = new(2025, 3, 31),
                        Responsibilities =
                            "Corrected account: tested recovery during the first quarter",
                        Skills = [new(s.Skill, "Ability", 3)],
                    }
                ),
                Token
            );
        self = review.Participants.Single(item => item.Id == self.Id);
        review = await owner
            .GetRequiredService<IPerformanceReviews>()
            .PrepareSelfAssessmentAsync(
                review.Id,
                self.Id,
                new(review.Version, self.Version),
                Token
            );

        var sources = review.Sources.Where(source => source.Kind == "experience").ToArray();
        Assert.Equal(2, sources.Length);
        Assert.Contains(
            sources,
            source => Assert.Single(source.Experience!.Records).Version == experience.Version
        );
        var draft = Assert.Single(review.Contributions, item => item.ParticipantId == self.Id);
        var finding = Assert.Single(draft.Content.Skills);
        Assert.Contains(experience.Content.Responsibilities, finding.Narrative);
        Assert.DoesNotContain("Implemented and operated services", finding.Narrative);
        Assert.Equal(ReviewFindingOutcome.NotAssessed, finding.Outcome);
        Assert.Null(finding.LevelKey);
        Assert.Empty(finding.AssessedPointKeys);
    }
}

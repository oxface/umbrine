using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthObjectiveReviewTests
{
    [Fact]
    public async Task Unit_RetainedPointGap_CompletesSelectedCoverageWithoutSupportingFullLevelConfirmation()
    {
        var s = await SetupAsync();
        var submitted = await SubmitAsync(
            s,
            await AgreeAsync(s),
            "Theory demonstrated; practice needs work"
        );
        await DecideAsync(
            s,
            s.Reviewer,
            submitted,
            false,
            [
                Finding(s, "practical", "Practical rollback was not demonstrated", "note:0") with
                {
                    Outcome = ObjectiveFindingOutcome.Gap,
                },
            ],
            []
        );

        await using var owner = fixture.Services(s.Owner, s.Organization.Id);
        var grants = owner.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.AssignHr,
                PerformanceReviewPermissions.Prepare,
                PerformanceReviewPermissions.IncludeSources,
            }
        )
            await grants.ChangeAsync(s.Owner, new(permission, true, 0), Token);
        foreach (
            var permission in new[]
            {
                PerformanceReviewPermissions.Contribute,
                PerformanceReviewPermissions.Consolidate,
                PerformanceReviewPermissions.Approve,
            }
        )
            await grants.ChangeAsync(s.Reviewer, new(permission, true, 0), Token);

        var people = owner.GetRequiredService<IPeople>();
        var person = await people.GetAsync(s.Person.Slug, Token);
        var hrUser = await MemberAsync(s.Owner, s.Organization.Id, "Review HR");
        await grants.ChangeAsync(hrUser, new(PerformanceReviewPermissions.Prepare, true, 0), Token);
        await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(hrUser, true, person.Version),
            Token
        );

        // The reviewed employee cannot prepare their own review, so another HR person does.
        await using var hr = fixture.Services(hrUser, s.Organization.Id);
        var prepare = hr.GetRequiredService<IPerformanceReviews>();
        var own = owner.GetRequiredService<IPerformanceReviews>();
        await using var reviewer = fixture.Services(s.Reviewer, s.Organization.Id);
        var service = reviewer.GetRequiredService<IPerformanceReviews>();

        ReviewContributionContent Content(ReviewLevelDecision decision) =>
            new(
                [
                    new(
                        s.SkillSlug,
                        ReviewFindingOutcome.Demonstrated,
                        "basic",
                        "Theory was assessed independently; retained practice finding is a gap",
                        ["theory"],
                        "",
                        decision
                    ),
                ],
                "Practical proficiency remains below the requirement"
            );

        async Task<PerformanceReviewDetail> AssessAsync(
            IReadOnlyList<string> points,
            bool assessTheory = true
        )
        {
            var review = await prepare.CreateAsync(new(person.Slug), Token);
            review = await prepare.SavePreparationAsync(
                review.Id,
                new(
                    review.Preparation with
                    {
                        ConsolidatorUserId = s.Reviewer,
                        ApproverUserId = s.Reviewer,
                        Stages = [new("assessors", "Assessment", [new(s.Reviewer, true)])],
                        Skills = [new(s.SkillSlug, 1, "basic", points)],
                    },
                    review.Version
                ),
                Token
            );
            review = await prepare.InitiateAsync(review.Id, review.Version, Token);

            // The initiating HR is not a roadmap reader, so the employee includes their own accepted work.
            review = await own.IncludeSourcesAsync(review.Id, review.Version, Token);
            review = await service.GetAsync(review.Id, Token);
            var source = Assert.Single(review.Sources, x => x.Kind == "roadmap-finding");
            Assert.Equal(ObjectiveFindingOutcome.Gap, source.Outcome);
            var participant = Assert.Single(review.Participants);
            review = await service.SaveContributionAsync(
                review.Id,
                participant.Id,
                new(
                    participant.Version,
                    assessTheory
                        ? Content(ReviewLevelDecision.Retain)
                        : new ReviewContributionContent([], "Use retained negative point judgment")
                ),
                Token
            );
            return await service.SubmitContributionAsync(
                review.Id,
                participant.Id,
                new(review.Version, Assert.Single(review.Participants).Version),
                Token
            );
        }

        var selected = await AssessAsync(["theory", "practical"]);
        selected = await service.SaveConsolidationAsync(
            selected.Id,
            new(
                selected.Version,
                selected.Consolidation!.Version,
                Content(ReviewLevelDecision.Retain)
            ),
            Token
        );
        selected = await service.SubmitConsolidationAsync(
            selected.Id,
            new(selected.Version, selected.Consolidation!.Version),
            Token
        );
        selected = await service.DecideAsync(
            selected.Id,
            new(selected.Version, selected.Consolidation!.Version, true, ""),
            Token
        );
        Assert.Equal(PerformanceReviewState.Closed, selected.State);
        Assert.Empty(Assert.Single(selected.Consolidation!.Content.Skills).DeferralReason);

        var negative = await AssessAsync(["practical"], assessTheory: false);
        var negativeContent = Content(ReviewLevelDecision.Retain) with
        {
            Skills =
            [
                Content(ReviewLevelDecision.Retain).Skills[0] with
                {
                    Outcome = ReviewFindingOutcome.NotDemonstrated,
                    LevelKey = null,
                    AssessedPointKeys = ["practical"],
                },
            ],
        };
        negative = await service.SaveConsolidationAsync(
            negative.Id,
            new(negative.Version, negative.Consolidation!.Version, negativeContent),
            Token
        );
        negative = await service.SubmitConsolidationAsync(
            negative.Id,
            new(negative.Version, negative.Consolidation!.Version),
            Token
        );
        negative = await service.DecideAsync(
            negative.Id,
            new(negative.Version, negative.Consolidation!.Version, true, ""),
            Token
        );
        Assert.Equal(PerformanceReviewState.Closed, negative.State);

        var full = await AssessAsync([]);
        full = await service.SaveConsolidationAsync(
            full.Id,
            new(full.Version, full.Consolidation!.Version, Content(ReviewLevelDecision.Confirm)),
            Token
        );
        var error = await Assert.ThrowsAsync<GrowthValidationException>(() =>
            service.SubmitConsolidationAsync(
                full.Id,
                new(full.Version, full.Consolidation!.Version),
                Token
            )
        );
        Assert.Equal("growth.review.level-coverage-incomplete", error.Code);
        Assert.Empty(
            await owner.GetRequiredService<IConfirmedSkillLevels>().ListAsync(person.Id, Token)
        );
    }
}

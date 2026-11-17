using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Unit_AddedReviewScope_ReopensCompletedContributionsAndPreservesSubmissions(
        bool replaceExisting
    )
    {
        var s = await SetupAsync();
        var review = await StartAsync(s);
        await AssessAsync(s, review.Id, Content(s, "Original full skill assessment"));
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var skills = hr.GetRequiredService<ISkills>();
        var extra = await skills.CreateAsync(Token);
        extra = await skills.SaveDraftAsync(
            extra.Slug,
            new(
                new(
                    "Additional ability",
                    "",
                    "",
                    [
                        new(
                            "basic",
                            "Demonstrated",
                            "",
                            [new("practice", "Demonstrate the added ability", null)]
                        ),
                    ]
                ),
                extra.Version
            ),
            Token
        );
        await skills.PublishAsync(extra.Slug, extra.Version, Token);
        var service = hr.GetRequiredService<IPerformanceReviews>();
        review = await service.GetAsync(review.Id, Token);
        var selections = replaceExisting
            ? new ReviewSkillSelection[] { new(extra.Slug, 1, "basic", []) }
            : [.. review.Preparation.Skills, new(extra.Slug, 1, "basic", [])];
        review = await service.ChangeScopeAsync(
            review.Id,
            new(review.Version, selections, "Assess the newly selected ability"),
            Token
        );
        Assert.Equal(PerformanceReviewState.Assessing, review.State);
        Assert.All(
            review.Participants.Where(x => x.IsActive),
            participant =>
            {
                Assert.True(participant.NeedsRevision);
                Assert.Equal([extra.Slug], participant.RequestedSkills);
            }
        );
        Assert.All(
            review.Contributions.Where(x => x.SubmittedAt != null),
            contribution =>
            {
                Assert.Equal(s.Skill, Assert.Single(contribution.Scope).SkillSlug);
                Assert.Equal(
                    "Original full skill assessment",
                    Assert.Single(contribution.Content.Skills).Narrative
                );
            }
        );

        var addedFinding = Assert.Single(Content(s, "New ability observed").Skills) with
        {
            SkillSlug = extra.Slug,
        };
        var content = new ReviewContributionContent(
            replaceExisting
                ? [addedFinding]
                : [.. Content(s, "Original full skill assessment").Skills, addedFinding],
            "Reconsidered the extended scope"
        );
        await AssessAsync(s, review.Id, content);
        review = await CloseAsync(s, review.Id, content);
        Assert.Equal(PerformanceReviewState.Closed, review.State);
    }

    [Fact]
    public async Task Unit_RemovedReviewScope_PreservesCompletedUnrelatedWork()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s);
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var skills = hr.GetRequiredService<ISkills>();
        var extra = await skills.CreateAsync(Token);
        extra = await skills.SaveDraftAsync(
            extra.Slug,
            new(
                new(
                    "Removable ability",
                    "",
                    "",
                    [
                        new(
                            "basic",
                            "Demonstrated",
                            "",
                            [new("practice", "Demonstrate the removable ability", null)]
                        ),
                    ]
                ),
                extra.Version
            ),
            Token
        );
        await skills.PublishAsync(extra.Slug, extra.Version, Token);
        var service = hr.GetRequiredService<IPerformanceReviews>();
        review = await service.ChangeScopeAsync(
            review.Id,
            new(
                review.Version,
                [.. review.Preparation.Skills, new(extra.Slug, 1, "basic", [])],
                "Extend the scope"
            ),
            Token
        );
        var content = Content(s, "Retained assessment");
        await AssessAsync(
            s,
            review.Id,
            content with
            {
                Skills =
                [
                    .. content.Skills,
                    Assert.Single(content.Skills) with
                    {
                        SkillSlug = extra.Slug,
                    },
                ],
            }
        );
        review = await service.GetAsync(review.Id, Token);
        review = await service.ChangeScopeAsync(
            review.Id,
            new(review.Version, [new(s.Skill, 1, "basic", [])], "Remove unrelated scope"),
            Token
        );
        Assert.Equal(PerformanceReviewState.Consolidating, review.State);
        Assert.All(review.Participants, participant => Assert.False(participant.NeedsRevision));
        Assert.All(
            review.Contributions.Where(x => x.SubmittedAt != null),
            contribution => Assert.Equal(2, contribution.Scope.Count)
        );
        review = await CloseAsync(s, review.Id, content);
        Assert.Equal(PerformanceReviewState.Closed, review.State);
    }

    [Fact]
    public async Task PerformanceReview_AddAndRetireAssessor_PreservesOriginalAssignmentsAndChecksLiveAuthority()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s);
        await using var scope = fixture.Services(s.Hr, s.Organization);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(s.Hr, new(PerformanceReviewPermissions.Contribute, true, 0), Token);
        var service = scope.GetRequiredService<IPerformanceReviews>();
        review = await service.AddAssessorAsync(
            review.Id,
            new(review.Version, "assessors", s.Hr, true, "Add a specialist"),
            Token
        );
        Assert.Equal(3, review.Participants.Count(x => x.IsActive));
        var original = review.Participants.Single(x => x.Person.UserId == s.First);
        review = await service.RemoveParticipantAsync(
            review.Id,
            new(review.Version, original.Id, "Unavailable for this review"),
            Token
        );
        Assert.False(review.Participants.Single(x => x.Id == original.Id).IsActive);
        await Assert.ThrowsAsync<AccessDeniedException>(() => GetAsync(s, s.First, review.Id));
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            service.RemoveParticipantAsync(
                review.Id,
                new(review.Version - 1, original.Id, "Stale no-op"),
                Token
            )
        );
        var unchanged = await service.RemoveParticipantAsync(
            review.Id,
            new(review.Version, original.Id, "Already retired"),
            Token
        );
        Assert.Equal(review.Version, unchanged.Version);
    }

    [Fact]
    public async Task PerformanceReview_ApprovalHandover_RevokesFormerApproverAndRetainsExactConsolidation()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s);
        await AssessAsync(s, review.Id, Content(s, "Assessed"));
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var service = hr.GetRequiredService<IPerformanceReviews>();
        review = await service.GetAsync(review.Id, Token);
        review = await service.SaveConsolidationAsync(
            review.Id,
            new(
                review.Version,
                review.Consolidation!.Version,
                Content(s, "Ready for final review", ReviewLevelDecision.Confirm)
            ),
            Token
        );
        review = await service.SubmitConsolidationAsync(
            review.Id,
            new(review.Version, review.Consolidation!.Version),
            Token
        );
        var combinedVersion = review.Consolidation!.Version;
        await hr.GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(s.Second, new(PerformanceReviewPermissions.Approve, true, 0), Token);
        review = await service.ChangeResponsibilitiesAsync(
            review.Id,
            new(review.Version, s.Hr, s.Second, [], "Hand over final approval"),
            Token
        );
        Assert.Equal(combinedVersion, review.Consolidation!.Version);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.DecideAsync(review.Id, new(review.Version, combinedVersion, true, ""), Token)
        );
        await using var replacement = fixture.Services(s.Second, s.Organization);
        review = await replacement
            .GetRequiredService<IPerformanceReviews>()
            .DecideAsync(review.Id, new(review.Version, combinedVersion, true, ""), Token);
        Assert.Equal(PerformanceReviewState.Closed, review.State);
    }

    [Fact]
    public async Task PerformanceReview_ScopeRevision_RetainsSubmittedRubricsAndReopensOnlyAffectedWork()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s);
        await AssessAsync(s, review.Id, Content(s, "Original full skill assessment"));
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var service = hr.GetRequiredService<IPerformanceReviews>();
        review = await service.GetAsync(review.Id, Token);
        review = await service.ChangeScopeAsync(
            review.Id,
            new(
                review.Version,
                [new(s.Skill, 1, "basic", ["practice"])],
                "Focus the scope on this requirement"
            ),
            Token
        );
        Assert.Equal(PerformanceReviewState.Assessing, review.State);
        Assert.All(review.Participants.Where(x => x.IsActive), x => Assert.True(x.NeedsRevision));
        var participant = await GetAsync(s, s.First, review.Id);
        Assert.Single(participant.Skills[0].PointKeys);
        Assert.All(
            participant.Contributions.Where(x => x.SubmittedAt != null),
            x => Assert.Empty(x.Scope[0].PointKeys)
        );
        var noOp = await service.ChangeScopeAsync(
            review.Id,
            new(review.Version, review.Preparation.Skills, "No effective change"),
            Token
        );
        Assert.Equal(review.Version, noOp.Version);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            service.ChangeScopeAsync(
                review.Id,
                new(review.Version - 1, review.Preparation.Skills, "Stale no-op"),
                Token
            )
        );
    }

    [Fact]
    public async Task PerformanceReview_LaterSourceInclusion_RequiresConsolidationReconsiderationWithoutEditingContributions()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s);
        await AssessAsync(s, review.Id, Content(s, "Human assessment"));
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var service = hr.GetRequiredService<IPerformanceReviews>();
        review = await service.GetAsync(review.Id, Token);
        var original = review
            .Contributions.Where(x => x.SubmittedAt != null)
            .Select(x => (x.ParticipantId, x.Version))
            .ToArray();
        review = await service.SaveConsolidationAsync(
            review.Id,
            new(review.Version, review.Consolidation!.Version, Content(s, "Combined result")),
            Token
        );
        review = await service.SubmitConsolidationAsync(
            review.Id,
            new(review.Version, review.Consolidation!.Version),
            Token
        );
        await hr.GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(
                s.Employee,
                new(PerformanceReviewPermissions.IncludeSources, true, 0),
                Token
            );
        await using var employee = fixture.Services(s.Employee, s.Organization);
        var roadmaps = employee.GetRequiredService<IMyRoadmap>();
        var plan = await roadmaps.CreateAsync(Token);
        await roadmaps.SaveAsync(
            plan.Id,
            new(
                plan.Content with
                {
                    Baselines =
                    [
                        new(
                            s.Skill,
                            1,
                            "basic",
                            new(2026, 10, 1),
                            "Previous assessment",
                            "Provisional source"
                        ),
                    ],
                },
                plan.Version
            ),
            Token
        );
        var included = await employee
            .GetRequiredService<IPerformanceReviews>()
            .IncludeSourcesAsync(review.Id, review.Version, Token);
        Assert.Equal(PerformanceReviewState.Consolidating, included.State);
        Assert.Null(included.Consolidation);
        review = await service.GetAsync(review.Id, Token);
        Assert.True(review.Consolidation!.IsStale);
        Assert.Equal(
            original,
            review
                .Contributions.Where(x => x.SubmittedAt != null)
                .Select(x => (x.ParticipantId, x.Version))
                .ToArray()
        );
        review = await service.SaveConsolidationAsync(
            review.Id,
            new(review.Version, review.Consolidation.Version, review.Consolidation.Content),
            Token
        );
        Assert.False(review.Consolidation!.IsStale);
        Assert.Equal("provisional-baseline", Assert.Single(review.Sources).Kind);
    }
}

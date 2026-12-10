using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task ReviewReuse_ProvisionalCarry_RequiresExplicitDeferralAtConsolidation()
    {
        var s = await SetupAsync();
        await using (var employee = fixture.Services(s.Employee, s.Organization))
        {
            var plans = employee.GetRequiredService<IMyRoadmap>();
            var plan = await plans.CreateAsync(Token);
            await plans.SaveAsync(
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
                                new(2026, 1, 1),
                                "Unconfirmed historical rating",
                                "Planning context"
                            ),
                        ],
                    },
                    plan.Version
                ),
                Token
            );
        }

        await using (var hr = fixture.Services(s.Hr, s.Organization))
            await hr.GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(
                    s.Employee,
                    new(PerformanceReviewPermissions.IncludeSources, true, 0),
                    Token
                );
        var review = await StartAsync(s, selfAssessment: true);
        await using (var employee = fixture.Services(s.Employee, s.Organization))
            await employee
                .GetRequiredService<IPerformanceReviews>()
                .IncludeSourcesAsync(review.Id, review.Version, Token);
        review = await GetAsync(s, s.Employee, review.Id);
        var source = Assert.Single(review.Sources, item => item.Kind == "provisional-baseline");
        var carried = new ReviewContributionContent(
            [
                new(
                    s.Skill,
                    ReviewFindingOutcome.NotAssessed,
                    null,
                    "Keep the provisional rating",
                    [],
                    "",
                    ReviewLevelDecision.Retain,
                    ReviewFindingBasis.CarriedForward,
                    source.Id
                ),
            ],
            "Previous context only"
        );
        var self = review.Participants.Single(item => item.Person.UserId == s.Employee);
        review = await SaveAsync(s, s.Employee, review.Id, self.Id, carried);
        await SubmitAsync(s, s.Employee, review, self.Id);
        await AssessAsync(s, review.Id, carried);
        await using var coordinator = fixture.Services(s.Hr, s.Organization);
        var service = coordinator.GetRequiredService<IPerformanceReviews>();
        review = await service.GetAsync(review.Id, Token);
        review = await service.SaveConsolidationAsync(
            review.Id,
            new(review.Version, review.Consolidation!.Version, carried),
            Token
        );
        var error = await Assert.ThrowsAsync<GrowthValidationException>(() =>
            service.SubmitConsolidationAsync(
                review.Id,
                new(review.Version, review.Consolidation!.Version),
                Token
            )
        );
        Assert.Equal("growth.review.deferral-reason-required", error.Code);
        await CloseAsync(
            s,
            review.Id,
            carried with
            {
                Skills =
                [
                    carried.Skills[0] with
                    {
                        DeferralReason =
                            "Independent assessment is still needed; schedule focused follow-up.",
                    },
                ],
            }
        );
        Assert.Empty(
            await coordinator
                .GetRequiredService<IConfirmedSkillLevels>()
                .ListAsync(s.Person.Id, Token)
        );
    }

    [Fact]
    public async Task ReviewDefinitionReads_StoredSourceText_OmittedFromScopeRubricAndPreparerReads()
    {
        var s = await SetupAsync();
        Guid skillId;
        TargetProfileDetail profile;
        await using (var scope = fixture.Services(s.Hr, s.Organization))
        {
            skillId = (await scope.GetRequiredService<ISkills>().GetAsync(s.Skill, Token)).Id;
            var profiles = scope.GetRequiredService<ITargetProfiles>();
            profile = await profiles.CreateAsync(Token);
            profile = await profiles.SaveDraftAsync(
                profile.Slug,
                new(
                    profile.Draft!.Content with
                    {
                        Name = "Senior Engineer",
                        Requirements = [new(s.Skill, 1, "basic")],
                    },
                    profile.Version
                ),
                Token
            );
            profile = await profiles.PublishAsync(profile.Slug, profile.Version, Token);
        }

        await FrameworkSourceProvenance.SetSkillSourceAsync(
            fixture,
            s.Organization,
            skillId,
            1,
            "Imported rubric spreadsheet"
        );
        await FrameworkSourceProvenance.SetProfileSourceAsync(
            fixture,
            s.Organization,
            profile.Id,
            1,
            "Imported job description"
        );
        var review = await StartAsync(s);
        Assert.Equal("Ability", Assert.Single(review.Skills).Rubric.Name);

        var reviews = $"/api/organizations/{s.OrganizationSlug}/growth/performance-reviews";
        using var client = fixture.Client(s.HrSubject);
        foreach (
            var route in new[]
            {
                $"{reviews}/{review.Id}",
                $"{reviews}/framework/skills/{s.Skill}/revisions/1",
                $"{reviews}/framework/profiles/{profile.Slug}/revisions/1",
            }
        )
        {
            var response = await client.GetAsync(route, Token);
            response.EnsureSuccessStatusCode();
            FrameworkSourceProvenance.AssertNoSourceText(
                await response.Content.ReadAsStringAsync(Token),
                route
            );
        }
    }

    [Fact]
    public async Task JobProfiles_DatedAssignments_RetainPublishedRevisionAndRequireSeparateAuthority()
    {
        var s = await SetupAsync();
        await using var scope = fixture.Services(s.Hr, s.Organization);
        var profiles = scope.GetRequiredService<ITargetProfiles>();
        var profile = await profiles.CreateAsync(Token);
        profile = await profiles.SaveDraftAsync(
            profile.Slug,
            new(
                new("Senior Engineer", "Expectations", [new(s.Skill, 1, "basic")]),
                profile.Version
            ),
            Token
        );
        profile = await profiles.PublishAsync(profile.Slug, profile.Version, Token);
        var assignments = scope.GetRequiredService<IPersonJobProfiles>();
        var request = new AssignPersonJobProfile(
            s.Person.Version,
            profile.Slug,
            1,
            "Software Engineer",
            "Senior",
            new(2026, 1, 1),
            null,
            "Record current job expectations"
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            assignments.AssignAsync(s.Person.Slug, request, Token)
        );
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(s.Hr, new(PersonnelPermissions.AssignJobProfile, true, 0), Token);
        var result = await assignments.AssignAsync(s.Person.Slug, request, Token);
        var assigned = Assert.Single(result.Assignments);
        Assert.Equal("Senior Engineer", assigned.Profile.Name);
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            assignments.AssignAsync(s.Person.Slug, request, Token)
        );
        profile = await profiles.ReviseAsync(profile.Slug, profile.Version, Token);
        await profiles.SaveDraftAsync(
            profile.Slug,
            new(profile.Draft!.Content with { Name = "Unpublished replacement" }, profile.Version),
            Token
        );
        var reviews = scope.GetRequiredService<IPerformanceReviews>();
        var options = await reviews.ProfilesAsync(new(), "Senior", Token);
        Assert.Equal("Senior Engineer", Assert.Single(options.Items).Name);
        Assert.Empty((await reviews.ProfilesAsync(new(), "Unpublished", Token)).Items);
        var review = await reviews.CreateAsync(new(s.Person.Slug), Token);
        Assert.Equal(assigned.Profile.Slug, review.Preparation.CurrentProfile!.Slug);
        Assert.Equal(1, review.Preparation.CurrentProfile.Revision);
        var published = await reviews.ProfileAsync(profile.Slug, 1, Token);
        Assert.Equal(s.Skill, Assert.Single(published.Content.Requirements).SkillSlug);
        Assert.Equal(
            new ProfileRequirementDetail(s.Skill, 1, "basic", "Ability", "Demonstrated"),
            Assert.Single(published.Requirements)
        );
        Assert.Empty(
            await scope.GetRequiredService<IConfirmedSkillLevels>().ListAsync(s.Person.Id, Token)
        );
        result = await assignments.EndAsync(
            s.Person.Slug,
            assigned.Id,
            new(result.Version, new(2026, 11, 1), "End this assignment"),
            Token
        );
        Assert.Equal(new DateOnly(2026, 11, 1), Assert.Single(result.Assignments).EndsOn);
        Assert.Empty(
            await scope
                .GetRequiredService<IPersonJobProfileDirectory>()
                .CurrentAsync(s.Person.Id, new(2026, 11, 2), Token)
        );
        var directory = scope.GetRequiredService<IPersonJobProfileDirectory>();
        Assert.Empty(await directory.CurrentAsync(s.Person.Id, new(2025, 12, 31), Token));
        Assert.Equal(
            assigned.Id,
            Assert.Single(await directory.CurrentAsync(s.Person.Id, new(2026, 1, 1), Token)).Id
        );
        Assert.Equal(
            assigned.Id,
            Assert.Single(await directory.CurrentAsync(s.Person.Id, new(2026, 11, 1), Token)).Id
        );
        result = await assignments.AssignAsync(
            s.Person.Slug,
            request with
            {
                ExpectedVersion = result.Version,
                StartsOn = new(2026, 11, 2),
                JobTitle = "Next role",
            },
            Token
        );
        await using (var fresh = fixture.Services(s.Hr, s.Organization))
        {
            var reloaded = await fresh
                .GetRequiredService<IPersonJobProfiles>()
                .GetAsync(s.Person.Slug, Token);
            Assert.Collection(
                reloaded.Assignments,
                first => Assert.Equal("Software Engineer", first.JobTitle),
                second => Assert.Equal("Next role", second.JobTitle)
            );
            var current = await fresh
                .GetRequiredService<IPersonJobProfileDirectory>()
                .CurrentAsync(s.Person.Id, new(2026, 11, 2), Token);
            Assert.Equal(result.Assignments[1].Id, Assert.Single(current).Id);
        }

        Assert.Contains(
            await scope.GetRequiredService<IPeople>().HistoryAsync(s.Person.Slug, Token),
            item => item.Details is PersonJobProfileAssignmentChangedV1
        );
        await using var employee = fixture.Services(s.Employee, s.Organization);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            employee.GetRequiredService<IPersonJobProfiles>().GetAsync(s.Person.Slug, Token)
        );
    }

    [Fact]
    public async Task ReviewReuse_CarryForward_PreservesOfficialAssessmentDateAndRejectsFabricatedReferences()
    {
        var s = await SetupAsync();
        var original = await StartAsync(s);
        await AssessAsync(s, original.Id, Content(s, "Observed ability"));
        original = await CloseAsync(
            s,
            original.Id,
            Content(s, "Approved", ReviewLevelDecision.Confirm)
        );
        var previous = await StandingAsync(s);
        var review = await StartAsync(s);
        var source = Assert.Single(review.Sources, item => item.Kind == "standing");
        var finding = new ReviewSkillFinding(
            s.Skill,
            ReviewFindingOutcome.NotAssessed,
            null,
            "Carry forward the existing result",
            [],
            "",
            ReviewLevelDecision.Retain,
            ReviewFindingBasis.CarriedForward,
            source.Id
        );
        var first = review.Participants.Single(item => item.Person.UserId == s.First);
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            SaveAsync(
                s,
                s.First,
                review.Id,
                first.Id,
                new([finding with { PriorSourceId = Guid.NewGuid() }], "Invalid source")
            )
        );
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            SaveAsync(
                s,
                s.First,
                review.Id,
                first.Id,
                new(
                    [finding with { LevelDecision = ReviewLevelDecision.Confirm }],
                    "Cannot confirm carried work"
                )
            )
        );
        await AssessAsync(s, review.Id, new([finding], "No fresh assessment"));
        review = await CloseAsync(
            s,
            review.Id,
            new([finding], "Prior result retained without a new assessment")
        );
        Assert.Equal(PerformanceReviewState.Closed, review.State);
        var standing = await StandingAsync(s);
        Assert.Equal(previous.ReviewId, standing.ReviewId);
        Assert.Equal(previous.ConfirmedAt, standing.ConfirmedAt);
        var next = await StartAsync(s);
        var nextSource = Assert.Single(next.Sources, item => item.Kind == "standing");
        var reaffirmed = Content(s, "Reassessed: same level") with
        {
            Skills =
            [
                Content(s, "Reassessed: same level").Skills[0] with
                {
                    Basis = ReviewFindingBasis.Reaffirmed,
                    PriorSourceId = nextSource.Id,
                },
            ],
        };
        await AssessAsync(s, next.Id, reaffirmed);
        await CloseAsync(
            s,
            next.Id,
            reaffirmed with
            {
                Skills =
                [
                    reaffirmed.Skills[0] with
                    {
                        LevelDecision = ReviewLevelDecision.Confirm,
                    },
                ],
            }
        );
        Assert.Equal(next.Id, (await StandingAsync(s)).ReviewId);
    }

    [Fact]
    public async Task ReviewReturn_TargetedReason_IsVisibleToRecipientWithoutReleasingPeerFeedback()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s, selfAssessment: true);
        var self = review.Participants.Single(item => item.Person.UserId == s.Employee);
        review = await SaveAsync(s, s.Employee, review.Id, self.Id, Content(s, "My account"));
        await SubmitAsync(s, s.Employee, review, self.Id);
        await AssessAsync(s, review.Id, new([], "Private peer observation"));
        await using (var hr = fixture.Services(s.Hr, s.Organization))
        {
            var reviews = hr.GetRequiredService<IPerformanceReviews>();
            review = await reviews.GetAsync(review.Id, Token);
            await reviews.ReturnAsync(
                review.Id,
                new(review.Version, [self.Id], [s.Skill], "Add the recovery log to this skill"),
                Token
            );
        }

        var employee = await GetAsync(s, s.Employee, review.Id);
        var notice = Assert.Single(employee.History, item => item.Action == "review.work-returned");
        Assert.Equal("Add the recovery log to this skill", notice.Reason);
        Assert.Contains(s.Skill, notice.SkillSlugs!);
        Assert.DoesNotContain(employee.Contributions, item => item.ParticipantId != self.Id);
        var peer = await GetAsync(s, s.First, review.Id);
        Assert.Empty(
            Assert.Single(peer.History, item => item.Action == "review.work-returned").Reason
        );
    }

    [Fact]
    public async Task SelfAssessment_PrepareFromRoadmap_PreservesHumanDraftAndDoesNotAssignProficiency()
    {
        var s = await SetupAsync();
        await using (var hr = fixture.Services(s.Hr, s.Organization))
            await hr.GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(
                    s.Employee,
                    new(PerformanceReviewPermissions.IncludeSources, true, 0),
                    Token
                );
        await using (var employee = fixture.Services(s.Employee, s.Organization))
        {
            var plans = employee.GetRequiredService<IMyRoadmap>();
            var plan = await plans.CreateAsync(Token);
            var objective = await plans.CreateObjectiveAsync(plan.Id, Token);
            await plans.SaveObjectiveAsync(
                objective.Slug,
                new(
                    objective.Content with
                    {
                        Title = "Practice recovery",
                        Activities = "Plan a staging exercise",
                        Requirements = [new(s.Skill, 1, "basic", "practice")],
                        Progress =
                        [
                            new(
                                "notes",
                                new(2026, 11, 1),
                                "Unique recovery experiment notes",
                                [new("Recovery log", null, "Recorded recovery output")]
                            ),
                        ],
                    },
                    objective.Version
                ),
                Token
            );
        }

        var review = await StartAsync(s, selfAssessment: true);
        var self = review.Participants.Single(item => item.Person.UserId == s.Employee);
        await using var owner = fixture.Services(s.Employee, s.Organization);
        var service = owner.GetRequiredService<IPerformanceReviews>();
        review = await service.GetAsync(review.Id, Token);
        self = review.Participants.Single(item => item.Person.UserId == s.Employee);
        review = await service.PrepareSelfAssessmentAsync(
            review.Id,
            self.Id,
            new(review.Version, self.Version),
            Token
        );
        var draft = Assert.Single(review.Contributions, item =>
            item.ParticipantId == self.Id && item.SubmittedAt == null
        );
        var finding = Assert.Single(draft.Content.Skills);
        Assert.Contains("Unique recovery experiment notes", finding.Narrative);
        Assert.Contains("Recorded recovery output", finding.Narrative);
        Assert.Equal(ReviewFindingOutcome.NotAssessed, finding.Outcome);
        Assert.Null(finding.LevelKey);
        Assert.Empty(finding.AssessedPointKeys);
        review = await service.SaveContributionAsync(
            review.Id,
            self.Id,
            new(
                draft.Version,
                draft.Content with
                {
                    Skills = [finding with { Narrative = "Keep my edited narrative" }],
                }
            ),
            Token
        );
        var current = review.Participants.Single(item => item.Id == self.Id);
        review = await service.PrepareSelfAssessmentAsync(
            review.Id,
            self.Id,
            new(review.Version, current.Version),
            Token
        );
        Assert.Equal(
            "Keep my edited narrative",
            Assert
                .Single(
                    review
                        .Contributions.Single(item =>
                            item.ParticipantId == self.Id && item.SubmittedAt == null
                        )
                        .Content.Skills
                )
                .Narrative
        );
        Assert.DoesNotContain(review.Contributions, item => item.ParticipantId != self.Id);
    }
}

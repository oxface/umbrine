using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed partial class GrowthPerformanceReviewTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Unit_MutatingReturnedReviewCollections_PreservesTrackedBusinessState()
    {
        var s = await SetupAsync();
        PerformanceReviewDetail review;
        await using (var scope = fixture.Services(s.Hr, s.Organization))
        {
            var service = scope.GetRequiredService<IPerformanceReviews>();
            review = await service.CreateAsync(new(s.Person.Slug), Token);
            var pointKeys = new[] { "practice" };
            review = await service.SavePreparationAsync(
                review.Id,
                new(
                    review.Preparation with
                    {
                        CoordinatorUserIds = [s.Hr],
                        Skills = [new(s.Skill, 1, "basic", pointKeys)],
                    },
                    review.Version
                ),
                Token
            );

            pointKeys[0] = "changed-request-point";
            ((Guid[])review.Preparation.CoordinatorUserIds)[0] = s.Employee;
            ((string[])Assert.Single(review.Preparation.Skills).PointKeys)[0] =
                "changed-preparation-point";
            ((string[])Assert.Single(review.Skills).PointKeys)[0] = "changed-scope-point";

            var db = scope.GetRequiredService<GrowthDbContext>();
            Assert.False(db.ChangeTracker.HasChanges());
            await using var transaction = await db.Database.BeginTransactionAsync(Token);
            Assert.Equal(0, await db.SaveChangesAsync(Token));
            await transaction.CommitAsync(Token);
        }

        var unchanged = await GetAsync(s, s.Hr, review.Id);
        Assert.Equal(s.Hr, Assert.Single(unchanged.Preparation.CoordinatorUserIds));
        Assert.Equal("practice", Assert.Single(Assert.Single(unchanged.Skills).PointKeys));

        var assessing = await StartAsync(s);
        await using var contributionScope = fixture.Services(s.First, s.Organization);
        var contributionService = contributionScope.GetRequiredService<IPerformanceReviews>();
        assessing = await contributionService.GetAsync(assessing.Id, Token);
        var participant = assessing.Participants.Single(x => x.Person.UserId == s.First);
        var assessedPoints = new[] { "practice" };
        var content = Content(s, "Independent finding") with
        {
            Skills =
            [
                Content(s, "Independent finding").Skills[0] with
                {
                    AssessedPointKeys = assessedPoints,
                },
            ],
        };
        var saved = await contributionService.SaveContributionAsync(
            assessing.Id,
            participant.Id,
            new(participant.Version, content),
            Token
        );
        assessedPoints[0] = "changed-request-point";
        var draft = Assert.Single(saved.Contributions, x => x.SubmittedAt is null);
        ((string[])Assert.Single(draft.Content.Skills).AssessedPointKeys)[0] =
            "changed-response-point";

        var contributionDb = contributionScope.GetRequiredService<GrowthDbContext>();
        Assert.False(contributionDb.ChangeTracker.HasChanges());
        await using (var transaction = await contributionDb.Database.BeginTransactionAsync(Token))
        {
            Assert.Equal(0, await contributionDb.SaveChangesAsync(Token));
            await transaction.CommitAsync(Token);
        }

        var persisted = await GetAsync(s, s.First, assessing.Id);
        var persistedDraft = Assert.Single(persisted.Contributions, x => x.SubmittedAt is null);
        Assert.Equal(
            "practice",
            Assert.Single(Assert.Single(persistedDraft.Content.Skills).AssessedPointKeys)
        );
    }

    [Fact]
    public async Task PerformanceReview_PreparationCatalogue_PagesAndSearchesPublishedRubrics()
    {
        var s = await SetupAsync();
        await using var scope = fixture.Services(s.Hr, s.Organization);
        var skills = scope.GetRequiredService<ISkills>();
        var original = await skills.GetAsync(s.Skill, Token);
        var second = await skills.CreateAsync(Token);
        second = await skills.SaveDraftAsync(
            second.Slug,
            new(original.Published!.Content with { Name = "Aardvark ability" }, second.Version),
            Token
        );
        await skills.PublishAsync(second.Slug, second.Version, Token);
        original = await skills.ReviseAsync(original.Slug, original.Version, Token);
        await skills.SaveDraftAsync(
            original.Slug,
            new(original.Draft!.Content with { Name = "Unpublished rename" }, original.Version),
            Token
        );

        var reviews = scope.GetRequiredService<IPerformanceReviews>();
        var firstPage = await reviews.SkillsAsync(new(0, 1), null, Token);
        Assert.Equal(2, firstPage.TotalCount);
        Assert.Equal(second.Slug, Assert.Single(firstPage.Items).Slug);
        var nextPage = await reviews.SkillsAsync(new(1, 1), null, Token);
        Assert.Equal("Ability", Assert.Single(nextPage.Items).Name);
        var matches = await reviews.SkillsAsync(new(), "Aardvark", Token);
        Assert.Equal(second.Slug, Assert.Single(matches.Items).Slug);
        Assert.Empty((await reviews.SkillsAsync(new(), "Unpublished", Token)).Items);
    }

    [Fact]
    public async Task PerformanceReview_IndependentStages_ReleaseFeedbackOnlyAtClosureAndProjectApprovedLevels()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s, selfAssessment: true);
        var self = review.Participants.Single(x => x.Person.UserId == s.Employee);
        await SaveAsync(s, s.Employee, review.Id, self.Id, Content(s, "Self observation"));
        var employeeDraft = await GetAsync(s, s.Employee, review.Id);
        Assert.DoesNotContain(employeeDraft.Contributions, x => x.ParticipantId != self.Id);
        review = await SubmitAsync(s, s.Employee, employeeDraft, self.Id);
        Assert.Equal("Assessors", review.Stages.Single(x => !x.IsClosed).Name);
        var first = review.Participants.Single(x => x.Person.UserId == s.First);
        var second = review.Participants.Single(x => x.Person.UserId == s.Second);
        await SaveAsync(s, s.First, review.Id, first.Id, Content(s, "First private finding"));
        await SaveAsync(s, s.Second, review.Id, second.Id, Content(s, "Second private finding"));
        var forFirst = await GetAsync(s, s.First, review.Id);
        Assert.Contains(forFirst.Contributions, x => x.ParticipantId == self.Id);
        Assert.DoesNotContain(forFirst.Contributions, x => x.ParticipantId == second.Id);
        await SubmitAsync(s, s.First, forFirst, first.Id);
        var employeeProgress = await GetAsync(s, s.Employee, review.Id);
        Assert.All(employeeProgress.Contributions, x => Assert.Equal(self.Id, x.ParticipantId));
        Assert.Null(employeeProgress.Consolidation);
        var forSecond = await GetAsync(s, s.Second, review.Id);
        Assert.DoesNotContain(forSecond.Contributions, x => x.ParticipantId == first.Id);
        review = await SubmitAsync(s, s.Second, forSecond, second.Id);
        Assert.Equal(PerformanceReviewState.Consolidating, review.State);
        Assert.All((await GetAsync(s, s.Employee, review.Id)).Contributions, x =>
            Assert.Equal(self.Id, x.ParticipantId)
        );
        review = await CloseAsync(
            s,
            review.Id,
            Content(s, "Combined assessment", ReviewLevelDecision.Confirm)
        );
        Assert.Equal(PerformanceReviewState.Closed, review.State);
        var released = await GetAsync(s, s.Employee, review.Id);
        Assert.Contains(released.Contributions, x => x.ParticipantId == first.Id);
        Assert.Contains(released.Contributions, x => x.ParticipantId == second.Id);
        Assert.NotNull(released.Consolidation);
        await using var scope = fixture.Services(s.Hr, s.Organization);
        var standing = Assert.Single(
            await scope.GetRequiredService<IConfirmedSkillLevels>().ListAsync(s.Person.Id, Token)
        );
        Assert.Equal("basic", standing.LevelKey);
        Assert.False(standing.IsWithdrawn);
        var profile = Assert.Single(
            await scope.GetRequiredService<IPeople>().SkillLevelsAsync(s.Person.Slug, Token)
        );
        Assert.Equal(review.Id, profile.ReviewId);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            scope
                .GetRequiredService<IPerformanceReviews>()
                .CancelAsync(review.Id, new(review.Version, "Too late"), Token)
        );
    }

    [Fact]
    public async Task PerformanceReview_NotAssessedAndWithdrawal_PreserveThenClearStandingWithoutResurrectingOlderLevels()
    {
        var s = await SetupAsync();
        var first = await StartAsync(s);
        await AssessAsync(s, first.Id, Content(s, "Demonstrated"));
        await CloseAsync(s, first.Id, Content(s, "Confirmed", ReviewLevelDecision.Confirm));
        var unassessed = await StartAsync(s);
        var deferred = new ReviewContributionContent(
            [
                new(
                    s.Skill,
                    ReviewFindingOutcome.NotAssessed,
                    null,
                    "",
                    [],
                    "No available evidence",
                    ReviewLevelDecision.Retain
                ),
            ],
            "Deferred explicitly"
        );
        await AssessAsync(s, unassessed.Id, deferred);
        await CloseAsync(s, unassessed.Id, deferred);
        Assert.Equal("basic", (await StandingAsync(s)).LevelKey);
        var withdrawal = await StartAsync(s);
        var failed = new ReviewContributionContent(
            [
                new(
                    s.Skill,
                    ReviewFindingOutcome.NotDemonstrated,
                    null,
                    "The ability was tested and not demonstrated",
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
        var cleared = await StandingAsync(s);
        Assert.True(cleared.IsWithdrawn);
        Assert.Null(cleared.LevelKey);
        Assert.Equal(withdrawal.Id, cleared.ReviewId);
        var later = await StartAsync(s);
        await AssessAsync(s, later.Id, Content(s, "Now demonstrated"));
        await CloseAsync(s, later.Id, Content(s, "Reconfirmed", ReviewLevelDecision.Confirm));
        Assert.False((await StandingAsync(s)).IsWithdrawn);
        Assert.Equal("basic", (await StandingAsync(s)).LevelKey);
    }

    [Fact]
    public async Task PerformanceReview_ParallelDrafts_UseIndependentVersionsAndRejectStaleEdits()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s);
        var first = review.Participants.Single(x => x.Person.UserId == s.First);
        var second = review.Participants.Single(x => x.Person.UserId == s.Second);
        var saves = await Task.WhenAll(
            SaveAsync(s, s.First, review.Id, first.Id, Content(s, "First")),
            SaveAsync(s, s.Second, review.Id, second.Id, Content(s, "Second"))
        );
        Assert.All(saves, x => Assert.Equal(review.Version, x.Version));
        await using var staleScope = fixture.Services(s.First, s.Organization);
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            staleScope
                .GetRequiredService<IPerformanceReviews>()
                .SaveContributionAsync(
                    review.Id,
                    first.Id,
                    new(first.Version, Content(s, "Stale")),
                    Token
                )
        );
        await Task.WhenAll(
            saves.Select(
                (draft, index) =>
                    SubmitAsync(
                        s,
                        index == 0 ? s.First : s.Second,
                        draft,
                        index == 0 ? first.Id : second.Id
                    )
            )
        );
        Assert.Equal(
            PerformanceReviewState.Consolidating,
            (await GetAsync(s, s.Hr, review.Id)).State
        );
    }

    [Fact]
    public async Task PerformanceReview_Returns_PreserveSubmissionsAndInvalidateDependentConsolidation()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s);
        await AssessAsync(s, review.Id, Content(s, "Original independent findings"));
        review = await GetAsync(s, s.Hr, review.Id);
        var participant = review.Participants.Single(x => x.Person.UserId == s.First);
        await using (var scope = fixture.Services(s.Hr, s.Organization))
            review = await scope
                .GetRequiredService<IPerformanceReviews>()
                .ReturnAsync(
                    review.Id,
                    new(review.Version, [participant.Id], [s.Skill], "Clarify evidence"),
                    Token
                );
        Assert.Equal(PerformanceReviewState.Assessing, review.State);
        var returned = await GetAsync(s, s.First, review.Id);
        Assert.True(returned.Participants.Single(x => x.Id == participant.Id).AfterDisclosure);
        Assert.Contains(returned.Contributions, x =>
            x.SubmittedAt != null && x.Content.OverallConclusion == "Original independent findings"
        );
        await SaveAsync(
            s,
            s.First,
            review.Id,
            participant.Id,
            Content(s, "Revised after disclosure")
        );
        review = await SubmitAsync(
            s,
            s.First,
            await GetAsync(s, s.First, review.Id),
            participant.Id
        );
        Assert.Equal(PerformanceReviewState.Consolidating, review.State);
        var history = await GetAsync(s, s.First, review.Id);
        Assert.Equal(
            2,
            history.Contributions.Count(x =>
                x.ParticipantId == participant.Id && x.SubmittedAt != null
            )
        );
        Assert.Contains(history.Contributions, x => x.SubmittedAt != null && x.AfterDisclosure);
    }

    [Fact]
    public async Task PerformanceReview_Cancellation_DoesNotReleasePeersOrPublishProposedLevels()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s);
        await AssessAsync(s, review.Id, Content(s, "Private feedback"));
        review = await GetAsync(s, s.Hr, review.Id);
        await using var scope = fixture.Services(s.Hr, s.Organization);
        review = await scope
            .GetRequiredService<IPerformanceReviews>()
            .CancelAsync(review.Id, new(review.Version, "Review no longer needed"), Token);
        Assert.Equal(PerformanceReviewState.Cancelled, review.State);
        Assert.Empty((await GetAsync(s, s.Employee, review.Id)).Contributions);
        Assert.Null((await GetAsync(s, s.Employee, review.Id)).Consolidation);
        Assert.Empty(
            await scope.GetRequiredService<IConfirmedSkillLevels>().ListAsync(s.Person.Id, Token)
        );
    }

    [Fact]
    public async Task PerformanceReview_AssignmentAndPermission_RequireResponsibleHrWithoutTheirOwnPersonnelLink()
    {
        var s = await SetupAsync();
        await using var scope = fixture.Services(s.Hr, s.Organization);
        Assert.Null(
            await scope.GetRequiredService<IPersonnelDirectory>().FindByUserAsync(s.Hr, Token)
        );
        Assert.Single(await scope.GetRequiredService<IPerformanceReviews>().SubjectsAsync(Token));
        await using var other = fixture.Services(s.First, s.Organization);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            other.GetRequiredService<IPerformanceReviews>().CreateAsync(new(s.Person.Slug), Token)
        );
        var review = await StartAsync(s);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(s.First, new(PerformanceReviewPermissions.Contribute, false, 1), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() => GetAsync(s, s.First, review.Id));
    }

    private async Task<Setup> SetupAsync(decimal? requiredXp = null)
    {
        var hrSubject = "ppr-hr-" + Guid.NewGuid();
        var hr = (await fixture.Account(hrSubject)).Id;
        await using var global = fixture.Services(hr, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Performance review", Token);
        await using var scope = fixture.Services(hr, organization.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.LinkAccounts,
                PersonnelPermissions.AssignHr,
                GrowthPermissions.MaintainFramework,
                PerformanceReviewPermissions.Prepare,
                PerformanceReviewPermissions.Consolidate,
                PerformanceReviewPermissions.Approve,
                PerformanceReviewPermissions.ReturnStage,
                PerformanceReviewPermissions.Cancel,
            }
        )
            await grants.ChangeAsync(hr, new(permission, true, 0), Token);
        var employee = await MemberAsync(hr, organization.Id);
        var first = await MemberAsync(hr, organization.Id);
        var second = await MemberAsync(hr, organization.Id);
        await grants.ChangeAsync(employee, new(GrowthPermissions.ManageOwnRoadmap, true, 0), Token);
        foreach (var assessor in new[] { first, second })
            await grants.ChangeAsync(
                assessor,
                new(PerformanceReviewPermissions.Contribute, true, 0),
                Token
            );
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.CreateAsync(new("Reviewed employee", null), Token);
        person = await people.ApplyAsync(person.Slug, person.Version, Token);
        person = await people.LinkAccountAsync(person.Slug, new(employee, person.Version), Token);
        person = await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(hr, true, person.Version),
            Token
        );
        var skills = scope.GetRequiredService<ISkills>();
        var skill = await skills.CreateAsync(Token);
        skill = await skills.SaveDraftAsync(
            skill.Slug,
            new(
                new(
                    "Ability",
                    "Single-level ability",
                    "",
                    [
                        new(
                            "basic",
                            "Demonstrated",
                            "",
                            [new("practice", "Demonstrate this ability", requiredXp)]
                        ),
                    ]
                ),
                skill.Version
            ),
            Token
        );
        await skills.PublishAsync(skill.Slug, skill.Version, Token);
        return new(
            hr,
            employee,
            first,
            second,
            organization.Id,
            person,
            skill.Slug,
            organization.Slug,
            hrSubject
        );
    }

    private async Task<Guid> MemberAsync(Guid hr, Guid organization)
    {
        var user = (await fixture.Account("ppr-member-" + Guid.NewGuid())).Id;
        var email = $"{Guid.NewGuid():N}@example.test";
        await using var admin = fixture.Services(hr, organization);
        var invite = await admin
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, Token);
        await using var recipient = fixture.Services(user, null, email);
        await recipient
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invite.Token, Token);
        return user;
    }

    private async Task<PerformanceReviewDetail> StartAsync(
        Setup s,
        bool selfAssessment = false,
        IReadOnlyList<string>? points = null,
        int revision = 1,
        string levelKey = "basic",
        bool isPartial = false,
        TimeProvider? clock = null
    )
    {
        await using var scope = fixture.Services(s.Hr, s.Organization, clock: clock);
        var service = scope.GetRequiredService<IPerformanceReviews>();
        var review = await service.CreateAsync(new(s.Person.Slug), Token);
        var stages = new List<ReviewStageSetup>();
        if (selfAssessment)
            stages.Add(new("self", "Self-assessment", [new(s.Employee, true)]));
        stages.Add(new("assessors", "Assessors", [new(s.First, true), new(s.Second, true)]));
        review = await service.SavePreparationAsync(
            review.Id,
            new(
                review.Preparation with
                {
                    IsPartial = isPartial,
                    ConsolidatorUserId = s.Hr,
                    ApproverUserId = s.Hr,
                    Stages = stages,
                    Skills = [new(s.Skill, revision, levelKey, points ?? [])],
                },
                review.Version
            ),
            Token
        );
        return await service.InitiateAsync(review.Id, review.Version, Token);
    }

    private async Task<PerformanceReviewDetail> GetAsync(Setup s, Guid actor, Guid id)
    {
        await using var scope = fixture.Services(actor, s.Organization);
        return await scope.GetRequiredService<IPerformanceReviews>().GetAsync(id, Token);
    }

    private async Task<PerformanceReviewDetail> SaveAsync(
        Setup s,
        Guid actor,
        Guid id,
        Guid participantId,
        ReviewContributionContent content
    )
    {
        await using var scope = fixture.Services(actor, s.Organization);
        var service = scope.GetRequiredService<IPerformanceReviews>();
        var review = await service.GetAsync(id, Token);
        return await service.SaveContributionAsync(
            id,
            participantId,
            new(review.Participants.Single(x => x.Id == participantId).Version, content),
            Token
        );
    }

    private async Task<PerformanceReviewDetail> SubmitAsync(
        Setup s,
        Guid actor,
        PerformanceReviewDetail review,
        Guid participantId
    )
    {
        await using var scope = fixture.Services(actor, s.Organization);
        return await scope
            .GetRequiredService<IPerformanceReviews>()
            .SubmitContributionAsync(
                review.Id,
                participantId,
                new(review.Version, review.Participants.Single(x => x.Id == participantId).Version),
                Token
            );
    }

    private async Task AssessAsync(Setup s, Guid id, ReviewContributionContent content)
    {
        foreach (var user in new[] { s.First, s.Second })
        {
            var review = await GetAsync(s, user, id);
            var p = review.Participants.Single(x => x.Person.UserId == user);
            review = await SaveAsync(s, user, id, p.Id, content);
            await SubmitAsync(s, user, review, p.Id);
        }
    }

    private async Task<PerformanceReviewDetail> CloseAsync(
        Setup s,
        Guid id,
        ReviewContributionContent content,
        TimeProvider? clock = null
    )
    {
        await using var scope = fixture.Services(s.Hr, s.Organization, clock: clock);
        var service = scope.GetRequiredService<IPerformanceReviews>();
        var review = await service.GetAsync(id, Token);
        review = await service.SaveConsolidationAsync(
            id,
            new(review.Version, review.Consolidation!.Version, content),
            Token
        );
        review = await service.SubmitConsolidationAsync(
            id,
            new(review.Version, review.Consolidation!.Version),
            Token
        );
        return await service.DecideAsync(
            id,
            new(review.Version, review.Consolidation!.Version, true, ""),
            Token
        );
    }

    private static ReviewContributionContent Content(
        Setup s,
        string text,
        ReviewLevelDecision decision = ReviewLevelDecision.Retain
    ) =>
        new(
            [
                new(
                    s.Skill,
                    ReviewFindingOutcome.Demonstrated,
                    "basic",
                    text,
                    ["practice"],
                    "",
                    decision
                ),
            ],
            text
        );

    private async Task<ConfirmedSkillLevel> StandingAsync(Setup s)
    {
        await using var scope = fixture.Services(s.Hr, s.Organization);
        return Assert.Single(
            await scope.GetRequiredService<IConfirmedSkillLevels>().ListAsync(s.Person.Id, Token)
        );
    }

    private sealed record Setup(
        Guid Hr,
        Guid Employee,
        Guid First,
        Guid Second,
        Guid Organization,
        PersonDetail Person,
        string Skill,
        string OrganizationSlug,
        string HrSubject
    );
}

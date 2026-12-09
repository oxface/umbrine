using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthObjectiveReviewTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Unit_AcceptedUnchangedFindings_CarryCoverageAcrossObjectiveAgreementChanges(
        bool changeActivities,
        bool agreeAgain
    )
    {
        var s = await SetupAsync();
        var agreed = await AgreeAsync(s);
        var submitted = await SubmitAsync(s, agreed, "Theory and practical observations");
        var returned = await DecideAsync(
            s,
            s.Reviewer,
            submitted,
            false,
            [
                Finding(s, "theory", "Explained rollback", "note:0") with
                {
                    EvidenceKeys = ["claim", "note:notes", "note:0"],
                },
                Finding(s, "practical", "Demonstrated rollback", "note:0"),
            ],
            []
        );
        await using (var employee = fixture.Services(s.Owner, s.Organization.Id))
        {
            var roadmap = employee.GetRequiredService<IMyRoadmap>();
            var objective = await roadmap.GetObjectiveAsync(s.Objective.Slug, Token);
            var edited = await roadmap.SaveObjectiveAsync(
                objective.Slug,
                new(
                    objective.Content with
                    {
                        Activities = changeActivities
                            ? objective.Content.Activities + "\nAdd another practical exercise"
                            : objective.Content.Activities,
                        Progress =
                        [
                            new(
                                "note",
                                new(2026, 11, 1),
                                "Later corrected notes",
                                [new("Explanation", null, "later corrected evidence")]
                            ),
                        ],
                    },
                    objective.Version
                ),
                Token
            );
            s = s with { Objective = edited };
        }

        if (!changeActivities)
        {
            var revised = await SubmitAsync(s, returned, "Later completion description");
            await DecideAsync(
                s,
                s.Reviewer,
                revised,
                true,
                [],
                returned.Decisions.Single().Findings.Select(finding => finding.Id).ToArray()
            );
        }
        else if (agreeAgain)
        {
            var newAgreement = await AgreeAsync(s);
            Assert.NotEqual(agreed.CurrentAgreementId, newAgreement.CurrentAgreementId);
        }
        else
        {
            await using var employee = fixture.Services(s.Owner, s.Organization.Id);
            Assert.Null(
                (
                    await employee
                        .GetRequiredService<IMyObjectiveReviews>()
                        .GetAsync(s.Objective.Slug, Token)
                ).CurrentAgreementId
            );
        }

        await using var owner = fixture.Services(s.Owner, s.Organization.Id);
        var grants = owner.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.AssignHr,
                PerformanceReviewPermissions.Prepare,
                PerformanceReviewPermissions.Contribute,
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
        var review = await prepare.CreateAsync(new(person.Slug), Token);
        review = await prepare.SavePreparationAsync(
            review.Id,
            new(
                review.Preparation with
                {
                    ConsolidatorUserId = s.Reviewer,
                    ApproverUserId = s.Reviewer,
                    Stages =
                    [
                        new("self", "Self-assessment", [new(s.Owner, true)]),
                        new("assessment", "Independent assessment", [new(s.Reviewer, true)]),
                    ],
                    Skills = [new(s.SkillSlug, 1, "basic", [])],
                },
                review.Version
            ),
            Token
        );
        review = await prepare.InitiateAsync(review.Id, review.Version, Token);

        // The initiating HR is not a roadmap reader, so the employee includes their own accepted work.
        review = await own.IncludeSourcesAsync(review.Id, review.Version, Token);
        Assert.Equal(2, review.Sources.Count(x => x.Kind == "roadmap-finding"));
        var theory = Assert.Single(review.Sources, source => source.PointKey == "theory");
        var originalDecision = Assert.Single(returned.Decisions);
        Assert.Equal(1, theory.Revision);
        Assert.Equal(originalDecision.DecidedBy.DisplayName, theory.Author);
        Assert.Equal(originalDecision.DecidedAt, theory.AssessedAt);
        var theoryNotes = Assert.Single(theory.Evidence, entry => entry.Key == "note");
        Assert.Equal("Written explanation", theoryNotes.Notes);
        Assert.Equal("original evidence", Assert.Single(theoryNotes.Evidence).SuppliedText);
        Assert.Equal(
            "Theory and practical observations",
            Assert.Single(theory.Evidence, entry => entry.Key == "claim").Notes
        );
        var practical = Assert.Single(review.Sources, source => source.PointKey == "practical");
        var practicalEvidence = Assert.Single(practical.Evidence);
        Assert.Empty(practicalEvidence.Notes);
        Assert.Equal("original evidence", Assert.Single(practicalEvidence.Evidence).SuppliedText);

        var self = review.Participants.Single(item => item.Person.UserId == s.Owner);
        review = await own.PrepareSelfAssessmentAsync(
            review.Id,
            self.Id,
            new(review.Version, self.Version),
            Token
        );
        var selfDraft = Assert.Single(review.Contributions, item =>
            item.ParticipantId == self.Id && item.SubmittedAt == null
        );
        var narrative = Assert.Single(selfDraft.Content.Skills).Narrative;
        Assert.Contains("Explained rollback", narrative);
        Assert.Contains("Demonstrated rollback", narrative);
        review = await own.SaveContributionAsync(
            review.Id,
            self.Id,
            new(
                selfDraft.Version,
                selfDraft.Content with
                {
                    OverallConclusion = "Reuse the accepted objective work",
                }
            ),
            Token
        );
        review = await own.SubmitContributionAsync(
            review.Id,
            self.Id,
            new(review.Version, review.Participants.Single(item => item.Id == self.Id).Version),
            Token
        );

        await using var reviewer = fixture.Services(s.Reviewer, s.Organization.Id);
        var service = reviewer.GetRequiredService<IPerformanceReviews>();
        review = await service.GetAsync(review.Id, Token);
        var participant = review.Participants.Single(item => item.Person.UserId == s.Reviewer);
        review = await service.SaveContributionAsync(
            review.Id,
            participant.Id,
            new(
                participant.Version,
                new([], "Use the unchanged accepted findings; no new observations")
            ),
            Token
        );
        review = await service.SubmitContributionAsync(
            review.Id,
            participant.Id,
            new(
                review.Version,
                review.Participants.Single(item => item.Id == participant.Id).Version
            ),
            Token
        );
        review = await service.SaveConsolidationAsync(
            review.Id,
            new(
                review.Version,
                review.Consolidation!.Version,
                new(
                    [
                        new(
                            s.SkillSlug,
                            ReviewFindingOutcome.Demonstrated,
                            "basic",
                            "Carried human findings cover the unchanged requirements",
                            [],
                            "",
                            ReviewLevelDecision.Confirm
                        ),
                    ],
                    "Confirm the full level using the retained human evidence"
                )
            ),
            Token
        );
        review = await service.SubmitConsolidationAsync(
            review.Id,
            new(review.Version, review.Consolidation!.Version),
            Token
        );
        review = await service.DecideAsync(
            review.Id,
            new(review.Version, review.Consolidation!.Version, true, ""),
            Token
        );
        Assert.Equal(PerformanceReviewState.Closed, review.State);
        Assert.Equal(
            "basic",
            Assert
                .Single(
                    await owner
                        .GetRequiredService<IConfirmedSkillLevels>()
                        .ListAsync(person.Id, Token)
                )
                .LevelKey
        );
    }
}

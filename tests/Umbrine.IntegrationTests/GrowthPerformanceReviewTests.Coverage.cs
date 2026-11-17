using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_ReturnedSelfCoverage_WaitsForRevisedSubmissionDisclosure()
    {
        var s = await SetupAsync();
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var review = await StartAsync(s, selfAssessment: true);
        var self = review.Participants.Single(x => x.Person.UserId == s.Employee);
        review = await SaveAsync(s, s.Employee, review.Id, self.Id, Content(s, "Original account"));
        await using var employee = fixture.Services(s.Employee, s.Organization);
        var assistant = employee.GetRequiredService<IPerformanceReviewAssistance>();
        var check = await assistant.GenerateAsync(
            review.Id,
            new(ReviewAssistanceKind.SelfCoverage, self.Id, "Check my account", review.Version),
            Token
        );
        review = await assistant.AdoptAsync(
            review.Id,
            check.Id,
            new(check.Version, review.Version),
            Token
        );
        var originalReport = Assert.Single(review.CoverageReports!).Id;
        review = await SubmitAsync(s, s.Employee, review, self.Id);
        Assert.Equal(
            originalReport,
            Assert.Single((await GetAsync(s, s.First, review.Id)).CoverageReports!).Id
        );

        await using var hr = fixture.Services(s.Hr, s.Organization);
        var reviews = hr.GetRequiredService<IPerformanceReviews>();
        review = await reviews.ReturnAsync(
            review.Id,
            new(review.Version, [self.Id], [s.Skill], "Clarify this work"),
            Token
        );
        review = await SaveAsync(
            s,
            s.Employee,
            review.Id,
            self.Id,
            Content(s, "Private revised account")
        );
        check = await assistant.GenerateAsync(
            review.Id,
            new(
                ReviewAssistanceKind.SelfCoverage,
                self.Id,
                "Check revised account",
                review.Version
            ),
            Token
        );
        review = await assistant.AdoptAsync(
            review.Id,
            check.Id,
            new(check.Version, review.Version),
            Token
        );
        Assert.Equal(2, review.CoverageReports!.Count);
        var assessor = await GetAsync(s, s.First, review.Id);
        Assert.Equal(originalReport, Assert.Single(assessor.CoverageReports!).Id);
        Assert.DoesNotContain("Private revised account", JsonSerializer.Serialize(assessor));

        // An additional save makes the report outdated, but it remains attached to this revision's release.
        review = await SaveAsync(
            s,
            s.Employee,
            review.Id,
            self.Id,
            Content(s, "Final revised account")
        );
        review = await SubmitAsync(s, s.Employee, review, self.Id);
        assessor = await GetAsync(s, s.First, review.Id);
        Assert.Equal(2, assessor.CoverageReports!.Count);
        Assert.Contains(
            "Private revised account",
            JsonSerializer.Serialize(assessor.CoverageReports)
        );
        Assert.All(assessor.CoverageReports!, report => Assert.True(report.IsOutdated));
    }

    [Fact]
    public async Task ReviewCoverage_PrivateSelfCheckAndExplicitAttachment_RetainsStagePrivacyAndNeverSubmits()
    {
        var s = await SetupAsync();
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var review = await StartAsync(s, selfAssessment: true);
        var self = review.Participants.Single(x => x.Person.UserId == s.Employee);
        await SaveAsync(
            s,
            s.Employee,
            review.Id,
            self.Id,
            Content(s, "Employee account of practical work")
        );
        await using var employee = fixture.Services(s.Employee, s.Organization);
        var assistant = employee.GetRequiredService<IPerformanceReviewAssistance>();
        var conversation = await assistant.GenerateAsync(
            review.Id,
            new(
                ReviewAssistanceKind.SelfCoverage,
                self.Id,
                "Private instruction; do not publish this conversation",
                review.Version
            ),
            Token
        );
        Assert.NotNull(conversation.Proposal!.Coverage);
        Assert.Null(conversation.Proposal.Contribution);
        Assert.Empty((await GetAsync(s, s.First, review.Id)).CoverageReports!);
        var calls = fixture.InferenceClients.Calls;
        review = await assistant.AdoptAsync(
            review.Id,
            conversation.Id,
            new(conversation.Version, review.Version),
            Token
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
        Assert.False(review.Participants.Single(x => x.Id == self.Id).Submitted);
        Assert.Single(review.CoverageReports!);
        Assert.Empty((await GetAsync(s, s.First, review.Id)).CoverageReports!);
        review = await SubmitAsync(s, s.Employee, review, self.Id);
        var visible = await GetAsync(s, s.First, review.Id);
        Assert.Single(visible.CoverageReports!);
        Assert.DoesNotContain("Private instruction", JsonSerializer.Serialize(visible));
        Assert.Empty(
            await employee.GetRequiredService<IConfirmedSkillLevels>().ListAsync(s.Person.Id, Token)
        );
    }

    [Fact]
    public async Task ReviewCoverage_ChangedSavedAssessment_RejectsStaleAttachmentAndMarksRetainedReportOutdated()
    {
        var s = await SetupAsync();
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var review = await StartAsync(s, selfAssessment: true);
        var self = review.Participants.Single(x => x.Person.UserId == s.Employee);
        await SaveAsync(s, s.Employee, review.Id, self.Id, Content(s, "First account"));
        await using var employee = fixture.Services(s.Employee, s.Organization);
        var assistant = employee.GetRequiredService<IPerformanceReviewAssistance>();
        var conversation = await assistant.GenerateAsync(
            review.Id,
            new(
                ReviewAssistanceKind.SelfCoverage,
                self.Id,
                "Check written coverage",
                review.Version
            ),
            Token
        );
        review = await assistant.AdoptAsync(
            review.Id,
            conversation.Id,
            new(conversation.Version, review.Version),
            Token
        );
        await SaveAsync(s, s.Employee, review.Id, self.Id, Content(s, "Changed account"));
        Assert.True(
            Assert.Single((await GetAsync(s, s.Employee, review.Id)).CoverageReports!).IsOutdated
        );
        conversation = await assistant.GenerateAsync(
            review.Id,
            new(ReviewAssistanceKind.SelfCoverage, self.Id, "Check again", review.Version),
            Token
        );
        await SaveAsync(s, s.Employee, review.Id, self.Id, Content(s, "Later account"));
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            assistant.AdoptAsync(
                review.Id,
                conversation.Id,
                new(conversation.Version, review.Version),
                Token
            )
        );
    }

    [Fact]
    public async Task ReviewCoverage_ConsolidationCheck_StaysAdvisoryAndDoesNotDiscloseFeedbackToEmployee()
    {
        var s = await SetupAsync();
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var review = await StartAsync(s);
        await AssessAsync(s, review.Id, Content(s, "Observed practical work"));
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var reviews = hr.GetRequiredService<IPerformanceReviews>();
        review = await reviews.GetAsync(review.Id, Token);
        review = await reviews.SaveConsolidationAsync(
            review.Id,
            new(review.Version, review.Consolidation!.Version, Content(s, "Combined evidence")),
            Token
        );
        var assistant = hr.GetRequiredService<IPerformanceReviewAssistance>();
        var check = await assistant.GenerateAsync(
            review.Id,
            new(
                ReviewAssistanceKind.ConsolidationCoverage,
                null,
                "Check coverage and contradictions",
                review.Version
            ),
            Token
        );
        review = await assistant.AdoptAsync(
            review.Id,
            check.Id,
            new(check.Version, review.Version),
            Token
        );
        Assert.Equal(PerformanceReviewState.Consolidating, review.State);
        Assert.Single(review.CoverageReports!);
        Assert.Empty((await GetAsync(s, s.Employee, review.Id)).CoverageReports!);
        await using var assessor = fixture.Services(s.First, s.Organization);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            assessor
                .GetRequiredService<IPerformanceReviewAssistance>()
                .GenerateAsync(
                    review.Id,
                    new(
                        ReviewAssistanceKind.SelfCoverage,
                        review.Participants[0].Id,
                        "Forbidden",
                        review.Version
                    ),
                    Token
                )
        );
        review = await CloseAsync(s, review.Id, Content(s, "Combined evidence"));
        Assert.Single((await GetAsync(s, s.Employee, review.Id)).CoverageReports!);
    }

    [Fact]
    public async Task PerformanceReview_BulkExperienceProposals_UsesPinnedSourcesAndPreservesHumanFindings()
    {
        var s = await SetupAsync();
        await using var hr = fixture.Services(s.Hr, s.Organization);
        await hr.GetRequiredService<IExperiencePolicies>()
            .ApplyAsync(new(0, 6, "Six active months per XP"), Token);
        await ExperienceAsync(s);
        var review = await StartAsync(s);
        var reviews = hr.GetRequiredService<IPerformanceReviews>();
        await using var employee = fixture.Services(s.Employee, s.Organization);
        var own = employee.GetRequiredService<IPerformanceReviews>();
        await IncludeExperienceAsync(s, review.Id);
        await AssessAsync(s, review.Id, Content(s, "Observed practical work"));
        review = await reviews.GetAsync(review.Id, Token);
        review = await reviews.SaveConsolidationAsync(
            review.Id,
            new(
                review.Version,
                review.Consolidation!.Version,
                Content(s, "Keep this human narrative")
            ),
            Token
        );
        var proposals = await reviews.RecordedWorkAsync(review.Id, Token);
        Assert.Equal(1, Assert.Single(proposals.Experience).Xp);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            own.ApplyExperienceProposalsAsync(
                review.Id,
                new(review.Version, review.Consolidation!.Version, proposals.SourceKey, [s.Skill]),
                Token
            )
        );
        await Assert.ThrowsAsync<GrowthConflictException>(() =>
            reviews.ApplyExperienceProposalsAsync(
                review.Id,
                new(review.Version, review.Consolidation!.Version, "stale", [s.Skill]),
                Token
            )
        );
        review = await reviews.ApplyExperienceProposalsAsync(
            review.Id,
            new(review.Version, review.Consolidation!.Version, proposals.SourceKey, [s.Skill]),
            Token
        );
        Assert.Equal(
            "Keep this human narrative",
            Assert.Single(review.Consolidation!.Content.Skills).Narrative
        );
        Assert.NotNull(Assert.Single(review.Consolidation.Content.Skills).ExperienceConfirmation);
        Assert.Equal(1, Assert.Single(review.ExperienceResults!).Xp);
        Assert.Empty(
            (
                await employee
                    .GetRequiredService<IPracticalExperience>()
                    .WorkspaceAsync(null, Token)
            ).Confirmed
        );
    }

    [Fact]
    public async Task ReviewCoverage_CombinedReadPermissionsRevoked_HidesPreviouslyOwnedConsolidationReport()
    {
        var s = await SetupAsync();
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var review = await StartAsync(s);
        await AssessAsync(s, review.Id, Content(s, "Observed work"));
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var reviews = hr.GetRequiredService<IPerformanceReviews>();
        review = await reviews.GetAsync(review.Id, Token);
        var assistant = hr.GetRequiredService<IPerformanceReviewAssistance>();
        var check = await assistant.GenerateAsync(
            review.Id,
            new(
                ReviewAssistanceKind.ConsolidationCoverage,
                null,
                "Check result coverage",
                review.Version
            ),
            Token
        );
        review = await assistant.AdoptAsync(
            review.Id,
            check.Id,
            new(check.Version, review.Version),
            Token
        );
        Assert.Single(review.CoverageReports!);
        var grants = hr.GetRequiredService<IBusinessPermissions>();
        var administration = await grants.GetAdministrationAsync(Token);
        foreach (
            var permission in new[]
            {
                PerformanceReviewPermissions.Consolidate,
                PerformanceReviewPermissions.Approve,
            }
        )
        {
            var grant = administration.Grants.Single(x =>
                x.UserId == s.Hr && x.Permission == permission
            );
            await grants.ChangeAsync(s.Hr, new(permission, false, grant.Version), Token);
        }

        await using var changed = fixture.Services(s.Hr, s.Organization);
        Assert.Empty(
            (
                await changed.GetRequiredService<IPerformanceReviews>().GetAsync(review.Id, Token)
            ).CoverageReports!
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            changed
                .GetRequiredService<IPerformanceReviewAssistance>()
                .LatestAsync(review.Id, ReviewAssistanceKind.ConsolidationCoverage, null, Token)
        );
    }
}

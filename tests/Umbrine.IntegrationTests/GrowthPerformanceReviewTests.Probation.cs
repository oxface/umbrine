using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_ProbationSupportingReview_ConfirmsSkillAndRequiresSeparateAssignedHrOutcome()
    {
        var s = await SetupAsync();
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var cases = hr.GetRequiredService<IProbations>();
        var growth = hr.GetRequiredService<IPerformanceReviews>();
        var profiles = hr.GetRequiredService<ITargetProfiles>();
        var profile = await profiles.CreateAsync(Token);
        profile = await profiles.SaveDraftAsync(
            profile.Slug,
            new(new("Engineer", "", "", [new(s.Skill, 1, "basic")]), profile.Version),
            Token
        );
        profile = await profiles.PublishAsync(profile.Slug, profile.Version, Token);

        var prior = await StartAsync(s);
        await AssessAsync(s, prior.Id, Content(s, "Observed a previous rollback exercise"));
        await CloseAsync(
            s,
            prior.Id,
            Content(s, "Prior rollback standing", ReviewLevelDecision.Confirm)
        );

        var preset = await CreateProbationPresetAsync(s, profile.Slug);
        var start = new DateOnly(2026, 9, 1);
        var item = await cases.ApplyPresetAsync(
            new(s.Person.Slug, preset.Id, preset.Version, start, s.First),
            Token
        );
        Assert.Equal(new(2026, 11, 30), item.Case.EndOn);
        Assert.Equal(new(2026, 9, 30), Assert.Single(item.CheckIns).On);
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            cases.ApplyPresetAsync(
                new(s.Person.Slug, preset.Id, preset.Version, start, s.First),
                Token
            )
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            cases.SavePresetAsync(preset.Id, new(null!, preset.Version), Token)
        );
        var laterPlan = preset.Settings.Plan with
        {
            CheckIns = [new("Second check-in", 60), new("First check-in", 20)],
        };
        var laterPreset = await cases.SavePresetAsync(
            preset.Id,
            new(preset.Settings with { Name = "Later revision", Plan = laterPlan }, preset.Version),
            Token
        );
        var stored = Assert.Single(await cases.ListPresetsAsync(Token));
        Assert.Equal(laterPreset.Version, stored.Version);
        Assert.Equal(laterPlan.CheckIns, stored.Settings.Plan.CheckIns);
        var setup = item.Hr!.Setup;
        item = await cases.SaveSetupAsync(
            item.Case.Id,
            new(
                setup with
                {
                    HrNotes = "Private succession notes",
                    ConsolidatorUserId = s.Hr,
                    ApproverUserId = s.Hr,
                    Plan = setup.Plan with
                    {
                        Review = setup.Plan.Review with { DueOffsetDays = -2 },
                    },
                },
                item.Version
            ),
            Token
        );
        Assert.Equal(preset.Settings.Name, item.Hr!.AppliedPreset.Settings.Name);
        Assert.Equal(0, item.Hr.AppliedPreset.Settings.Plan.Review.DueOffsetDays);
        Assert.Equal(new(2026, 11, 28), item.Hr.ReviewDueOn);

        await using var employee = fixture.Services(s.Employee, s.Organization);
        var ownCases = employee.GetRequiredService<IProbations>();
        var own = await ownCases.GetAsync(item.Case.Id, Token);
        Assert.True(own.Case.IsOwnCase);
        Assert.Null(own.Hr);
        Assert.All(own.History, x => Assert.Null(x.Setup));
        Assert.DoesNotContain(own.History, x => x.Action == "probation.setup-revised");
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            ownCases.PrepareReviewAsync(own.Case.Id, new(own.Version), Token)
        );
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            ownCases.ContributeAsync(
                own.Case.Id,
                new("", "javascript:alert(1)", own.Version),
                Token
            )
        );
        own = await ownCases.ContributeAsync(
            own.Case.Id,
            new("Practiced rollback", "https://example.test/record", own.Version),
            Token
        );
        Assert.Equal("Practiced rollback", own.History[^1].Note);

        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            cases.PrepareReviewAsync(item.Case.Id, new(item.Version), Token)
        );
        var handoffs = await Task.WhenAll(
            PrepareProbationAsync(s, item.Case.Id, own.Version),
            PrepareProbationAsync(s, item.Case.Id, own.Version)
        );
        var handoffId = Assert.IsType<Guid>(handoffs[0].ReviewId);
        Assert.All(handoffs, handoff => Assert.Equal(handoffId, handoff.ReviewId));
        Assert.Equal(
            handoffId,
            Assert
                .Single(
                    (await growth.ListAsync(new(), Token)).Items,
                    x => x.Title.StartsWith("Probation assessment", StringComparison.Ordinal)
                )
                .Id
        );
        Assert.Null((await ownCases.GetAsync(item.Case.Id, Token)).ReviewId);
        var employeeGrowth = employee.GetRequiredService<IPerformanceReviews>();
        Assert.DoesNotContain(
            (await employeeGrowth.ListAsync(new(), Token)).Items,
            x => x.Id == handoffId
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            employeeGrowth.GetAsync(handoffId, Token)
        );
        var review = await growth.GetAsync(handoffId, Token);
        Assert.Equal(PerformanceReviewState.Draft, review.State);
        Assert.Equal(new(2026, 11, 28), review.Preparation.DueOn);
        Assert.Collection(
            review.Stages,
            x => Assert.Equal("Self-assessment", x.Name),
            x => Assert.Equal("Mentor assessment", x.Name)
        );
        Assert.Equal(s.Skill, Assert.Single(review.Skills).SkillSlug);
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            cases.DecideAsync(
                item.Case.Id,
                new(ProbationOutcome.Successful, "Premature", handoffs[0].Version),
                Token
            )
        );

        review = await growth.SavePreparationAsync(
            review.Id,
            new(
                review.Preparation with
                {
                    Title = "Probation rollback assessment",
                },
                review.Version
            ),
            Token
        );
        await fixture.SetInferenceLimit(s.Organization.ToString("D"), 1000, 100000000);
        var assistant = hr.GetRequiredService<IPerformanceReviewAssistance>();
        var proposal = await assistant.GenerateAsync(
            review.Id,
            new(
                ReviewAssistanceKind.Preparation,
                null,
                "Review the proposed scope and schedule",
                review.Version
            ),
            Token
        );
        Assert.NotNull(proposal.Proposal?.Preparation);
        review = await assistant.AdoptAsync(
            review.Id,
            proposal.Id,
            new(proposal.Version, review.Version),
            Token
        );
        Assert.Equal(PerformanceReviewState.Draft, review.State);
        Assert.Equal(new(2026, 11, 28), review.Preparation.DueOn);

        review = await growth.InitiateAsync(review.Id, review.Version, Token);
        Assert.Contains(
            review.Sources,
            source => source.Kind == "standing" && source.ScopeKey == prior.Id.ToString("D")
        );
        foreach (var actor in new[] { s.Employee, s.First })
        {
            var participant = review.Participants.Single(x => x.Person.UserId == actor);
            review = await SaveAsync(
                s,
                actor,
                review.Id,
                participant.Id,
                Content(
                    s,
                    actor == s.Employee ? "Employee reflection" : "Private mentor observation"
                )
            );
            review = await SubmitAsync(s, actor, review, participant.Id);
        }

        Assert.DoesNotContain(
            (await GetAsync(s, s.Employee, review.Id)).Contributions,
            x => x.Content.OverallConclusion == "Private mentor observation"
        );
        var mentor = review.Participants.Single(x => x.Person.UserId == s.First);
        review = await growth.ReturnAsync(
            review.Id,
            new(review.Version, [mentor.Id], [s.Skill], "Confirm the rollback sequence"),
            Token
        );
        Assert.Equal(PerformanceReviewState.Assessing, review.State);
        review = await SaveAsync(
            s,
            s.First,
            review.Id,
            mentor.Id,
            Content(s, "Revised mentor observation")
        );
        await SubmitAsync(s, s.First, review, mentor.Id);

        review = await CloseAsync(
            s,
            review.Id,
            Content(s, "Confirmed rollback ability", ReviewLevelDecision.Confirm)
        );
        Assert.Equal(PerformanceReviewState.Closed, review.State);
        Assert.Equal(review.Id, (await StandingAsync(s)).ReviewId);
        Assert.Contains(
            (await GetAsync(s, s.Employee, review.Id)).Contributions,
            x => x.Content.OverallConclusion == "Private mentor observation"
        );
        var awaiting = await cases.GetAsync(item.Case.Id, Token);
        Assert.True(awaiting.AwaitingPersonnelDecision);
        Assert.Equal(ProbationState.Active, awaiting.Case.State);
        Assert.Null(awaiting.Case.Outcome);
        Assert.Equal(handoffs[0].Version, awaiting.Version);
        var hrNotices = hr.GetRequiredService<IMyProbationNotifications>();
        var employeeNotices = employee.GetRequiredService<IMyProbationNotifications>();
        var readyNotice = Assert.Single(await hrNotices.ListCurrentAsync(Token));
        Assert.Equal(ProbationNotificationKind.DecisionReady, readyNotice.Key.Kind);
        Assert.Equal(item.Case.Id, readyNotice.Key.CaseId);
        Assert.NotNull(readyNotice.ActivityAt);
        Assert.Empty(await employeeNotices.ListCurrentAsync(Token));
        await Assert.ThrowsAsync<ProbationNotFoundException>(() =>
            employeeNotices.MarkReadAsync(readyNotice.Key, Token)
        );

        var extended = await cases.ExtendAsync(
            item.Case.Id,
            new(new(2026, 12, 31), "Additional practice", awaiting.Version),
            Token
        );
        Assert.Equal(new(2026, 11, 30), extended.OriginalEndOn);
        var employeeExtension = await ownCases.GetAsync(item.Case.Id, Token);
        Assert.Equal(new(2026, 12, 31), employeeExtension.Case.EndOn);
        Assert.Equal("Additional practice", employeeExtension.History[^1].Note);
        var extensionNotice = Assert.Single(await employeeNotices.ListCurrentAsync(Token));
        Assert.Equal(ProbationNotificationKind.Extended, extensionNotice.Key.Kind);
        Assert.Equal(extended.Case.EndOn, extensionNotice.EndOn);
        Assert.Equal(readyNotice.Key, Assert.Single(await hrNotices.ListCurrentAsync(Token)).Key);

        Assert.Equal(review.Version, (await growth.GetAsync(review.Id, Token)).Version);

        // The outcome requires Personnel authority and assignment even if Growth was approved.
        var grants = hr.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(s.Hr, new(ProbationPermissions.Decide, false, 1), Token);
        Assert.Empty(await hrNotices.ListCurrentAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            cases.DecideAsync(
                item.Case.Id,
                new(ProbationOutcome.Successful, "No grant", extended.Version),
                Token
            )
        );
        await grants.ChangeAsync(s.Hr, new(ProbationPermissions.Decide, true, 2), Token);
        await grants.ChangeAsync(s.Hr, new(PerformanceReviewPermissions.Prepare, false, 1), Token);
        var done = await cases.DecideAsync(
            item.Case.Id,
            new(ProbationOutcome.Successful, "Successful after assessment", extended.Version),
            Token
        );
        Assert.Equal(ProbationState.Completed, done.Case.State);
        Assert.False(done.AwaitingPersonnelDecision);
        Assert.Empty(await hrNotices.ListCurrentAsync(Token));
        var outcomeNotice = Assert.Single(
            await employeeNotices.ListCurrentAsync(Token),
            x => x.Key.Kind == ProbationNotificationKind.DecisionRecorded
        );
        Assert.Equal(item.Case.Id, outcomeNotice.Key.CaseId);
        Assert.Equal(
            ProbationOutcome.Successful,
            (await ownCases.GetAsync(item.Case.Id, Token)).Case.Outcome
        );
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            cases.DecideAsync(
                item.Case.Id,
                new(ProbationOutcome.Unsuccessful, "Duplicate", done.Version),
                Token
            )
        );
    }

    [Fact]
    public async Task Unit_ProbationCancellationAndRevocation_PreserveReviewAndEnforceTenantPersonAndVersion()
    {
        var s = await SetupAsync();
        var preset = await CreateProbationPresetAsync(s);
        await using var hr = fixture.Services(s.Hr, s.Organization);
        var cases = hr.GetRequiredService<IProbations>();
        var people = hr.GetRequiredService<IPeople>();
        var item = await cases.ApplyPresetAsync(
            new(s.Person.Slug, preset.Id, preset.Version, new(2026, 9, 1), s.First),
            Token
        );
        var anotherPerson = await people.CreateAsync(new("Another linked employee", null), Token);
        anotherPerson = await people.ApplyAsync(anotherPerson.Slug, anotherPerson.Version, Token);
        await people.LinkAccountAsync(
            anotherPerson.Slug,
            new(s.Second, anotherPerson.Version),
            Token
        );
        await using var wrongPerson = fixture.Services(s.Second, s.Organization);
        Assert.Empty(await wrongPerson.GetRequiredService<IProbations>().ListAsync(Token));
        await Assert.ThrowsAsync<ProbationNotFoundException>(() =>
            wrongPerson.GetRequiredService<IProbations>().GetAsync(item.Case.Id, Token)
        );
        var other = await SetupAsync();
        await using var otherTenant = fixture.Services(other.Hr, other.Organization);
        await Assert.ThrowsAsync<ProbationNotFoundException>(() =>
            otherTenant.GetRequiredService<IProbations>().GetAsync(item.Case.Id, Token)
        );

        item = await cases.PrepareReviewAsync(item.Case.Id, new(item.Version), Token);
        var review = await GetAsync(s, s.Hr, item.ReviewId!.Value);
        Assert.Equal(PerformanceReviewState.Draft, review.State);
        var growth = hr.GetRequiredService<IPerformanceReviews>();
        await growth.CancelAsync(
            review.Id,
            new(review.Version, "Replace an incorrect draft"),
            Token
        );
        Assert.True((await cases.GetAsync(item.Case.Id, Token)).Hr!.CanPrepareReview);
        var replacements = await Task.WhenAll(
            PrepareProbationAsync(s, item.Case.Id, item.Version),
            PrepareProbationAsync(s, item.Case.Id, item.Version)
        );
        item = replacements[0];
        Assert.NotEqual(review.Id, item.ReviewId);
        Assert.Equal(item.ReviewId, replacements[1].ReviewId);
        Assert.Equal(
            PerformanceReviewState.Cancelled,
            (await growth.GetAsync(review.Id, Token)).State
        );
        review = await GetAsync(s, s.Hr, item.ReviewId!.Value);

        var person = await people.ChangeResponsibleHrAsync(
            s.Person.Slug,
            new(s.Hr, false, s.Person.Version),
            Token
        );
        await Assert.ThrowsAsync<ProbationNotFoundException>(() =>
            cases.GetAsync(item.Case.Id, Token)
        );
        await Assert.ThrowsAsync<ProbationNotFoundException>(() =>
            cases.CancelAsync(item.Case.Id, new("Revoked assignee", item.Version), Token)
        );
        person = await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(s.Hr, true, person.Version),
            Token
        );
        var extended = await cases.ExtendAsync(
            item.Case.Id,
            new(new(2026, 12, 31), "Plan more time", item.Version),
            Token
        );
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            cases.CancelAsync(item.Case.Id, new("Stale cancel", item.Version), Token)
        );
        var cancelled = await cases.CancelAsync(
            item.Case.Id,
            new("Employee withdrew", extended.Version),
            Token
        );
        Assert.Equal(ProbationState.Cancelled, cancelled.Case.State);
        Assert.Null(cancelled.Case.Outcome);
        Assert.Equal(item.Case.EndOn, cancelled.OriginalEndOn);
        Assert.NotEmpty(cancelled.History[^1].ActorName);
        Assert.Equal("Employee withdrew", cancelled.History[^1].Note);
        var preserved = await GetAsync(s, s.Hr, review.Id);
        Assert.Equal(review.Version, preserved.Version);
        Assert.Equal(PerformanceReviewState.Draft, preserved.State);

        await using var employee = fixture.Services(s.Employee, s.Organization);
        var own = employee.GetRequiredService<IProbations>();
        Assert.False((await own.GetAsync(item.Case.Id, Token)).CanContribute);
        var employeeNotices = employee.GetRequiredService<IMyProbationNotifications>();
        Assert.Contains(
            await employeeNotices.ListCurrentAsync(Token),
            x => x.Key.Kind == ProbationNotificationKind.Cancelled
        );
        await people.UnlinkAccountAsync(
            person.Slug,
            new("Account reassigned", person.Version),
            Token
        );
        Assert.Empty(await own.ListAsync(Token));
        await Assert.ThrowsAsync<ProbationNotFoundException>(() =>
            own.GetAsync(item.Case.Id, Token)
        );
    }

    private async Task<ProbationPreset> CreateProbationPresetAsync(
        Setup s,
        string? profileSlug = null
    )
    {
        await using var hr = fixture.Services(s.Hr, s.Organization);
        foreach (
            var permission in new[]
            {
                ProbationPermissions.MaintainPresets,
                ProbationPermissions.Prepare,
                ProbationPermissions.Decide,
                ProbationPermissions.Extend,
                ProbationPermissions.Cancel,
            }
        )
            await hr.GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(s.Hr, new(permission, true, 0), Token);

        return await hr.GetRequiredService<IProbations>()
            .CreatePresetAsync(
                new(
                    "Autumn probation",
                    91,
                    new(
                        "Practice recovery",
                        [new("First-month check-in", 30)],
                        new(
                            14,
                            0,
                            profileSlug is null
                                ? ProbationReviewScope.ManualFull
                                : ProbationReviewScope.FullJobProfile,
                            profileSlug,
                            profileSlug is null ? null : 1,
                            [
                                new("Self-assessment", ProbationStageRole.Employee),
                                new("Mentor assessment", ProbationStageRole.Mentor),
                            ]
                        )
                    )
                ),
                Token
            );
    }

    private async Task<ProbationCaseDetail> PrepareProbationAsync(Setup s, Guid id, long version)
    {
        await using var hr = fixture.Services(s.Hr, s.Organization);
        return await hr.GetRequiredService<IProbations>()
            .PrepareReviewAsync(id, new(version), Token);
    }
}

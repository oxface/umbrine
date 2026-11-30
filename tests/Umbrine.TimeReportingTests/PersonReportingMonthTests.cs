using Umbrine.TimeReporting;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReportingTests;

public sealed class PersonReportingMonthTests
{
    private static readonly DateOnly WorkDate = new(2026, 9, 30);
    private static readonly ReportingMonth September = ReportingMonth.Containing(WorkDate);
    private static readonly ReportingMonth October = ReportingMonth.Containing(WorkDate.AddDays(1));
    private static readonly ReportingActor Reporter = new(
        Guid.NewGuid(),
        new(2026, 9, 30, 14, 30, 0, TimeSpan.Zero)
    );
    private static readonly ReportingActor Reviewer = new(
        Guid.NewGuid(),
        new(2026, 9, 30, 15, 0, 0, TimeSpan.Zero)
    );
    private static readonly ReportingActor Coordinator = new(
        Guid.NewGuid(),
        new(2026, 9, 30, 16, 0, 0, TimeSpan.Zero)
    );

    [Fact]
    public void Unit_IncrementalSubmission_PreservesApprovalsAndLeavesUnselectedWorkInDraft()
    {
        var month = NewMonth();
        var atlas = NewAttribution();
        var boreal = NewAttribution();
        var atlasWork = RecordDraft(month, new(WorkDate, atlas, 5));
        var borealWork = RecordDraft(month, new(WorkDate, boreal, 3));
        var remainingWork = RecordDraft(month, new(WorkDate, boreal, 1));

        month.SubmitEntries([atlasWork], WorkDate, Reporter);
        month.ApproveEntry(atlasWork, Reviewer);
        month.SubmitEntries([borealWork], WorkDate, Reporter);

        Assert.Equal(WorkEntryStatus.Approved, Find(month, atlasWork).Status);
        Assert.Equal(WorkEntryStatus.Submitted, Find(month, borealWork).Status);
        Assert.Equal(WorkEntryStatus.Draft, Find(month, remainingWork).Status);
    }

    [Fact]
    public void Unit_SubmissionWithAnAlreadySubmittedEntry_DoesNotSubmitOtherSelectedEntries()
    {
        var month = NewMonth();
        var submitted = RecordDraft(month, NewWork());
        var draft = RecordDraft(month, NewWork());
        month.SubmitEntries([submitted], WorkDate, Reporter);

        Assert.Throws<InvalidOperationException>(() =>
            month.SubmitEntries([draft, submitted], WorkDate, Reporter)
        );

        Assert.Equal(WorkEntryStatus.Draft, Find(month, draft).Status);
        Assert.Single(Find(month, draft).History);
    }

    [Fact]
    public void Unit_ReportingFutureWork_RequiresAnExplicitProvisionalEntry()
    {
        var month = NewMonth();
        var today = WorkDate.AddDays(-1);
        var reporter = new ReportingActor(Reporter.UserId, Reporter.ActedAt.AddDays(-1));
        var actual = RecordDraft(month, NewWork(), reporter);
        var provisional = RecordDraft(month, NewWork(isProvisional: true), reporter);

        Assert.Throws<TimeReportingValidationException>(() =>
            month.SubmitEntries([provisional, actual], today, reporter)
        );
        Assert.All(month.Entries, entry => Assert.Equal(WorkEntryStatus.Draft, entry.Status));

        month.SubmitEntries([provisional], today, reporter);
        month.SubmitEntries([actual], WorkDate, Reporter);

        Assert.Equal(WorkEntryStatus.Submitted, Find(month, provisional).Status);
        Assert.True(Find(month, provisional).Details.IsProvisional);
        Assert.Equal(WorkEntryStatus.Submitted, Find(month, actual).Status);
        Assert.False(Find(month, actual).Details.IsProvisional);
    }

    [Fact]
    public void Unit_DiscardingAnUnusedDraft_RemovesItFromClosureChecks()
    {
        var month = NewMonth();
        var mistakenDraft = RecordDraft(month, NewWork());
        var actual = RecordDraft(month, NewWork());
        month.SubmitEntries([actual], WorkDate, Reporter);
        month.ApproveEntry(actual, Reviewer);

        month.DiscardDraft(mistakenDraft);
        month.Close(new(4, 0, true, true), Coordinator);

        Assert.Equal(actual, Assert.Single(month.Entries).Id);
        Assert.Equal(Coordinator, month.Closure);
    }

    [Fact]
    public void Unit_DiscardingReturnedWork_PreservesReviewHistoryAndClosureRequirements()
    {
        var month = NewMonth();
        var entryId = RecordDraft(month, NewWork());
        month.SubmitEntries([entryId], WorkDate, Reporter);
        month.ApproveEntry(entryId, Reviewer);
        month.ReturnEntry(entryId, "Correct the number of hours", Reviewer);

        Assert.Throws<InvalidOperationException>(() => month.DiscardDraft(entryId));
        Assert.Throws<InvalidOperationException>(() =>
            month.Close(new(8, 8, true, true), Coordinator)
        );
        var returned = Find(month, entryId);
        Assert.Equal(WorkEntryStatus.Returned, returned.Status);
        Assert.Equal(WorkEntryAction.Approved, returned.History[^2].Action);
        Assert.Equal("Correct the number of hours", returned.History[^1].ReturnReason);
    }

    [Fact]
    public void Unit_ReturnAndResubmission_RetainsEarlierApprovalDetailsAndRequiresAnotherApproval()
    {
        var month = NewMonth();
        var entryId = RecordDraft(month, NewWork());
        month.SubmitEntries([entryId], WorkDate, Reporter);
        month.ApproveEntry(entryId, Reviewer);

        Assert.Throws<ArgumentException>(() => month.ReturnEntry(entryId, " ", Reviewer));
        month.ReturnEntry(entryId, "Correct the number of hours", Reviewer);
        Assert.Equal(WorkEntryStatus.Returned, Find(month, entryId).Status);

        var previous = Find(month, entryId).Details;
        month.ReviseDraft(entryId, new(previous.WorkDate, previous.Attribution, 3), Reporter);
        month.SubmitEntries([entryId], WorkDate, Reporter);

        var submitted = Find(month, entryId);
        Assert.Equal(WorkEntryStatus.Submitted, submitted.Status);
        Assert.Equal(3, submitted.Details.Hours);
        Assert.Collection(
            submitted.History,
            item => Assert.Equal(WorkEntryAction.DraftSaved, item.Action),
            item => Assert.Equal(WorkEntryAction.Submitted, item.Action),
            item =>
            {
                Assert.Equal(WorkEntryAction.Approved, item.Action);
                Assert.Equal(Reviewer, item.Actor);
                Assert.Equal(previous, item.Details);
            },
            item => Assert.Equal("Correct the number of hours", item.ReturnReason),
            item => Assert.Equal(3, item.Details.Hours),
            item => Assert.Equal(WorkEntryAction.Submitted, item.Action)
        );
    }

    [Fact]
    public void Unit_ClarifyingReturnedProvisionalWork_RetainsConfirmationAndSubmitsTheClarification()
    {
        var month = NewMonth();
        var details = NewWork(isProvisional: true);
        var entryId = RecordDraft(month, details);
        month.SubmitEntries([entryId], WorkDate, Reporter);
        month.ConfirmUnchangedProvisionalWork([entryId], WorkDate, Reporter);
        month.ReturnEntry(entryId, "What was verified?", Reviewer);

        month.ReviseDraft(entryId, details, Reporter, " Verified the rollback checks. ");
        month.SubmitEntries([entryId], WorkDate, Reporter);

        var submitted = Find(month, entryId);
        Assert.Equal(details, submitted.Details);
        Assert.Equal(Reporter, submitted.ProvisionalConfirmation);
        Assert.Equal("What was verified?", submitted.History[^3].ReturnReason);
        Assert.Equal(WorkEntryAction.Submitted, submitted.History[^1].Action);
        Assert.Equal("Verified the rollback checks.", submitted.History[^1].Clarification);
    }

    [Fact]
    public void Unit_ReattributingAWorkDraft_DoesNotShareItsOmittedNoteWithAnotherProject()
    {
        var month = NewMonth();
        var details = NewWork();
        var entryId = Guid.NewGuid();
        month.RecordDraft(entryId, details, Reporter, "Original project context.");
        month.ReviseDraft(entryId, new(WorkDate, details.Attribution, 3), Reporter);
        Assert.Equal("Original project context.", Find(month, entryId).History[^1].WorkNote);

        month.ReviseDraft(entryId, NewWork(), Reporter);
        month.SubmitEntries([entryId], WorkDate, Reporter);

        var submitted = Find(month, entryId);
        Assert.Equal("Original project context.", submitted.History[0].WorkNote);
        Assert.Null(submitted.History[^1].WorkNote);
    }

    [Fact]
    public void Unit_SavingAClarificationBeforeReattribution_OnlySharesItWithItsProject()
    {
        var month = NewMonth();
        var details = NewWork();
        var entryId = RecordDraft(month, details);
        month.SubmitEntries([entryId], WorkDate, Reporter);
        month.ReturnEntry(entryId, "Explain this work.", Reviewer);
        month.ReviseDraft(entryId, details, Reporter, "Verified the rollback checks.");

        month.ReviseDraft(entryId, NewWork(), Reporter);
        month.SubmitEntries([entryId], WorkDate, Reporter);

        var submitted = Find(month, entryId);
        Assert.Contains(
            submitted.History,
            item => item.Clarification == "Verified the rollback checks." && item.Details == details
        );
        Assert.Null(submitted.History[^1].Clarification);
    }

    [Fact]
    public void Unit_MonthClosure_RequiresCoverageReviewsAndOvertimeDecisionsIndependently()
    {
        var month = NewMonth();
        var work = RecordDraft(month, NewWork());

        Assert.Throws<InvalidOperationException>(() =>
            month.Close(new(8, 8, true, true), Coordinator)
        );
        month.SubmitEntries([work], WorkDate, Reporter);
        Assert.Throws<InvalidOperationException>(() =>
            month.Close(new(8, 8, true, true), Coordinator)
        );
        month.ApproveEntry(work, Reviewer);

        Assert.Throws<InvalidOperationException>(() =>
            month.Close(new(8, 1, true, true), Coordinator)
        );
        Assert.Throws<InvalidOperationException>(() =>
            month.Close(new(8, 4, false, true), Coordinator)
        );
        Assert.Throws<InvalidOperationException>(() =>
            month.Close(new(8, 4, true, false), Coordinator)
        );
        Assert.Null(month.Closure);

        month.Close(new(8, 4, true, true), Coordinator);

        Assert.Equal(Coordinator, month.Closure);
        Assert.Throws<InvalidOperationException>(() => month.ReturnEntry(work, "Fix", Reviewer));
        Assert.Throws<InvalidOperationException>(() =>
            month.ReviseDraft(work, NewWork(), Reporter)
        );
        Assert.Throws<InvalidOperationException>(() => RecordDraft(month, NewWork()));
    }

    [Fact]
    public void Unit_ClosingWithPendingLeave_RequiresAnExplicitDecisionAndMappedAbsence()
    {
        var month = NewMonth();
        var facts = new MonthlyClosureFacts(8, 4, true, true, pendingLeaveHours: 4);

        Assert.Throws<InvalidOperationException>(() => month.Close(facts, Coordinator));
        Assert.Throws<InvalidOperationException>(() =>
            month.Close(
                new(8, 4, true, true, pendingLeaveHours: 4, hasUnmappedAbsence: true),
                Coordinator,
                countPendingLeave: true
            )
        );

        month.Close(facts, Coordinator, countPendingLeave: true);

        Assert.Equal(Coordinator, month.Closure);
    }

    [Fact]
    public void Unit_ClosingOneMonth_DoesNotRequireAnothersWorkInTheSameWeek()
    {
        var september = NewMonth();
        var october = new PersonReportingMonth(
            september.OrganizationId,
            september.PersonId,
            October
        );
        var workDateInSeptember = new DateOnly(2026, 9, 28);
        var workDateInOctober = new DateOnly(2026, 10, 1);
        var septemberWork = RecordDraft(september, new(workDateInSeptember, NewAttribution(), 24));
        RecordDraft(october, new(workDateInOctober, NewAttribution(), 16));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            RecordDraft(september, new(workDateInOctober, NewAttribution(), 1))
        );
        september.SubmitEntries([septemberWork], WorkDate, Reporter);
        september.ApproveEntry(septemberWork, Reviewer);
        september.Close(new(24, 0, true, true), Coordinator);

        Assert.NotNull(september.Closure);
        Assert.Null(october.Closure);
    }

    [Fact]
    public void Unit_ProvisionalWorkConfirmedAfterClosure_PreservesTheContentAndApproval()
    {
        var month = NewMonth();
        var dayBeforeWork = WorkDate.AddDays(-1);
        var earlyReporter = new ReportingActor(Reporter.UserId, Reporter.ActedAt.AddDays(-1));
        var earlyReviewer = new ReportingActor(Reviewer.UserId, Reviewer.ActedAt.AddDays(-1));
        var earlyCoordinator = new ReportingActor(
            Coordinator.UserId,
            Coordinator.ActedAt.AddDays(-1)
        );
        var first = RecordDraft(month, NewWork(isProvisional: true), earlyReporter);
        var second = RecordDraft(month, NewWork(isProvisional: true), earlyReporter);
        month.SubmitEntries([first, second], dayBeforeWork, earlyReporter);
        month.ApproveEntry(first, earlyReviewer);
        month.ApproveEntry(second, earlyReviewer);
        month.Close(new(8, 0, true, true), earlyCoordinator);

        Assert.Throws<InvalidOperationException>(() =>
            month.ConfirmUnchangedProvisionalWork([first, second], dayBeforeWork, earlyReporter)
        );
        var confirmedBy = new ReportingActor(Reporter.UserId, earlyCoordinator.ActedAt.AddDays(2));
        var prior = Find(month, first);
        month.ConfirmUnchangedProvisionalWork([first, second], WorkDate.AddDays(1), confirmedBy);

        Assert.All(
            month.Entries,
            entry =>
            {
                Assert.Equal(4, entry.Details.Hours);
                Assert.True(entry.Details.IsProvisional);
                Assert.Equal(WorkEntryStatus.Approved, entry.Status);
                Assert.Equal(confirmedBy, entry.ProvisionalConfirmation);
            }
        );
        var confirmed = Find(month, first);
        Assert.Equal(prior.History, confirmed.History.SkipLast(1));
        Assert.Equal(WorkEntryAction.ProvisionalConfirmed, confirmed.History[^1].Action);
        Assert.Equal(earlyCoordinator, month.Closure);
    }

    [Fact]
    public void Unit_ReferencingClosedWorkForAnAdjustment_KeepsTheActualDateAndLaterMonth()
    {
        var september = NewMonth();
        var october = new PersonReportingMonth(
            september.OrganizationId,
            september.PersonId,
            October
        );
        var work = RecordDraft(september, NewWork());
        september.SubmitEntries([work], WorkDate, Reporter);
        september.ApproveEntry(work, Reviewer);

        Assert.Throws<InvalidOperationException>(() =>
            september.ReferenceClosedWork(work, october)
        );
        september.Close(new(4, 0, true, true), Coordinator);

        var reference = september.ReferenceClosedWork(work, october);

        Assert.Equal(work, reference.OriginalEntryId);
        Assert.Equal(WorkDate, reference.ActualWorkDate);
        Assert.Equal(September, reference.OriginalMonth);
        Assert.Equal(October, reference.AdjustmentMonth);
        Assert.Empty(october.Entries);

        var anotherPerson = new PersonReportingMonth(
            september.OrganizationId,
            Guid.NewGuid(),
            October
        );
        Assert.Throws<InvalidOperationException>(() =>
            september.ReferenceClosedWork(work, anotherPerson)
        );
        october.Close(new(0, 0, true, true), Coordinator);
        Assert.Throws<InvalidOperationException>(() =>
            september.ReferenceClosedWork(work, october)
        );
    }

    private static PersonReportingMonth NewMonth() =>
        new(Guid.NewGuid(), Guid.NewGuid(), September);

    private static WorkAttribution NewAttribution() =>
        new(Guid.NewGuid(), Guid.NewGuid(), "Project", "Article");

    private static WorkEntryDetails NewWork(bool isProvisional = false) =>
        new(WorkDate, NewAttribution(), 4, isProvisional);

    private static Guid RecordDraft(
        PersonReportingMonth month,
        WorkEntryDetails details,
        ReportingActor? reporter = null
    )
    {
        var id = Guid.NewGuid();
        month.RecordDraft(id, details, reporter ?? Reporter);
        return id;
    }

    private static WorkEntry Find(PersonReportingMonth month, Guid id) =>
        Assert.Single(month.Entries, entry => entry.Id == id);
}

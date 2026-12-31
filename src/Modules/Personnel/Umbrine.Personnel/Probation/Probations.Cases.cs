using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Probation;

internal sealed partial class Probations
{
    public async Task<ProbationCaseDetail> ApplyPresetAsync(
        ApplyProbationPreset request,
        CancellationToken cancellationToken
    )
    {
        var actor = await GetActorAsync(cancellationToken);
        actor.Require(ProbationPermissions.Prepare);
        ProbationRules.ValidateDate(request.StartOn);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var subjectId = await RecordedPeople
            .Where(x => x.Slug == request.PersonSlug)
            .Select(x => (Guid?)x.Id)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new PersonNotFoundException();
        await db.LockPersonAsync(subjectId, cancellationToken);
        var subject = await GetSubjectAsync(subjectId, cancellationToken);
        EnsureAssignedHr(actor, subject, ProbationPermissions.Prepare);
        var employment = db.Set<EmploymentPeriodRow>()
            .AsNoTracking()
            .Where(x => x.PersonId == subject.Id);
        if (request.EmploymentPeriodId is { } periodId)
        {
            var period = await employment.SingleOrDefaultAsync(
                x => x.Id == periodId,
                cancellationToken
            );
            if (period is null || period.EndOn.HasValue || period.StartOn != request.StartOn)
                throw new PersonnelValidationException("personnel.probation.employment-invalid");

            var existing = await db.ProbationCases.SingleOrDefaultAsync(
                x => x.EmploymentPeriodId == periodId && x.State != ProbationState.Cancelled,
                cancellationToken
            );
            if (existing is not null)
            {
                await transaction.CommitAsync(cancellationToken);
                return await GetDetailAsync(existing, subject, actor, cancellationToken);
            }
        }
        else if (await employment.AnyAsync(cancellationToken))
        {
            throw new PersonnelValidationException("personnel.probation.employment-required");
        }

        if (
            await db.ProbationCases.AnyAsync(
                x => x.PersonId == subject.Id && x.State == ProbationState.Active,
                cancellationToken
            )
        )
            throw new PersonnelConflictException();

        var presetRow = await db
            .ProbationPresets.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == request.PresetId, cancellationToken)
            ?? throw new ProbationNotFoundException();
        if (presetRow.Version != request.ExpectedPresetVersion)
            throw new PersonnelConflictException();

        var preset = ToPreset(presetRow);
        var setup = new ProbationCaseSetup(
            preset.Settings.Plan,
            request.MentorUserId,
            null,
            null,
            ""
        );
        await ValidateResponsibilitiesAsync(subject, setup, cancellationToken);
        var endOn = request.StartOn.AddDays(preset.Settings.DurationDays - 1);
        var row = new ProbationCaseRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            PersonId = subject.Id,
            EmploymentPeriodId = request.EmploymentPeriodId,
            PresetId = preset.Id,
            StartOn = request.StartOn,
            OriginalEndOn = endOn,
            EndOn = endOn,
        };

        row.SetSetup(setup);
        db.ProbationCases.Add(row);
        StageAudit(
            "probation-case",
            row.Id,
            "probation.applied",
            new HistoryData(
                actor.Name,
                row.Version,
                EndOn: endOn,
                Setup: setup,
                AppliedPreset: preset
            )
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetDetailAsync(row, subject, actor, cancellationToken);
    }

    public Task<ProbationCaseDetail> SaveSetupAsync(
        Guid id,
        SaveProbationSetup request,
        CancellationToken cancellationToken
    ) =>
        ChangeCaseAsync(
            id,
            request.ExpectedVersion,
            "probation.setup-revised",
            async (row, subject, actor) =>
            {
                EnsureAssignedHr(actor, subject, ProbationPermissions.Prepare);
                var setup = request.Setup;
                if (setup is null || setup.HrNotes is null || setup.HrNotes.Length > 8000)
                    throw new PersonnelValidationException("personnel.probation.plan-invalid");

                ProbationRules.ValidatePlan(
                    setup.Plan,
                    row.EndOn.DayNumber - row.StartOn.DayNumber + 1
                );
                var previous = row.ReadSetup();
                var changedReview =
                    !ProbationRules.SameReviewPlan(previous.Plan.Review, setup.Plan.Review)
                    || previous.MentorUserId != setup.MentorUserId
                    || previous.ConsolidatorUserId != setup.ConsolidatorUserId
                    || previous.ApproverUserId != setup.ApproverUserId;
                if (changedReview)
                {
                    if (
                        await GetSupportingReviewStateAsync(row, cancellationToken)
                        is not (null or PerformanceReviewState.Cancelled)
                    )
                        throw new PersonnelConflictException();

                    await ValidateProfileAsync(setup.Plan.Review, cancellationToken);
                    await ValidateResponsibilitiesAsync(subject, setup, cancellationToken);
                }

                row.SetSetup(setup);
                return new HistoryData(actor.Name, row.Version, Setup: setup);
            },
            cancellationToken
        );

    public async Task<ProbationCaseDetail> PrepareReviewAsync(
        Guid id,
        ProbationVersion request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var (row, subject, actor) = await LockCaseAsync(id, cancellationToken);
        EnsureAssignedHr(actor, subject, ProbationPermissions.Prepare);
        actor.Require(PerformanceReviewPermissions.Prepare);
        if (row.State != ProbationState.Active)
            throw new PersonnelConflictException();

        var (reviewId, state, _) = await FindSupportingReviewAsync(row, cancellationToken);
        if (state is null or PerformanceReviewState.Cancelled)
        {
            if (row.Version != request.ExpectedVersion)
                throw new PersonnelConflictException();

            var setup = row.ReadSetup();
            await ValidateResponsibilitiesAsync(subject, setup, cancellationToken);
            var stages = setup
                .Plan.Review.Stages.Select(
                    (stage, position) =>
                        new ReviewStageSetup(
                            $"probation-{position + 1}",
                            stage.Name,
                            BuildStageParticipants(stage, subject, setup)
                        )
                )
                .ToArray();
            var plan = setup.Plan.Review;
            if (state == PerformanceReviewState.Cancelled)
                reviewId = NextReviewId(reviewId);

            await supportingReviews.PrepareAsync(
                new(
                    reviewId,
                    subject.Slug,
                    $"Probation assessment · {subject.Name}",
                    "Probation assessment",
                    row.EndOn.AddDays(plan.DueOffsetDays),
                    plan.Scope == ProbationReviewScope.ManualPartial,
                    plan.ProfileSlug,
                    plan.ProfileRevision,
                    setup.ConsolidatorUserId,
                    setup.ApproverUserId,
                    stages
                ),
                cancellationToken
            );
        }

        if (row.SupportingReviewId != reviewId)
        {
            var previousReviewId = row.SupportingReviewId;
            row.SupportingReviewId = reviewId;
            row.Version++;
            StageAudit(
                "probation-case",
                row.Id,
                "probation.review-prepared",
                new HistoryData(
                    actor.Name,
                    row.Version,
                    ReviewId: reviewId,
                    ReplacedReviewId: previousReviewId
                )
            );
            await SaveChangesAsync(cancellationToken);
        }

        var detail = await GetDetailAsync(row, subject, actor, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    public Task<ProbationCaseDetail> ContributeAsync(
        Guid id,
        ContributeToProbation request,
        CancellationToken cancellationToken
    ) =>
        ChangeCaseAsync(
            id,
            request.ExpectedVersion,
            "probation.contributed",
            (row, subject, actor) =>
            {
                if (subject.UserId != actor.Id)
                    throw new AccessDeniedException();

                var comment = request.Comment?.Trim() ?? "";
                var evidenceUrl = ProbationRules.ValidateEvidenceUrl(request.EvidenceUrl);
                if (comment.Length > 8000 || comment.Length == 0 && evidenceUrl is null)
                    throw new PersonnelValidationException(
                        "personnel.probation.contribution-invalid"
                    );

                return Task.FromResult(
                    new HistoryData(actor.Name, row.Version, comment, evidenceUrl)
                );
            },
            cancellationToken
        );

    public Task<ProbationCaseDetail> ExtendAsync(
        Guid id,
        ExtendProbation request,
        CancellationToken cancellationToken
    ) =>
        ChangeCaseAsync(
            id,
            request.ExpectedVersion,
            ExtendedAction,
            (row, subject, actor) =>
            {
                EnsureAssignedHr(actor, subject, ProbationPermissions.Extend);
                var reason = ProbationRules.RequireText(
                    request.Reason,
                    2000,
                    "personnel.probation.reason-required"
                );
                ProbationRules.ValidateDate(request.EndOn);
                if (request.EndOn <= row.EndOn)
                    throw new PersonnelValidationException("personnel.probation.extension-invalid");

                var previous = row.EndOn;
                row.EndOn = request.EndOn;
                return Task.FromResult(
                    new HistoryData(
                        actor.Name,
                        row.Version,
                        reason,
                        PreviousEndOn: previous,
                        EndOn: row.EndOn
                    )
                );
            },
            cancellationToken
        );

    public Task<ProbationCaseDetail> CancelAsync(
        Guid id,
        CancelProbation request,
        CancellationToken cancellationToken
    ) =>
        ChangeCaseAsync(
            id,
            request.ExpectedVersion,
            CancelledAction,
            (row, subject, actor) =>
            {
                EnsureAssignedHr(actor, subject, ProbationPermissions.Cancel);
                var reason = ProbationRules.RequireText(
                    request.Reason,
                    2000,
                    "personnel.probation.reason-required"
                );
                row.State = ProbationState.Cancelled;
                return Task.FromResult(new HistoryData(actor.Name, row.Version, reason));
            },
            cancellationToken
        );

    public Task<ProbationCaseDetail> DecideAsync(
        Guid id,
        DecideProbation request,
        CancellationToken cancellationToken
    ) =>
        ChangeCaseAsync(
            id,
            request.ExpectedVersion,
            DecidedAction,
            async (row, subject, actor) =>
            {
                EnsureAssignedHr(actor, subject, ProbationPermissions.Decide);
                var note = ProbationRules.RequireText(
                    request.Note,
                    2000,
                    "personnel.probation.outcome-required"
                );
                if (!Enum.IsDefined(request.Outcome))
                    throw new PersonnelValidationException("personnel.probation.outcome-required");

                if (
                    await GetSupportingReviewStateAsync(row, cancellationToken)
                    != PerformanceReviewState.Closed
                )
                    throw new PersonnelValidationException(
                        "personnel.probation.approved-review-required"
                    );

                row.State = ProbationState.Completed;
                row.Outcome = request.Outcome;
                return new HistoryData(actor.Name, row.Version, note, Outcome: request.Outcome);
            },
            cancellationToken
        );

    private async Task<ProbationCaseDetail> ChangeCaseAsync(
        Guid id,
        long expectedVersion,
        string action,
        Func<ProbationCaseRow, Subject, Actor, Task<HistoryData>> changeAsync,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var (row, subject, actor) = await LockCaseAsync(id, cancellationToken);
        if (row.Version != expectedVersion || row.State != ProbationState.Active)
            throw new PersonnelConflictException();

        var history = await changeAsync(row, subject, actor);
        row.Version++;
        StageAudit(
            "probation-case",
            row.Id,
            action,
            history with
            {
                Version = row.Version,
                NotifyEmployee = action is ExtendedAction or CancelledAction or DecidedAction,
            }
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetDetailAsync(row, subject, actor, cancellationToken);
    }

    private async Task ValidateResponsibilitiesAsync(
        Subject subject,
        ProbationCaseSetup setup,
        CancellationToken cancellationToken
    )
    {
        foreach (
            var userId in new[]
            {
                setup.MentorUserId,
                setup.ConsolidatorUserId,
                setup.ApproverUserId,
            }
                .OfType<Guid>()
                .Distinct()
        )
        {
            if (
                subject.IsRepresentedBy(userId)
                || await members.FindAsync(userId, cancellationToken) is not { IsActive: true }
            )
                throw new PersonnelValidationException("personnel.probation.member-unavailable");
        }
    }

    private static ReviewParticipantSetup[] BuildStageParticipants(
        ProbationStage stage,
        Subject subject,
        ProbationCaseSetup setup
    )
    {
        var userId =
            stage.Role == ProbationStageRole.Employee
                ? subject.UserId
                    ?? throw new PersonnelValidationException(
                        "personnel.probation.employee-link-required"
                    )
                : setup.MentorUserId
                    ?? throw new PersonnelValidationException(
                        "personnel.probation.mentor-required"
                    );
        return [new(userId, true)];
    }
}

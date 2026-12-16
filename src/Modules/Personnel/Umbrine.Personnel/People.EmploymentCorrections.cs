using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;
using Umbrine.Personnel.ReportingLines;

namespace Umbrine.Personnel;

internal sealed partial class People
{
    async Task<PersonEmploymentWorkspace> IPersonEmployment.ProposeCorrectionAsync(
        string personSlug,
        Guid periodId,
        ProposeEmploymentCorrection request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                cancellationToken
            );
            var person = await LockEmploymentPersonAsync(personSlug, cancellationToken);
            var authority = await GetCorrectionAuthorityAsync(person, cancellationToken);
            if (!authority.CanPropose)
                throw new AccessDeniedException();

            if (
                request.CorrectionId == Guid.Empty
                || request.Expected is null
                || request.Proposed is null
            )
                throw new PersonnelValidationException(
                    "personnel.employment.correction-details-required"
                );

            var evidence = request.EvidenceReference?.Trim();
            var reason = request.Reason?.Trim();
            if (
                evidence is not { Length: > 0 and <= 500 }
                || reason is not { Length: > 0 and <= 1000 }
            )
                throw new PersonnelValidationException(
                    "personnel.employment.correction-evidence-required"
                );

            var retained = await db
                .EmploymentCorrections.AsNoTracking()
                .SingleOrDefaultAsync(entry => entry.Id == request.CorrectionId, cancellationToken);
            if (retained is not null)
            {
                if (
                    retained.PersonId != person.Id
                    || retained.PeriodId != periodId
                    || retained.ProposedBy != authority.ActorId
                    || retained.Before != request.Expected
                    || retained.PreviousEndOn != request.ExpectedEndOn
                    || retained.Proposed != request.Proposed
                    || retained.EvidenceReference != evidence
                    || retained.Reason != reason
                )
                    throw new PersonnelConflictException();

                return await GetEmploymentWorkspaceAsync(person, cancellationToken);
            }

            var period = await GetEmploymentPeriodAsync(person, periodId, cancellationToken);
            var before = ReadVerifiedFacts(period);
            if (before != request.Expected || period.EndOn != request.ExpectedEndOn)
                throw new PersonnelConflictException();
            if (before == request.Proposed)
                throw new PersonnelValidationException("personnel.employment.correction-unchanged");
            if (
                await db.EmploymentCorrections.AnyAsync(
                    entry => entry.PeriodId == periodId && entry.Resolution == null,
                    cancellationToken
                )
            )
                throw new PersonnelConflictException();

            await ValidateEmploymentCorrectionAsync(period, request.Proposed, cancellationToken);
            db.EmploymentCorrections.Add(
                new EmploymentCorrectionRow
                {
                    OrganizationId = person.OrganizationId,
                    Id = request.CorrectionId,
                    PersonId = person.Id,
                    PeriodId = periodId,
                    PreviousStartOn = before.StartOn,
                    PreviousSource = before.Source,
                    PreviousEndOn = period.EndOn,
                    ProposedStartOn = request.Proposed.StartOn,
                    ProposedSource = request.Proposed.Source,
                    EvidenceReference = evidence,
                    Reason = reason,
                    ProposedBy = authority.ActorId,
                    ProposedAt = clock.GetUtcNow(),
                }
            );
            StageHistoryEntry(
                person,
                "employment.correction-proposed",
                new EmploymentCorrectionProposedV1(
                    periodId,
                    request.CorrectionId,
                    before,
                    request.Proposed,
                    evidence,
                    reason
                )
            );
            await SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return await GetEmploymentWorkspaceAsync(person, cancellationToken);
        }
        catch (Exception error) when (IsEmploymentWriteConflict(error))
        {
            db.ChangeTracker.Clear();
            throw new PersonnelConflictException();
        }
    }

    async Task<PersonEmploymentWorkspace> IPersonEmployment.ConfirmCorrectionAsync(
        string personSlug,
        Guid periodId,
        Guid correctionId,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Checklist creation and anchor changes hold this lock before reading employment.
        await ReportingLineChangeLock.AcquireAsync(db, cancellationToken);
        var person = await LockEmploymentPersonAsync(personSlug, cancellationToken);
        var authority = await GetCorrectionAuthorityAsync(person, cancellationToken);
        if (!authority.CanApprove)
            throw new AccessDeniedException();

        var correction = await GetEmploymentCorrectionAsync(
            person,
            periodId,
            correctionId,
            cancellationToken
        );
        if (correction.ProposedBy == authority.ActorId)
            throw new AccessDeniedException();
        if (
            correction.Resolution == EmploymentCorrectionResolution.Applied
            && correction.ResolvedBy == authority.ActorId
        )
            return await GetEmploymentWorkspaceAsync(person, cancellationToken);
        if (correction.Resolution.HasValue)
            throw new PersonnelConflictException();

        var period = await GetEmploymentPeriodAsync(person, periodId, cancellationToken);
        if (
            ReadVerifiedFacts(period) != correction.Before
            || period.EndOn != correction.PreviousEndOn
        )
            throw new PersonnelConflictException();

        await ValidateEmploymentCorrectionAsync(period, correction.Proposed, cancellationToken);
        period.CorrectVerifiedFacts(correction.Proposed);
        correction.Resolve(EmploymentCorrectionResolution.Applied, authority.ActorId);
        StageHistoryEntry(
            person,
            "employment.correction-applied",
            new EmploymentCorrectionAppliedV1(
                periodId,
                correctionId,
                correction.Before,
                correction.Proposed
            )
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetEmploymentWorkspaceAsync(person, cancellationToken);
    }

    async Task<PersonEmploymentWorkspace> IPersonEmployment.WithdrawCorrectionAsync(
        string personSlug,
        Guid periodId,
        Guid correctionId,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var person = await LockEmploymentPersonAsync(personSlug, cancellationToken);
        var authority = await GetCorrectionAuthorityAsync(person, cancellationToken);
        if (!authority.CanReview)
            throw new AccessDeniedException();

        var correction = await GetEmploymentCorrectionAsync(
            person,
            periodId,
            correctionId,
            cancellationToken
        );
        if (!authority.MayWithdraw(correction.ProposedBy))
            throw new AccessDeniedException();
        if (
            correction.Resolution == EmploymentCorrectionResolution.Withdrawn
            && correction.ResolvedBy == authority.ActorId
        )
            return await GetEmploymentWorkspaceAsync(person, cancellationToken);
        if (correction.Resolution.HasValue)
            throw new PersonnelConflictException();

        correction.Resolve(EmploymentCorrectionResolution.Withdrawn, authority.ActorId);
        StageHistoryEntry(
            person,
            "employment.correction-withdrawn",
            new EmploymentCorrectionWithdrawnV1(periodId, correctionId)
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetEmploymentWorkspaceAsync(person, cancellationToken);
    }

    private async Task ValidateEmploymentCorrectionAsync(
        EmploymentPeriodRow period,
        VerifiedEmploymentFacts proposed,
        CancellationToken cancellationToken
    )
    {
        if (!Enum.IsDefined(proposed.Source))
            throw new PersonnelValidationException("personnel.employment.existing-source-required");
        if (proposed.StartOn == period.StartOn)
            return;
        if (proposed.StartOn == default)
            throw new PersonnelValidationException("personnel.employment.existing-start-required");
        if (proposed.StartOn > await GetEmploymentBusinessDateAsync(cancellationToken))
            throw new PersonnelValidationException("personnel.employment.existing-start-in-future");
        if (period.EndOn.HasValue)
            throw new PersonnelValidationException("personnel.employment.correction-departure");
        if (
            await db.Set<EmploymentPeriodRow>()
                .AnyAsync(
                    other =>
                        other.PersonId == period.PersonId
                        && other.Id != period.Id
                        && (other.EndOn == null || other.EndOn >= proposed.StartOn),
                    cancellationToken
                )
        )
            throw new PersonnelValidationException("personnel.employment.date-overlap");

        if (
            await db.ChecklistCases.AnyAsync(
                item => item.EmploymentPeriodId == period.Id,
                cancellationToken
            )
            || await db.ProbationCases.AnyAsync(
                item =>
                    item.PersonId == period.PersonId
                    && (item.EmploymentPeriodId == period.Id || item.EmploymentPeriodId == null),
                cancellationToken
            )
        )
            throw new PersonnelValidationException("personnel.employment.correction-case-exists");
    }

    private async Task<PersonRow> LockEmploymentPersonAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        var id = await db
            .People.Where(person => person.Slug == slug)
            .Select(person => (Guid?)person.Id)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new PersonNotFoundException();
        await db.LockPersonAsync(id, cancellationToken);
        return await db
            .People.AsNoTracking()
            .SingleAsync(person => person.Id == id, cancellationToken);
    }

    private async Task<EmploymentPeriodRow> GetEmploymentPeriodAsync(
        PersonRow person,
        Guid periodId,
        CancellationToken cancellationToken
    ) =>
        await db.Set<EmploymentPeriodRow>()
            .SingleOrDefaultAsync(
                item => item.Id == periodId && item.PersonId == person.Id,
                cancellationToken
            )
        ?? throw new PersonNotFoundException();

    private async Task<EmploymentCorrectionRow> GetEmploymentCorrectionAsync(
        PersonRow person,
        Guid periodId,
        Guid correctionId,
        CancellationToken cancellationToken
    ) =>
        await db.EmploymentCorrections.SingleOrDefaultAsync(
            entry =>
                entry.Id == correctionId
                && entry.PersonId == person.Id
                && entry.PeriodId == periodId,
            cancellationToken
        ) ?? throw new PersonNotFoundException();

    private static VerifiedEmploymentFacts ReadVerifiedFacts(EmploymentPeriodRow period) =>
        period.SourceId is null && period.ExistingSource is { } source
            ? new(period.StartOn, source)
            : throw new PersonnelValidationException(
                "personnel.employment.correction-verified-only"
            );

    private async Task<EmploymentCorrectionAuthority> GetCorrectionAuthorityAsync(
        PersonRow person,
        CancellationToken cancellationToken
    )
    {
        var actor = actors.Current.RequireIdentifiedActor();
        if (
            actor.Kind != ActorKind.Human
            || !Guid.TryParse(actor.Id!.Value, out var id)
            || await PeopleQueries.IsSubjectAccountAsync(db, person.Id, id, cancellationToken)
        )
            return default;

        var canPropose =
            person.ResponsibleHrUserIds.Contains(id)
            && await permissions.IsAllowedAsync(PersonnelPermissions.Manage, cancellationToken)
            && await responsibilities.IsResponsibleHrAsync(person.Id, id, cancellationToken);
        var canApprove = await permissions.IsAllowedAsync(
            EmploymentCorrectionPermissions.Approve,
            cancellationToken
        );
        return new(id, canPropose, canApprove);
    }

    private readonly record struct EmploymentCorrectionAuthority(
        Guid ActorId,
        bool CanPropose,
        bool CanApprove
    )
    {
        public bool CanReview => CanPropose || CanApprove;

        public bool MayWithdraw(Guid proposedBy) =>
            CanApprove || (CanPropose && ActorId == proposedBy);
    }

    private async Task<IReadOnlyList<EmploymentCorrectionReview>> GetPendingCorrectionsAsync(
        PersonRow person,
        EmploymentCorrectionAuthority authority,
        CancellationToken cancellationToken
    )
    {
        if (!authority.CanReview)
            return [];

        var pending = await db
            .EmploymentCorrections.AsNoTracking()
            .Where(entry => entry.PersonId == person.Id && entry.Resolution == null)
            .OrderByDescending(entry => entry.ProposedAt)
            .ThenByDescending(entry => entry.Id)
            .ToArrayAsync(cancellationToken);
        var reviews = new List<EmploymentCorrectionReview>(pending.Length);
        foreach (var entry in pending)
        {
            var proposer = await members.FindAsync(entry.ProposedBy, cancellationToken);
            reviews.Add(
                new(
                    entry.Id,
                    entry.PeriodId,
                    entry.Before,
                    entry.Proposed,
                    entry.EvidenceReference,
                    entry.Reason,
                    entry.ProposedBy,
                    proposer?.DisplayName,
                    authority.CanApprove && entry.ProposedBy != authority.ActorId,
                    authority.MayWithdraw(entry.ProposedBy)
                )
            );
        }

        return reviews;
    }
}

using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    public async Task<PagedResult<AbsenceReconciliationProposal>> ListAsync(
        AbsenceReconciliationStatus? status,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await RequireCoverageViewerAsync(cancellationToken);
        var offset = page.Offset;
        var query = db.AbsenceReconciliations.AsNoTracking();
        if (status is { } filter)
            query = query.Where(item => item.Status == filter);

        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderBy(item => item.Status != AbsenceReconciliationStatus.Pending)
            .ThenByDescending(item => item.RecordedAt)
            .ThenBy(item => item.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        var people = (await personnel.ListAsync(cancellationToken)).ToDictionary(person =>
            person.Id
        );
        return new(
            rows.Select(row =>
                    row.ToProposal(people.GetValueOrDefault(row.PersonId)?.DisplayName ?? "")
                )
                .ToArray(),
            page.PageIndex,
            page.PageSize,
            total
        );
    }

    public async Task<AbsenceReconciliationProposal> ApproveAsync(
        Guid proposalId,
        ApproveAbsenceReconciliation request,
        CancellationToken cancellationToken
    )
    {
        if (
            !await permissions.IsAllowedAsync(
                TimeReportingPermissions.ApproveAbsenceAdjustments,
                cancellationToken
            )
        )
            throw new AccessDeniedException();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var personId =
            await db
                .AbsenceReconciliations.Where(row => row.Id == proposalId)
                .Select(row => (Guid?)row.PersonId)
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new TimeEntryNotFoundException();
        await LockPersonReportingAsync(personId, cancellationToken);
        var proposal = await db.AbsenceReconciliations.SingleAsync(
            row => row.Id == proposalId,
            cancellationToken
        );
        await RequireOpenMonthAsync(personId, proposal.ReportingMonth, cancellationToken);

        var destinations = proposal.After.Any(day => day.Attribution is null)
            ? await absenceReporting.ReadDestinationsAsync(
                (await ReadReportingSettingsAsync(cancellationToken)).Policy,
                cancellationToken
            )
            : [];
        proposal.Approve(request.ExpectedVersion, destinations, CurrentActor());
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var person = (await personnel.ListAsync(cancellationToken)).SingleOrDefault(item =>
            item.Id == personId
        );
        return proposal.ToProposal(person?.DisplayName ?? "");
    }

    private async Task<HashSet<Guid>> ReadPeopleWithPendingAbsenceAdjustmentsAsync(
        Guid[] personIds,
        DateOnly month,
        CancellationToken cancellationToken
    ) =>
        (
            await db
                .AbsenceReconciliations.AsNoTracking()
                .Where(item =>
                    personIds.Contains(item.PersonId)
                    && item.ReportingMonth == month
                    && item.Status == AbsenceReconciliationStatus.Pending
                )
                .Select(item => item.PersonId)
                .Distinct()
                .ToArrayAsync(cancellationToken)
        ).ToHashSet();
}

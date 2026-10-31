using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel;

internal sealed partial class People
{
    public async Task<IReadOnlyList<PersonCandidate>> ResponsibleHrCandidatesAsync(
        CancellationToken cancellationToken
    )
    {
        await EnsureCanAssignResponsiblePeoplePartnerAsync(cancellationToken);
        return await GetMemberCandidatesAsync(
            PersonCandidatePurpose.ResponsiblePeoplePartner,
            cancellationToken
        );
    }

    public async Task<PersonDetail> ChangeResponsibleHrAsync(
        string slug,
        ChangeResponsibleHr request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanAssignResponsiblePeoplePartnerAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetRequiredPersonAsync(slug, cancellationToken);
        EnsureVersionMatches(row, request.ExpectedVersion);

        var member = await members.FindAsync(request.UserId, cancellationToken);
        if (request.IsAssigned && member is not { IsActive: true })
            throw new PersonnelValidationException("personnel.hr.member-unavailable");
        if (row.ResponsibleHrUserIds.Contains(request.UserId) == request.IsAssigned)
            return await GetPersonDetailAsync(row, cancellationToken);

        row.ResponsibleHrUserIds = request.IsAssigned
            ? row.ResponsibleHrUserIds.Append(request.UserId).Order().ToArray()
            : row.ResponsibleHrUserIds.Where(x => x != request.UserId).ToArray();
        row.Version++;
        StageHistoryEntry(
            row,
            "person.responsible-hr-changed",
            new PersonResponsibleHrChangedV1(
                row.Version,
                request.UserId,
                member?.DisplayName,
                request.IsAssigned
            )
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetPersonDetailAsync(row, cancellationToken);
    }

    private async Task EnsureCanAssignResponsiblePeoplePartnerAsync(
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        if (!await permissions.IsAllowedAsync(PersonnelPermissions.AssignHr, cancellationToken))
            throw new AccessDeniedException();
    }
}

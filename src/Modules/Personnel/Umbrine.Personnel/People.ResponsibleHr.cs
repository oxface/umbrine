using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel;

internal sealed partial class People
{
    public async Task<IReadOnlyList<PersonCandidate>> ResponsibleHrCandidatesAsync(
        CancellationToken cancellationToken
    )
    {
        await RequireAssignHr(cancellationToken);
        return await Candidates(true, cancellationToken);
    }

    public async Task<PersonDetail> ChangeResponsibleHrAsync(
        string slug,
        ChangeResponsibleHr request,
        CancellationToken cancellationToken
    )
    {
        await RequireAssignHr(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await Find(slug, cancellationToken);
        CheckVersion(row, request.ExpectedVersion);

        var member = await members.FindAsync(request.UserId, cancellationToken);
        if (request.IsAssigned && member is not { IsActive: true })
            throw new PersonnelValidationException("personnel.hr.member-unavailable");
        if (row.ResponsibleHrUserIds.Contains(request.UserId) == request.IsAssigned)
            return await Detail(row, cancellationToken);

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
        await Save(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await Detail(row, cancellationToken);
    }

    private async Task RequireAssignHr(CancellationToken token)
    {
        await Require(false, token);
        if (!await permissions.IsAllowedAsync(PersonnelPermissions.AssignHr, token))
            throw new AccessDeniedException();
    }
}

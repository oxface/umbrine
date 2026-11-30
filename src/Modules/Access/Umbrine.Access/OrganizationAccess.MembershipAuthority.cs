using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;

namespace Umbrine.Access;

internal sealed partial class OrganizationAccess
{
    public async Task ChangeTechnicalAdministrationAsync(
        Guid userId,
        ChangeMembershipAuthority request,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var member = await MembershipForAdministrationAsync(db, userId, cancellationToken);
        if (!member.ChangeTechnicalAdministration(request, clock.GetUtcNow()))
            return;

        await EnsureAdministrationContinuesAsync(
            db,
            member,
            !request.IsGranted,
            false,
            cancellationToken
        );
        StageMembershipChange(
            db,
            member,
            new TechnicalAdministrationChangedV1(member.Version, userId, request.IsGranted)
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ChangeBusinessGrantAuthorityAsync(
        Guid userId,
        ChangeMembershipAuthority request,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var member = await LockAdministrativeMembershipAsync(
            db,
            userId,
            authorization.RequireGrantAdministratorAsync,
            cancellationToken
        );
        if (!member.ChangeBusinessGrantAuthority(request, clock.GetUtcNow()))
            return;

        await EnsureAdministrationContinuesAsync(
            db,
            member,
            false,
            !request.IsGranted,
            cancellationToken
        );
        StageMembershipChange(
            db,
            member,
            new BusinessGrantAuthorityChangedV1(member.Version, userId, request.IsGranted)
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}

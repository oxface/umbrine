using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel;

internal sealed partial class People
{
    public async Task<IReadOnlyList<PersonAccountCandidate>> AccountCandidatesAsync(
        CancellationToken cancellationToken
    )
    {
        await RequireLinkAccounts(cancellationToken);
        var linked = await db
            .People.AsNoTracking()
            .Where(x => x.LinkedUserId != null)
            .Select(x => x.LinkedUserId!.Value)
            .ToArrayAsync(cancellationToken);
        var assigned = linked.ToHashSet();
        return (await members.ListActiveAsync(cancellationToken))
            .Where(x => !assigned.Contains(x.UserId))
            .Select(x => new PersonAccountCandidate(x.UserId, x.DisplayName))
            .ToArray();
    }

    public async Task<PersonDetail> LinkAccountAsync(
        string slug,
        LinkPersonAccount request,
        CancellationToken cancellationToken
    )
    {
        await RequireLinkAccounts(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await Find(slug, cancellationToken);
        CheckVersion(row, request.ExpectedVersion);
        if (row.LinkedUserId == request.UserId)
            return await Detail(row, cancellationToken);
        if (row.LinkedUserId is not null)
            throw new PersonAccountConflictException("personnel.account.unlink-first");

        var member = await members.FindAsync(request.UserId, cancellationToken);
        if (member is not { IsActive: true })
            throw new PersonnelValidationException("personnel.account.member-unavailable");
        if (await db.People.AnyAsync(x => x.LinkedUserId == request.UserId, cancellationToken))
            throw new PersonAccountConflictException("personnel.account.already-linked");

        row.LinkedUserId = member.UserId;
        row.Version++;
        Stage(
            row,
            "person.account-linked",
            new PersonAccountLinkedV1(row.Version, member.UserId, member.DisplayName)
        );
        await Save(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await Detail(row, cancellationToken);
    }

    public async Task<PersonDetail> UnlinkAccountAsync(
        string slug,
        UnlinkPersonAccount request,
        CancellationToken cancellationToken
    )
    {
        await RequireLinkAccounts(cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 500)
            throw new PersonnelValidationException("personnel.account.reason-required");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await Find(slug, cancellationToken);
        CheckVersion(row, request.ExpectedVersion);
        if (row.LinkedUserId is not { } userId)
            return await Detail(row, cancellationToken);

        var member = await members.FindAsync(userId, cancellationToken);
        row.LinkedUserId = null;
        row.Version++;
        Stage(
            row,
            "person.account-unlinked",
            new PersonAccountUnlinkedV1(
                row.Version,
                userId,
                member?.DisplayName,
                request.Reason.Trim()
            )
        );
        await Save(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await Detail(row, cancellationToken);
    }

    private async Task RequireLinkAccounts(CancellationToken token)
    {
        await Require(false, token);
        if (!await permissions.IsAllowedAsync(PersonnelPermissions.LinkAccounts, token))
            throw new AccessDeniedException();
    }
}

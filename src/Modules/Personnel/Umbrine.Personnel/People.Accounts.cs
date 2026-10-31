using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel;

internal sealed partial class People
{
    public async Task<IReadOnlyList<PersonCandidate>> AccountCandidatesAsync(
        CancellationToken cancellationToken
    )
    {
        await EnsureCanLinkAccountsAsync(cancellationToken);
        var linked = await PeopleQueries.LinkedUserIds(db).ToArrayAsync(cancellationToken);
        var assigned = linked.ToHashSet();
        return (
            await GetMemberCandidatesAsync(PersonCandidatePurpose.AccountLink, cancellationToken)
        )
            .Where(x => !assigned.Contains(x.UserId))
            .ToArray();
    }

    public async Task<PersonDetail> LinkAccountAsync(
        string slug,
        LinkPersonAccount request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanLinkAccountsAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetRequiredPersonAsync(slug, cancellationToken);
        EnsureVersionMatches(row, request.ExpectedVersion);
        if (row.LinkedUserId == request.UserId)
            return await GetPersonDetailAsync(row, cancellationToken);
        if (row.LinkedUserId is not null)
            throw new PersonAccountConflictException("personnel.account.unlink-first");

        var member = await members.FindAsync(request.UserId, cancellationToken);
        if (member is not { IsActive: true })
            throw new PersonnelValidationException("personnel.account.member-unavailable");
        if (await PeopleQueries.LinkedUserIds(db).ContainsAsync(request.UserId, cancellationToken))
            throw new PersonAccountConflictException("personnel.account.already-linked");

        row.LinkedUserId = member.UserId;
        row.Version++;
        StageHistoryEntry(
            row,
            "person.account-linked",
            new PersonAccountLinkedV1(row.Version, member.UserId, member.DisplayName)
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetPersonDetailAsync(row, cancellationToken);
    }

    public async Task<PersonDetail> UnlinkAccountAsync(
        string slug,
        UnlinkPersonAccount request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanLinkAccountsAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 500)
            throw new PersonnelValidationException("personnel.account.reason-required");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetRequiredPersonAsync(slug, cancellationToken);
        EnsureVersionMatches(row, request.ExpectedVersion);
        if (row.LinkedUserId is not { } userId)
            return await GetPersonDetailAsync(row, cancellationToken);

        var member = await members.FindAsync(userId, cancellationToken);
        row.LinkedUserId = null;
        row.Version++;
        StageHistoryEntry(
            row,
            "person.account-unlinked",
            new PersonAccountUnlinkedV1(
                row.Version,
                userId,
                member?.DisplayName,
                request.Reason.Trim()
            )
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetPersonDetailAsync(row, cancellationToken);
    }

    private async Task EnsureCanLinkAccountsAsync(CancellationToken cancellationToken)
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        if (!await permissions.IsAllowedAsync(PersonnelPermissions.LinkAccounts, cancellationToken))
            throw new AccessDeniedException();
    }
}

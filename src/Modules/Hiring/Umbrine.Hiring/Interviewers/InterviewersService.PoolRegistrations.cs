using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviewers;

namespace Umbrine.Hiring.Interviewers;

internal sealed partial class InterviewersService
{
    public async Task<OpeningInterviewerPoolDetail> RegisterPoolMembersAsync(
        string openingSlug,
        RegisterOpeningInterviewers request,
        CancellationToken cancellationToken
    )
    {
        // One command needs the authority of registration and pool selection combined.
        await openingAuthorization.EnsureCanMaintainOpeningsAsync(cancellationToken);
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        await criterionAuthorization.EnsureCanViewCriteriaAsync(cancellationToken);
        OpeningInterviewerPool.Validate(request);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var opening = await GetRequiredOpeningAsync(openingSlug, cancellationToken);
        var pool = await db.OpeningInterviewerPools.SingleOrDefaultAsync(
            x => x.OpeningId == opening.Id,
            cancellationToken
        );
        if ((pool?.Version ?? 0) != request.ExpectedVersion)
            throw new HiringConflictException();

        // Registrations are flushed so pool eligibility sees them; a later refusal rolls them back.
        await RegisterPeopleAsync(request.PersonIds, cancellationToken);
        var current = pool?.PersonIds ?? [];
        var members = current.Union(request.PersonIds).ToArray();
        var detail =
            members.Length == current.Count
                ? await GetPoolDetailAsync(opening, pool, cancellationToken)
                : await ReplacePoolMembersAsync(
                    opening,
                    pool,
                    new(request.ExpectedVersion, members),
                    cancellationToken
                );
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }
}

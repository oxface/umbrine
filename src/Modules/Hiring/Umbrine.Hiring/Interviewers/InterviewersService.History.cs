using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Interviewers;

namespace Umbrine.Hiring.Interviewers;

internal sealed partial class InterviewersService
{
    public async Task<PagedResult<InterviewerExpertiseHistoryEntry>> GetExpertiseHistoryAsync(
        string personSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewAsync(cancellationToken);
        await criterionAuthorization.EnsureCanViewCriteriaAsync(cancellationToken);
        var profile = await GetRequiredProfileAsync(personSlug, cancellationToken);
        var key = profile.PersonId.ToString("D");
        var query = db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x => x.SubjectType == "interviewer" && x.SubjectKey == key);
        var count = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        return new(
            rows.Select(x => new InterviewerExpertiseHistoryEntry(
                    x.Id,
                    x.OccurredAt,
                    x.ActorKey!,
                    x.Action,
                    x.SchemaVersion,
                    x.Details
                ))
                .ToArray(),
            page.PageIndex,
            page.PageSize,
            count
        );
    }
}

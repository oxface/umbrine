using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;

namespace Umbrine.Inference.Allowance;

public sealed record InferenceRunSummary(
    Guid Id,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    InferenceRunStatus Status,
    long ReservedTokens,
    long? ReportedTokens
);

/// <summary>Returns organization-level provider-call metadata for authorized operational inspection.</summary>
public interface IInferenceRunDirectory
{
    /// <summary>Lists recent call outcomes and token counts without prompts, responses or error payloads.</summary>
    Task<PagedResult<InferenceRunSummary>> ListAsync(
        Guid organizationId,
        PageRequest page,
        CancellationToken cancellationToken
    );
}

internal sealed class InferenceRunDirectory(InferenceUsageDbContext db, TimeProvider clock)
    : IInferenceRunDirectory
{
    public async Task<PagedResult<InferenceRunSummary>> ListAsync(
        Guid organizationId,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var since = clock.GetUtcNow().AddDays(-30);
        var query = db.Set<InferenceRun>()
            .AsNoTracking()
            .Where(row => row.OrganizationId == organizationId && row.StartedAt >= since);
        var items = await query
            .OrderByDescending(row => row.StartedAt)
            .ThenByDescending(row => row.Id)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .Select(row => new InferenceRunSummary(
                row.Id,
                row.StartedAt,
                row.FinishedAt,
                row.Status,
                row.ReservedTokens,
                row.ReportedTokens
            ))
            .ToArrayAsync(cancellationToken);
        return new(items, page.PageIndex, page.PageSize, await query.CountAsync(cancellationToken));
    }
}

/// <summary>Persists metadata for one admitted physical provider call under the application allowance.</summary>
internal interface IInferenceRunJournal
{
    Task<Guid> StartAsync(Guid organizationId, long tokens, CancellationToken cancellationToken);
    Task FinishAsync(
        Guid organizationId,
        Guid runId,
        InferenceRunStatus status,
        long? reportedTokens
    );
}

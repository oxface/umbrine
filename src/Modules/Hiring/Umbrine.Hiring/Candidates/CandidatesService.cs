using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Candidates;

internal sealed class CandidatesService(
    HiringDbContext db,
    CandidateAuthorization authorization,
    CandidateAudit audit,
    TimeProvider clock
) : ICandidatesService
{
    public async Task<PagedResult<CandidateSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        string? sort,
        bool descending,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewCandidatesAsync(cancellationToken);
        var offset = page.Offset;
        if (sort is not (null or "" or "name"))
            throw new HiringValidationException("collection.sort.invalid");
        var query = CandidateFilters.Apply(CandidateQueries.Current(db), search, state);
        var count = await query.CountAsync(cancellationToken);
        var ordered = descending
            ? query.OrderByDescending(x => x.Name)
            : query.OrderBy(x => x.Name);
        var rows = await ordered
            .ThenBy(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        return new(rows.Select(x => x.ToSummary()).ToArray(), page.PageIndex, page.PageSize, count);
    }

    public async Task<IReadOnlyList<CandidateMatch>> FindMatchesAsync(
        string? email,
        string? externalSystem,
        string? externalReference,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewCandidatesAsync(cancellationToken);
        if (email?.Length > 320 || externalSystem?.Length > 100 || externalReference?.Length > 2000)
            throw new HiringValidationException("hiring.candidate.invalid");
        var normalizedEmail = email?.Trim().ToLowerInvariant() ?? "";
        var system = externalSystem?.Trim().ToLowerInvariant() ?? "";
        var reference = externalReference?.Trim() ?? "";
        if (normalizedEmail.Length == 0 && (system.Length == 0 || reference.Length == 0))
            return [];
        var emailPattern = EscapeIdentityPattern(normalizedEmail);
        var systemPattern = EscapeIdentityPattern(system);
        return await CandidateQueries
            .Current(db)
            .Where(x =>
                (normalizedEmail != "" && EF.Functions.ILike(x.Email.Trim(), emailPattern, "\\"))
                || (
                    system != ""
                    && reference != ""
                    && EF.Functions.ILike(x.ExternalSystem.Trim(), systemPattern, "\\")
                    && x.ExternalReference.Trim() == reference
                )
            )
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Take(20)
            .Select(x => new CandidateMatch(
                new(x.Slug, x.Name, x.Email, x.IsArchived),
                normalizedEmail != "" && EF.Functions.ILike(x.Email.Trim(), emailPattern, "\\"),
                system != ""
                    && reference != ""
                    && EF.Functions.ILike(x.ExternalSystem.Trim(), systemPattern, "\\")
                    && x.ExternalReference.Trim() == reference
            ))
            .ToArrayAsync(cancellationToken);
    }

    private static string EscapeIdentityPattern(string value) =>
        value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

    public async Task<CandidateDetail> SaveSourcesAsync(
        string candidateSlug,
        SaveCandidateSources request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainCandidatesAsync(cancellationToken);
        var row = await CandidateQueries.GetRequiredAsync(db, candidateSlug, cancellationToken);
        row.SaveSources(request);
        return await PersistAsync(row, "candidate.sources-saved", cancellationToken);
    }

    public async Task<CandidateDetail> CreateAsync(CancellationToken cancellationToken)
    {
        await authorization.EnsureCanMaintainCandidatesAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = Candidate.Create(db.RequiredOrganization, clock.GetUtcNow());
        db.Candidates.Add(row);
        audit.Stage("candidate", row.Id, "candidate.created", row.ToDetail());
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return row.ToDetail();
    }

    public async Task<CandidateDetail> GetAsync(
        string candidateSlug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewCandidatesAsync(cancellationToken);
        return (
            await db
                .Candidates.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Slug == candidateSlug, cancellationToken)
            ?? throw new CandidateNotFoundException()
        ).ToDetail();
    }

    public async Task<CandidateDetail> SaveAsync(
        string candidateSlug,
        SaveCandidate request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainCandidatesAsync(cancellationToken);
        var row = await CandidateQueries.GetRequiredAsync(db, candidateSlug, cancellationToken);
        row.Save(request);
        return await PersistAsync(row, "candidate.saved", cancellationToken);
    }

    public async Task<CandidateDetail> SetArchivedAsync(
        string candidateSlug,
        ArchiveHiringRecord request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainCandidatesAsync(cancellationToken);
        var row = await CandidateQueries.GetRequiredAsync(db, candidateSlug, cancellationToken);
        row.SetArchived(request);
        return await PersistAsync(
            row,
            request.IsArchived ? "candidate.archived" : "candidate.restored",
            cancellationToken
        );
    }

    public async Task<PagedResult<CandidateHistoryEntry>> GetHistoryAsync(
        string candidateSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewCandidatesAsync(cancellationToken);
        var row = await CandidateQueries.GetRequiredAsync(db, candidateSlug, cancellationToken);
        return await audit.ReadAsync("candidate", row.Id, page, cancellationToken);
    }

    private async Task<CandidateDetail> PersistAsync(
        Candidate row,
        string action,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = row.ToDetail();
        audit.Stage("candidate", row.Id, action, result);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }

        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}

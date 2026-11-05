using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Candidates;

internal static class CandidateQueries
{
    internal static IQueryable<Candidate> Current(HiringDbContext db) =>
        db.Candidates.AsNoTracking();

    internal static Task<Candidate> GetRequiredAsync(
        HiringDbContext db,
        string slug,
        CancellationToken cancellationToken
    ) => GetAsync(db, slug, cancellationToken);

    private static async Task<Candidate> GetAsync(
        HiringDbContext db,
        string slug,
        CancellationToken cancellationToken
    ) =>
        await db.Candidates.SingleOrDefaultAsync(x => x.Slug == slug, cancellationToken)
        ?? throw new CandidateNotFoundException();

    internal static async Task LockAsync(
        HiringDbContext db,
        string slug,
        CancellationToken cancellationToken
    )
    {
        _ =
            await db
                .Database.SqlQuery<Guid?>(
                    $"""SELECT "Id" AS "Value" FROM hiring.candidates WHERE "OrganizationId" = {db.RequiredOrganization} AND "Slug" = {slug} FOR UPDATE"""
                )
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new CandidateNotFoundException();
    }

    internal static CandidateDetail ToDetail(this Candidate candidate) =>
        new(
            candidate.Slug,
            candidate.Version,
            new(candidate.Name, candidate.Email, candidate.ExternalReference)
            {
                ExternalSystem = candidate.ExternalSystem,
            },
            candidate.IsArchived
        )
        {
            Sources = new(candidate.CvText, candidate.BackgroundNotes),
        };

    internal static CandidateSummary ToSummary(this Candidate candidate) =>
        new(candidate.Slug, candidate.Name, candidate.Email, candidate.IsArchived);
}

internal static class CandidateFilters
{
    internal static IQueryable<Candidate> Apply(
        IQueryable<Candidate> query,
        string? search,
        string? state
    )
    {
        query = state switch
        {
            null or "" or "active" => query.Where(x => !x.IsArchived),
            "archived" => query.Where(x => x.IsArchived),
            "all" => query,
            _ => throw new HiringValidationException("collection.filter.invalid"),
        };
        if (search?.Length > 200)
            throw new HiringValidationException("collection.search.too-long");
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern =
                "%"
                + search
                    .Trim()
                    .Replace("\\", "\\\\", StringComparison.Ordinal)
                    .Replace("%", "\\%", StringComparison.Ordinal)
                    .Replace("_", "\\_", StringComparison.Ordinal)
                + "%";
            query = query.Where(x =>
                EF.Functions.ILike(x.Name, pattern, "\\")
                || EF.Functions.ILike(x.Email, pattern, "\\")
                || EF.Functions.ILike(x.ExternalReference, pattern, "\\")
                || EF.Functions.ILike(x.ExternalSystem, pattern, "\\")
            );
        }

        return query;
    }
}

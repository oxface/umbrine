using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Openings.Blueprints;

internal static class OpeningBlueprintQueries
{
    internal static IQueryable<OpeningBlueprint> ForOpening(HiringDbContext db, Guid openingId) =>
        db.OpeningBlueprints.AsSplitQuery().Where(x => x.OpeningId == openingId);

    internal static string SourceVersion(OpeningDetail opening) =>
        Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(opening)));

    /// <summary>Serializes blueprint insertion/adoption and prevents concurrent Opening edits in the caller's transaction.</summary>
    internal static async Task LockOpeningAsync(
        HiringDbContext db,
        string slug,
        CancellationToken cancellationToken
    )
    {
        _ =
            await db
                .Database.SqlQuery<Guid?>(
                    $"SELECT \"Id\" AS \"Value\" FROM hiring.openings WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Slug\" = {slug} FOR UPDATE"
                )
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new OpeningNotFoundException();
    }
}

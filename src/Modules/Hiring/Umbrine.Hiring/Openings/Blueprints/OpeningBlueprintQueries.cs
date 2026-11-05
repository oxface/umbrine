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
}

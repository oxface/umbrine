using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Openings;

internal static class OpeningsQueries
{
    internal static IQueryable<Opening> Current(HiringDbContext db) => db.Openings.AsNoTracking();
}

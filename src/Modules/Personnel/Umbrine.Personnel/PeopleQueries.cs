using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel;

// Read-side composition retains the context's tenant filter; entry points enforce permissions.
internal static class PeopleQueries
{
    internal static IQueryable<PersonSummary> Summaries(PersonnelDbContext db) =>
        db
            .People.AsNoTracking()
            .OrderBy(x => x.RecordedName ?? x.DraftName)
            .ThenBy(x => x.Id)
            .Select(x => new PersonSummary(
                x.Id,
                x.Slug,
                x.RecordedName ?? x.DraftName,
                x.RecordedName == null ? "Draft" : "Registered",
                x.DraftName != x.RecordedName || x.DraftEmail != x.RecordedEmail,
                x.Version
            ));

    internal static IQueryable<Guid> LinkedUserIds(PersonnelDbContext db) =>
        db
            .People.AsNoTracking()
            .Where(x => x.LinkedUserId != null)
            .Select(x => x.LinkedUserId!.Value);
}

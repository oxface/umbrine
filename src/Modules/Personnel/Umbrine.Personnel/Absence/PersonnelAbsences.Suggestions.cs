using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Absence;

internal sealed partial class PersonnelAbsences
{
    public async Task<IReadOnlyList<LeaveApproverSuggestion>> ListApproverSuggestionsAsync(
        DateOnly startOn,
        DateOnly endOn,
        CancellationToken cancellationToken
    )
    {
        await permissions.ListMineAsync(cancellationToken);
        _ = AbsenceWindow.Create(startOn, endOn, null);
        var person = await FindLinkedPersonAsync(cancellationToken)
            ?? throw new AbsenceNotFoundException();
        var managers = await projectManagers.ListAsync(
            person.Id,
            startOn,
            endOn,
            cancellationToken
        );
        if (managers.Count == 0)
            return [];

        var eligible = (
            await readiness.ListReadyAsync(AbsencePermissions.Approve, cancellationToken)
        ).ToHashSet();
        eligible.ExceptWith(
            await PeopleQueries.SubjectAccountIdsAsync(db, person.Id, cancellationToken)
        );
        var ids = managers.Select(manager => manager.PersonId).Distinct().ToArray();
        var links = await db
            .People.Where(row =>
                ids.Contains(row.Id) && row.RecordedProfile != null && row.LinkedUserId.HasValue
            )
            .Select(row => new
            {
                row.Id,
                UserId = row.LinkedUserId!.Value,
                row.RecordedProfile!.DisplayName,
            })
            .ToArrayAsync(cancellationToken);
        var projects = managers.ToLookup(
            manager => manager.PersonId,
            manager => manager.ProjectName
        );
        return links
            .Where(link => eligible.Contains(link.UserId))
            .OrderBy(link => link.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(link => link.UserId)
            .Select(link => new LeaveApproverSuggestion(
                link.UserId,
                link.DisplayName,
                projects[link.Id].Distinct(StringComparer.Ordinal).ToArray()
            ))
            .ToArray();
    }
}

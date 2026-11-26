using Umbrine.Projects.Assignments;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.ExpertRequests;

internal sealed partial class ExpertRequestOperations
{
    public async Task<IReadOnlyList<ExpertScheduleContext>> GetScheduleContextAsync(
        Guid[] personIds,
        DateOnly startsOn,
        DateOnly endsOn,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        AssignmentPeriod.Create(startsOn, endsOn);
        var eligibleIds = (await EligiblePeopleAsync(cancellationToken))
            .Where(person => personIds.Contains(person.Id))
            .Select(person => person.Id)
            .ToArray();
        if (eligibleIds.Length == 0)
            return [];

        var overlaps = await assignments.ListVisibleOverlapsAsync(
            eligibleIds,
            startsOn,
            endsOn,
            cancellationToken
        );
        var unavailable = (
            await absences.ListUnavailabilityAsync(eligibleIds, startsOn, endsOn, cancellationToken)
        ).ToDictionary(item => item.PersonId);
        return eligibleIds
            .Select(id => new ExpertScheduleContext(
                id,
                overlaps?[id].ToArray(),
                unavailable
                    .GetValueOrDefault(id)
                    ?.Periods.Select(period => new ExpertUnavailableOverlap(
                        period.StartsOn,
                        period.EndsOn,
                        period.Hours
                    ))
                    .ToArray()
            ))
            .ToArray();
    }
}

namespace Umbrine.Personnel.ReportingLines;

internal sealed class ReportingLineGraph(IEnumerable<PersonReportingLine> otherLines)
{
    private readonly ILookup<Guid, PersonReportingLine> byPerson = otherLines.ToLookup(line =>
        line.PersonId
    );

    // Every hop must be effective on a shared date. A structural loop across disjoint
    // dates is valid because the chain of managers never exists at the same time.
    internal bool WouldCreateCycle(Guid personId, Guid managerId, ReportingLineDates dates)
    {
        var pending = new Stack<(Guid ManagerId, ReportingLineDates Dates)>();
        var examined = new HashSet<(Guid ManagerId, ReportingLineDates Dates)>();
        pending.Push((managerId, dates));
        while (pending.TryPop(out var step))
        {
            if (step.ManagerId == personId)
                return true;

            if (!examined.Add(step))
                continue;

            foreach (var next in byPerson[step.ManagerId])
            {
                if (step.Dates.Intersect(next.Dates) is { } intersection)
                    pending.Push((next.ManagerId, intersection));
            }
        }

        return false;
    }
}

using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Assignments;

internal sealed record AssignmentPeriod
{
    private AssignmentPeriod() { }

    public DateOnly StartsOn { get; private init; }
    public DateOnly? EndsOn { get; private init; }

    internal static AssignmentPeriod Create(DateOnly startsOn, DateOnly? endsOn)
    {
        if (startsOn == default || endsOn < startsOn)
            throw new ProjectValidationException("projects.assignment.date-range-invalid");

        return new() { StartsOn = startsOn, EndsOn = endsOn };
    }
}

using Umbrine.Access.Contracts;

namespace Umbrine.Access.Structure;

internal readonly record struct UnitLeadPeriod(DateOnly StartsOn, DateOnly? EndsOn)
{
    internal static UnitLeadPeriod Schedule(DateOnly startsOn, DateOnly? endsOn, DateOnly today)
    {
        if (startsOn < today || endsOn < startsOn)
            throw new AccessValidationException("organization.structure.lead-dates-invalid");

        return new(startsOn, endsOn);
    }

    internal bool Includes(DateOnly date) => StartsOn <= date && Reaches(date);

    internal bool Reaches(DateOnly date) => EndsOn is null || EndsOn >= date;
}

using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Affiliations;

internal readonly record struct AffiliationPeriod(DateOnly StartsOn, DateOnly? EndsOn)
{
    internal static AffiliationPeriod Record(DateOnly startsOn, DateOnly? endsOn)
    {
        if (startsOn == default || endsOn < startsOn)
            throw new PersonnelValidationException("personnel.affiliation.dates-invalid");

        return new(startsOn, endsOn);
    }

    internal bool Includes(DateOnly date) => StartsOn <= date && Reaches(date);

    internal bool Reaches(DateOnly date) => EndsOn is null || date <= EndsOn;
}

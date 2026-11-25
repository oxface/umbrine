using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.ReportingLines;

internal readonly record struct ReportingLineDates(DateOnly StartsOn, DateOnly? EndsOn)
{
    internal static ReportingLineDates Record(DateOnly startsOn, DateOnly? endsOn)
    {
        if (startsOn == default || endsOn < startsOn)
            throw new PersonnelValidationException("personnel.reporting-line.dates-invalid");

        return new(startsOn, endsOn);
    }

    internal bool Includes(DateOnly day) => StartsOn <= day && Reaches(day);

    internal bool Reaches(DateOnly day) => EndsOn is null || EndsOn >= day;

    internal ReportingLineDates? Intersect(ReportingLineDates other)
    {
        var start = StartsOn > other.StartsOn ? StartsOn : other.StartsOn;
        var end = EndsOn is null || other.EndsOn < EndsOn ? other.EndsOn : EndsOn;
        return end < start ? null : new(start, end);
    }
}

using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed record WorkEntryDetails
{
    private WorkEntryDetails() { }

    public WorkEntryDetails(
        DateOnly workDate,
        WorkAttribution attribution,
        decimal hours,
        bool isProvisional = false
    )
    {
        if (hours <= 0 || hours > 24 || hours != decimal.Round(hours, 2))
            throw new TimeReportingValidationException("time-reporting.entry.hours-invalid");

        WorkDate = workDate;
        Attribution = attribution;
        Hours = hours;
        IsProvisional = isProvisional;
    }

    public DateOnly WorkDate { get; private init; }
    public WorkAttribution Attribution { get; private init; } = null!;
    public decimal Hours { get; private init; }
    public bool IsProvisional { get; private init; }
}

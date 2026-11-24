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

    internal static WorkEntryDetails Adjust(
        PriorPeriodAdjustmentReference original,
        WorkAttribution attribution,
        decimal hours,
        string? reason
    )
    {
        if (hours == 0 || hours is < -24 or > 24 || hours != decimal.Round(hours, 2))
            throw new TimeReportingValidationException("time-reporting.adjustment.hours-invalid");

        var note = reason?.Trim();
        if (string.IsNullOrEmpty(note) || note.Length > 2000)
            throw new TimeReportingValidationException("time-reporting.adjustment.reason-invalid");

        return new()
        {
            WorkDate = original.ActualWorkDate,
            Attribution = attribution,
            Hours = hours,
            OriginalEntryId = original.OriginalEntryId,
            CorrectionReason = note,
        };
    }

    public Guid? OriginalEntryId { get; private init; }
    public string? CorrectionReason { get; private init; }
    public DateOnly WorkDate { get; private init; }
    public WorkAttribution Attribution { get; private init; } = null!;
    public decimal Hours { get; private init; }
    public bool IsProvisional { get; private init; }
}

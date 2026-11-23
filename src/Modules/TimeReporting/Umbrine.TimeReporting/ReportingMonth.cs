namespace Umbrine.TimeReporting;

internal sealed record ReportingMonth
{
    private ReportingMonth(DateOnly firstDate) => FirstDate = firstDate;

    public DateOnly FirstDate { get; }

    public static ReportingMonth Containing(DateOnly date) =>
        new(new DateOnly(date.Year, date.Month, 1));

    public bool Contains(DateOnly date) =>
        FirstDate.Year == date.Year && FirstDate.Month == date.Month;
}

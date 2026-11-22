using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Absence;

internal sealed record AbsenceWindow
{
    private AbsenceWindow() { }

    public DateOnly StartOn { get; private init; }
    public DateOnly? EndOn { get; private init; }
    public decimal? Hours { get; private init; }

    internal static AbsenceWindow Create(DateOnly startOn, DateOnly? endOn, decimal? hours)
    {
        if (
            startOn == default
            || endOn < startOn
            || (
                hours is { } quantity
                && (
                    endOn != startOn
                    || quantity <= 0
                    || quantity > 24
                    || quantity != decimal.Round(quantity, 2)
                )
            )
        )
            throw new PersonnelValidationException("personnel.absence.period-invalid");

        return new()
        {
            StartOn = startOn,
            EndOn = endOn,
            Hours = hours,
        };
    }

    internal void RequireEndDate()
    {
        if (EndOn is null)
            throw new PersonnelValidationException("personnel.absence.period-invalid");
    }
}

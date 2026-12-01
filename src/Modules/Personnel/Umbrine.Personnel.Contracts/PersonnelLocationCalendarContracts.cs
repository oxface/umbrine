namespace Umbrine.Personnel.Contracts;

public sealed record PersonnelLocationPeriod(Guid LocationId, DateOnly StartsOn, DateOnly? EndsOn);

public sealed record PersonnelLocationTimeline(IReadOnlyList<PersonnelLocationPeriod> Periods)
{
    /// <summary>Finds the work location effective on a date, including historical locations.</summary>
    public Guid? LocationOn(DateOnly date) =>
        Periods
            .FirstOrDefault(period =>
                period.StartsOn <= date && (period.EndsOn is null || date <= period.EndsOn)
            )
            ?.LocationId;
}

/// <summary>Resolves location affiliations for callers that already own access to the person IDs.</summary>
public interface IPersonnelLocationDirectory
{
    /// <summary>Reads the dated work locations of the selected people in the admitted organization.</summary>
    Task<IReadOnlyDictionary<Guid, PersonnelLocationTimeline>> ReadAsync(
        Guid[] personIds,
        CancellationToken cancellationToken
    );
}

public sealed record PersonnelCalendarHoliday(DateOnly Date, string? Name, DateOnly? Observes);

public sealed record PersonnelWorkingCalendar(
    string TimeZoneId,
    IReadOnlyList<DayOfWeek> WorkingDays,
    IReadOnlyList<PersonnelCalendarHoliday> Holidays
);

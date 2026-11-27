namespace Umbrine.Personnel.Contracts;

public sealed record AvailabilityColleague(Guid PersonId, string DisplayName);

public sealed record ColleagueAvailabilityPeriod(
    DateOnly StartOn,
    DateOnly EndOn,
    bool IsPending,
    bool IsPartialDay
);

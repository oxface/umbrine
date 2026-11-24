using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed record ReportingPolicy(
    decimal DefaultWeeklyHours,
    PersonalReportingTarget[] PersonalTargets,
    AbsenceReportingMapping[] Mappings
)
{
    internal static ReportingPolicy Initial { get; } = new(40, [], []);

    internal static ReportingPolicy From(SaveTimeReportingSettings request)
    {
        if (
            !IsWeeklyTarget(request.DefaultWeeklyHours)
            || request.PersonalTargets is null
            || request.PersonalTargets.Any(target =>
                target is null
                || target.PersonId == Guid.Empty
                || !IsWeeklyTarget(target.WeeklyHours)
            )
            || request.PersonalTargets.Select(target => target.PersonId).Distinct().Count()
                != request.PersonalTargets.Length
        )
            throw new TimeReportingValidationException("time-reporting.settings.targets-invalid");

        if (
            request.Mappings is null
            || request.Mappings.Any(mapping =>
                mapping is null
                || !Enum.IsDefined(mapping.Category)
                || mapping.ProjectId == Guid.Empty
                || mapping.ArticleId == Guid.Empty
            )
            || request.Mappings.Select(mapping => mapping.Category).Distinct().Count()
                != request.Mappings.Length
        )
            throw new TimeReportingValidationException("time-reporting.settings.mappings-invalid");

        return new(
            request.DefaultWeeklyHours,
            request.PersonalTargets.OrderBy(target => target.PersonId).ToArray(),
            request.Mappings.OrderBy(mapping => mapping.Category).ToArray()
        );
    }

    internal decimal WeeklyHoursFor(Guid personId) =>
        PersonalTargets.SingleOrDefault(target => target.PersonId == personId)?.WeeklyHours
        ?? DefaultWeeklyHours;

    private static bool IsWeeklyTarget(decimal hours) =>
        hours >= 0 && hours <= 168 && decimal.Round(hours, 2) == hours;
}

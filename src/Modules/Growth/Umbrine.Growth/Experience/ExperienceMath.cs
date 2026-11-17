using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Experience;

/// <summary>Calculates estimated calendar-month use, taking the maximum rate on same-skill overlaps. It makes no assessment or approval decision.</summary>
internal static class ExperienceMath
{
    internal static decimal CalendarMonths(DateOnly start, DateOnly end)
    {
        decimal total = 0;
        for (var cursor = start; cursor <= end; )
        {
            var boundary = new DateOnly(cursor.Year, cursor.Month, 1).AddMonths(1);
            var through = boundary > end ? end.AddDays(1) : boundary;
            total +=
                (decimal)(through.DayNumber - cursor.DayNumber)
                / DateTime.DaysInMonth(cursor.Year, cursor.Month);
            cursor = through;
        }

        return total;
    }

    internal static ExperienceTotal Calculate(
        string skillSlug,
        string name,
        IEnumerable<ExperienceSnapshot> sources,
        ExperiencePolicy? policy
    )
    {
        var periods = sources
            .GroupBy(x => x.EntryId)
            .Select(g => g.OrderByDescending(x => x.Version).First())
            .Where(x => x.Content.Skills.Any(s => s.SkillSlug == skillSlug))
            .Select(x => new
            {
                Start = x.Content.StartsOn,
                End = x.Content.EndsOn.AddDays(1),
                Rate = Math.Min(
                    1m,
                    x.Content.Skills.Single(s => s.SkillSlug == skillSlug).ActiveMonths
                        / CalendarMonths(x.Content.StartsOn, x.Content.EndsOn)
                ),
            })
            .ToArray();
        var boundaries = periods
            .SelectMany(x => new[] { x.Start, x.End })
            .Distinct()
            .Order()
            .ToArray();
        decimal total = 0;
        for (var i = 0; i < boundaries.Length - 1; i++)
        {
            var start = boundaries[i];
            var rate = periods
                .Where(x => x.Start <= start && x.End > start)
                .Select(x => x.Rate)
                .DefaultIfEmpty(0)
                .Max();
            if (rate != 0)
                total += CalendarMonths(start, boundaries[i + 1].AddDays(-1)) * rate;
        }

        return new(
            skillSlug,
            name,
            decimal.Round(total, 4),
            policy is null ? null : decimal.Round(total / policy.ActiveMonthsPerXp, 4)
        );
    }
}

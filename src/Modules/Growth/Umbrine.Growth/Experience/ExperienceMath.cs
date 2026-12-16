using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Experience;

/// <summary>One dated estimate of active use of a single skill.</summary>
internal readonly record struct ExperiencePeriod(
    DateOnly StartsOn,
    DateOnly EndsOn,
    decimal ActiveMonths
);

/// <summary>Calculates estimated calendar-month use, taking the maximum rate on same-skill overlaps. It makes no assessment or approval decision.</summary>
/// <remarks>Calendar months take constant time per range and a total is O(n log n) in its periods, so cost does
/// not depend on how far back a period starts.</remarks>
internal static class ExperienceMath
{
    /// <summary>Counts each day as a fraction of its own calendar month; every whole month counts exactly one.</summary>
    internal static decimal CalendarMonths(DateOnly start, DateOnly end)
    {
        if (end < start)
            return 0;

        var startMonthDays = DateTime.DaysInMonth(start.Year, start.Month);
        var monthsBetween = (end.Year - start.Year) * 12 + end.Month - start.Month;
        if (monthsBetween == 0)
            return (decimal)(end.Day - start.Day + 1) / startMonthDays;

        return (decimal)(startMonthDays - start.Day + 1) / startMonthDays
            + (monthsBetween - 1)
            + (decimal)end.Day / DateTime.DaysInMonth(end.Year, end.Month);
    }

    /// <summary>Sums calendar months weighted by the highest active rate between consecutive period boundaries, so
    /// parallel periods of one skill never receive double credit.</summary>
    /// <remarks>A period's rate is its active months over its calendar months, capped at one. The total is
    /// unrounded.</remarks>
    internal static decimal Total(IReadOnlyCollection<ExperiencePeriod> periods)
    {
        var rates = new decimal[periods.Count];
        var events = new List<(DateOnly On, int Period, bool Starts)>(periods.Count * 2);
        var index = 0;
        foreach (var period in periods)
        {
            rates[index] = Math.Min(
                1m,
                period.ActiveMonths / CalendarMonths(period.StartsOn, period.EndsOn)
            );
            events.Add((period.StartsOn, index, true));
            events.Add((period.EndsOn.AddDays(1), index, false));
            index++;
        }

        events.Sort((a, b) => a.On.CompareTo(b.On));

        // Keyed by period too, so ending one period keeps an equal rate from a parallel period active.
        var active = new SortedSet<(decimal Rate, int Period)>();
        decimal total = 0;
        for (var i = 0; i < events.Count; )
        {
            var on = events[i].On;
            for (; i < events.Count && events[i].On == on; i++)
            {
                var item = (rates[events[i].Period], events[i].Period);
                if (events[i].Starts)
                    active.Add(item);
                else
                    active.Remove(item);
            }

            if (i < events.Count && active.Count > 0 && active.Max.Rate != 0)
                total += CalendarMonths(on, events[i].On.AddDays(-1)) * active.Max.Rate;
        }

        return total;
    }

    /// <summary>Rounds an aggregated total and its XP to four decimal places.</summary>
    internal static ExperienceTotal Result(
        string skillSlug,
        string name,
        decimal total,
        ExperiencePolicy? policy
    ) =>
        new(
            skillSlug,
            name,
            decimal.Round(total, 4),
            policy is null ? null : decimal.Round(total / policy.ActiveMonthsPerXp, 4)
        );

    /// <summary>Totals one skill over review source snapshots, using only the latest version of each entry.</summary>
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
            .Select(x => new ExperiencePeriod(
                x.Content.StartsOn,
                x.Content.EndsOn,
                x.Content.Skills.Single(s => s.SkillSlug == skillSlug).ActiveMonths
            ))
            .ToArray();

        return Result(skillSlug, name, Total(periods), policy);
    }
}

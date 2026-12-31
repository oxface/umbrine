using System.Collections;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.TimeReporting;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReportingTests;

public sealed class CalendarWorkingHoursTests
{
    private static readonly DayOfWeek[] Weekdays =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
    ];

    private static readonly Guid Porto = Guid.Parse("8f1d6c44-0d55-4a43-9f3a-2f1c7f0d1a01");
    private static readonly Guid Lisbon = Guid.Parse("8f1d6c44-0d55-4a43-9f3a-2f1c7f0d1a02");
    private static readonly ReportingDateRange March = ReportingDateRange.For(
        ReportingCoveragePeriod.Month,
        new(2027, 3, 1)
    );

    [Fact]
    public void ForPeople_CoveragePageOfPeople_ReadsStoredHolidaysOnce()
    {
        var shared = new CountingHolidays(SharedHolidays());
        var local = new CountingHolidays(LocationHolidays());
        var calendar = new WorkingCalendar("UTC", Weekdays, shared, 0, local);
        var profiles = Profiles().SelectMany(profile => Enumerable.Repeat(profile, 20)).ToArray();
        var ids = profiles.Select(_ => Guid.NewGuid()).ToArray();
        var locations = ids.Zip(profiles)
            .Where(pair => pair.Second.Location is not null)
            .ToDictionary(pair => pair.First, pair => pair.Second.Location!);

        var hours = CalendarWorkingHours.ForPeople(
            calendar,
            March,
            ReportingPolicy.Initial,
            ids,
            locations,
            Array.Empty<PersonnelEmploymentDates>().ToLookup(period => period.PersonId)
        );
        foreach (var id in ids)
            _ = hours[id].In(March);

        Assert.Equal(100, hours.Count);
        Assert.Equal(shared.Count, shared.ItemReads);
        Assert.Equal(local.Count, local.ItemReads);
    }

    [Fact]
    public void ForPeople_MultiLocationCalendar_KeepsSharedAndDatedLocationHolidays()
    {
        var calendar = new WorkingCalendar(
            "UTC",
            Weekdays,
            SharedHolidays(),
            0,
            LocationHolidays()
        );
        var profiles = Profiles();
        var ids = profiles.Select(_ => Guid.NewGuid()).ToArray();
        var locations = ids.Zip(profiles)
            .Where(pair => pair.Second.Location is not null)
            .ToDictionary(pair => pair.First, pair => pair.Second.Location!);

        var hours = CalendarWorkingHours.ForPeople(
            calendar,
            March,
            ReportingPolicy.Initial,
            ids,
            locations,
            Array.Empty<PersonnelEmploymentDates>().ToLookup(period => period.PersonId)
        );

        Assert.Equal(
            profiles.Select(profile => profile.ExpectedHours),
            ids.Select(id => hours[id].In(March))
        );
        Assert.Equal(0, hours[ids[3]].On(new(2027, 3, 10)));
        Assert.Equal(8, hours[ids[4]].On(new(2027, 3, 15)));
    }

    [Fact]
    public void ResolvedHolidays_DateOutsideThePeriod_IsRefused()
    {
        var calendar = new WorkingCalendar(
            "UTC",
            Weekdays,
            SharedHolidays(),
            0,
            LocationHolidays()
        );
        var resolved = calendar.ResolveHolidays(March.StartsOn, March.EndsOn);

        Assert.Equal(
            new EffectiveCalendarHoliday(new(2027, 3, 8), "Founders", new(2027, 3, 7)),
            resolved.Find(new(2027, 3, 8))
        );
        Assert.Equal(
            calendar
                .ResolveHolidays(_ => Porto)
                .Where(day => day.Date.Month == 3 && day.Date.Year == 2027),
            resolved.For(_ => Porto)
        );
        Assert.Throws<ArgumentOutOfRangeException>(() => resolved.Find(new(2027, 4, 1)));
    }

    // March 2027 has 23 weekdays; the default target spreads 40 weekly hours as 8 per weekday.
    private static Profile[] Profiles() =>
        [
            new(null, 21 * 8),
            new(Timeline((Porto, new(2027, 1, 1), null)), 20 * 8),
            new(Timeline((Lisbon, new(2027, 1, 1), null)), 19 * 8),
            new(
                Timeline(
                    (Porto, new(2027, 1, 1), new(2027, 3, 11)),
                    (Lisbon, new(2027, 3, 12), null)
                ),
                18 * 8
            ),
            new(
                Timeline(
                    (Lisbon, new(2027, 1, 1), new(2027, 3, 13)),
                    (Porto, new(2027, 3, 14), null)
                ),
                20 * 8
            ),
        ];

    private static CalendarHoliday[] SharedHolidays() =>
        [
            .. Enumerable
                .Range(2000, 40)
                .Where(year => year != 2027)
                .Select(year => new CalendarHoliday(new(year, 3, 1), "Spring", null)),
            new(new(2027, 3, 1), "Spring", null),
            new(new(2027, 3, 7), "Founders", new(2027, 3, 8)),
        ];

    private static CalendarHoliday[] LocationHolidays() =>
        [
            .. Enumerable
                .Range(2000, 40)
                .Where(year => year != 2027)
                .Select(year => new CalendarHoliday(new(year, 3, 10), "Porto day", null, Porto)),
            new(new(2027, 3, 1), "Porto spring", null, Porto),
            new(new(2027, 3, 10), "Porto day", null, Porto),
            new(new(2027, 3, 12), "Lisbon day", null, Lisbon),
            new(new(2027, 3, 14), "Lisbon weekend", new(2027, 3, 15), Lisbon),
        ];

    private static PersonnelLocationTimeline Timeline(
        params (Guid LocationId, DateOnly StartsOn, DateOnly? EndsOn)[] periods
    ) =>
        new(
            periods
                .Select(period => new PersonnelLocationPeriod(
                    period.LocationId,
                    period.StartsOn,
                    period.EndsOn
                ))
                .ToArray()
        );

    private sealed record Profile(PersonnelLocationTimeline? Location, decimal ExpectedHours);

    private sealed class CountingHolidays(CalendarHoliday[] items) : IReadOnlyList<CalendarHoliday>
    {
        public int ItemReads { get; private set; }

        public int Count => items.Length;

        public CalendarHoliday this[int index]
        {
            get
            {
                ItemReads++;
                return items[index];
            }
        }

        public IEnumerator<CalendarHoliday> GetEnumerator()
        {
            foreach (var item in items)
            {
                ItemReads++;
                yield return item;
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}

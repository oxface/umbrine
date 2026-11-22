import assert from 'node:assert/strict';
import test from 'node:test';
import {
  calendarMonths,
  organizationYear,
} from '../../apps/employee/src/features/handbook/calendar/calendar-year.ts';

void test('working calendar chooses the year in the organization time zone', () => {
  const now = new Date('2026-12-31T22:30:00Z');
  assert.equal(organizationYear('UTC', now), 2026);
  assert.equal(organizationYear('Europe/Kyiv', now), 2027);
});

void test('working calendar keeps leap day in February and gives holidays precedence', () => {
  const [january, february, march] = calendarMonths(2028, [1, 2, 3, 4, 5], ['2028-02-27']);
  assert.equal(january?.weeks.flat().filter(Boolean).length, 31);
  const leapDay = february?.weeks.flat().find((day) => day?.key === '2028-02-29');
  assert.equal(leapDay?.kind, 'working');
  assert.equal(february?.weeks.flat().find((day) => day?.key === '2028-02-27')?.kind, 'holiday');
  assert.equal(february?.weeks.flat().find((day) => day?.key === '2028-02-26')?.kind, 'off');
  assert.equal(march?.weeks[0]?.[2]?.key, '2028-03-01');
});

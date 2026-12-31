import assert from 'node:assert/strict';
import test from 'node:test';
import { ApiError, createDataClient } from '../../packages/api-client/src/data-client.ts';
import errors from '../../packages/i18n/src/errors.en.ts';
import {
  calendarMonths,
  organizationYear,
} from '../../apps/employee/src/features/working-calendar/calendar-dates.ts';
import {
  dateInYear,
  nextAvailableWorkingDay,
} from '../../apps/organization/src/features/organizations/calendar/calendar-dates.ts';

void test('working calendar budget refusals explain which holiday list to shorten', async () => {
  type CalendarPath = {
    '/working-calendar': {
      put: { responses: { 200: { content: { 'application/json': { version: number } } } } };
    };
  };
  const message = (code?: string) =>
    code && Object.hasOwn(errors, code)
      ? errors[code as keyof typeof errors]
      : errors['request.failed'];
  const refusal = async (code: string) => {
    const client = createDataClient<CalendarPath>(
      {
        baseUrl: 'https://organization.example.test',
        fetch: async () => Response.json({ type: `urn:umbrine:problem:${code}` }, { status: 422 }),
      },
      message,
    );
    return client.PUT('/working-calendar').then(
      () => assert.fail('The over-budget save must be refused.'),
      (error: unknown) => {
        assert.ok(error instanceof ApiError);
        assert.equal(error.code, code);
        return error.message;
      },
    );
  };

  assert.match(
    await refusal('organization.working-calendar.holiday-limit'),
    /across the shared list and all locations/,
  );
  assert.match(
    await refusal('organization.working-calendar.list-holiday-limit'),
    /The shared holidays or one location/,
  );
});

void test('working calendar chooses the year in the organization time zone', () => {
  const now = new Date('2026-12-31T22:30:00Z');
  assert.equal(organizationYear('UTC', now), 2026);
  assert.equal(organizationYear('Europe/Kyiv', now), 2027);
});

void test('working calendar distinguishes nominal and observed holidays and keeps leap day', () => {
  const [january, february, march] = calendarMonths(
    2028,
    [1, 2, 3, 4, 5],
    [
      { date: '2028-02-27', name: 'Foundation Day', observes: null },
      { date: '2028-02-28', name: 'Foundation Day', observes: '2028-02-27' },
    ],
  );
  assert.equal(january?.weeks.flat().filter(Boolean).length, 31);
  const leapDay = february?.weeks.flat().find((day) => day?.key === '2028-02-29');
  assert.equal(leapDay?.kind, 'working');
  assert.equal(
    february?.weeks.flat().find((day) => day?.key === '2028-02-27')?.kind,
    'holidayOnDayOff',
  );
  const observed = february?.weeks.flat().find((day) => day?.key === '2028-02-28');
  assert.equal(observed?.kind, 'observedHoliday');
  assert.equal(observed?.holidayName, 'Foundation Day');
  assert.equal(february?.weeks.flat().find((day) => day?.key === '2028-02-26')?.kind, 'off');
  assert.equal(march?.weeks[0]?.[2]?.key, '2028-03-01');
});

void test('copy preview requires a replacement for leap day and skips occupied observed dates', () => {
  assert.equal(dateInYear('2028-02-29', '2029'), '');
  assert.equal(dateInYear('2028-02-29', '2032'), '2032-02-29');
  assert.equal(
    nextAvailableWorkingDay('2028-02-27', [1, 2, 3, 4, 5], new Set(['2028-02-28'])),
    '2028-02-29',
  );
});

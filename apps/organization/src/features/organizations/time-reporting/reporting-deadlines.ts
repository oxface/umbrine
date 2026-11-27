import type { components } from '@umbrine/api-client/schema';
import { isWorkDate, reportingMonthFor, weekContaining } from '@umbrine/time-reporting-work';

type Rules = components['schemas']['ReportingDeadlines'];
export type DeadlineRollover = components['schemas']['ReportingDeadlineRollover'];
export type DeadlinePeriod = components['schemas']['ReportingCoveragePeriod'];

export type DeadlineOverrideFields = {
  period: DeadlinePeriod;
  periodDate: string;
  dueOn: string;
  time: string;
};

export function deadlineFields(rules: Rules | null | undefined) {
  const offset = Number(rules?.monthEnd?.daysBeforeEnd ?? 0);
  const monthEndTiming: 'before' | 'end' | 'after' =
    offset < 0 ? 'after' : offset > 0 || !rules?.monthEnd ? 'before' : 'end';

  return {
    reminderLeadHours: String(rules?.reminderLeadHours ?? 24),
    weeklyDay: rules?.weekly ? String(rules.weekly.day) : '',
    weeklyTime: rules?.weekly?.localTime.slice(0, 5) ?? '12:00',
    weeklyFollowing: rules?.weekly?.followingWeek ?? false,
    weeklyRollover: rules?.weekly?.rollover ?? 'KeepDate',
    monthEndEnabled: Boolean(rules?.monthEnd),
    monthEndTiming,
    monthEndOffset: String(Math.abs(offset)),
    monthEndTime: rules?.monthEnd?.localTime.slice(0, 5) ?? '12:00',
    monthEndWorkingDays: rules?.monthEnd?.workingDays ?? false,
    monthEndRollover: rules?.monthEnd?.rollover ?? 'KeepDate',
    overrides: (rules?.overrides ?? []).map((item): DeadlineOverrideFields => ({
      period: item.period,
      periodDate: item.periodStart,
      dueOn: item.dueOn,
      time: item.localTime.slice(0, 5),
    })),
  };
}

export type ReportingDeadlineFields = ReturnType<typeof deadlineFields>;

const timePattern = /^(?:[01]\d|2[0-3]):[0-5]\d$/;
const offsetPattern = /^(?:[0-9]|1[0-9]|2[0-7])$/;

export function deadlineRules(fields: ReportingDeadlineFields): Rules | undefined {
  if (
    !/^\d{1,3}$/.test(fields.reminderLeadHours) ||
    Number(fields.reminderLeadHours) > 168 ||
    (fields.weeklyDay && !timePattern.test(fields.weeklyTime)) ||
    (fields.monthEndEnabled &&
      (!timePattern.test(fields.monthEndTime) ||
        (fields.monthEndTiming !== 'end' && !offsetPattern.test(fields.monthEndOffset))))
  )
    return undefined;

  const seen = new Set<string>();
  const overrides: NonNullable<Rules['overrides']> = [];
  for (const item of fields.overrides) {
    if (!isWorkDate(item.periodDate) || !isWorkDate(item.dueOn) || !timePattern.test(item.time))
      return undefined;
    const periodStart =
      item.period === 'Week'
        ? weekContaining(item.periodDate).from
        : reportingMonthFor(item.periodDate);
    const key = `${item.period}:${periodStart}`;
    if (seen.has(key)) return undefined;

    seen.add(key);
    overrides.push({
      period: item.period,
      periodStart,
      dueOn: item.dueOn,
      localTime: `${item.time}:00`,
    });
  }

  return {
    weekly: fields.weeklyDay
      ? {
          day: Number(fields.weeklyDay),
          localTime: `${fields.weeklyTime}:00`,
          followingWeek: fields.weeklyFollowing,
          rollover: fields.weeklyRollover,
        }
      : null,
    monthEnd: fields.monthEndEnabled
      ? {
          daysBeforeEnd:
            fields.monthEndTiming === 'end'
              ? 0
              : Number(fields.monthEndOffset) * (fields.monthEndTiming === 'after' ? -1 : 1),
          localTime: `${fields.monthEndTime}:00`,
          workingDays: fields.monthEndWorkingDays,
          rollover: fields.monthEndRollover,
        }
      : null,
    overrides,
    reminderLeadHours: Number(fields.reminderLeadHours),
  };
}

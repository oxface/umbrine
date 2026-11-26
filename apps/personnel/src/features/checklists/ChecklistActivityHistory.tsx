import { useLocale, useTranslation } from '@umbrine/i18n';
import type { ChecklistCase, ChecklistWorkspace } from './api';

type Entry = ChecklistCase['history'][number];

export function ChecklistActivityHistory({
  entry,
  members,
}: {
  entry: Entry;
  members: ChecklistWorkspace['members'];
}) {
  const { t } = useTranslation('personnel');
  const locale = useLocale();
  const names = new Map(members.map((member) => [member.userId, member.name]));
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  return (
    <div className="grid gap-3">
      {(['activitiesBefore', 'activitiesAfter'] as const).map(
        (key) =>
          entry[key] && (
            <div key={key} className="grid gap-1">
              <h4 className="m-0 text-sm font-medium">{t(($) => $[`checklistHistory.${key}`])}</h4>
              <ul className="m-0 grid list-none gap-1 p-0 text-sm">
                {entry[key]!.map((activity) => (
                  <li key={activity.id} className="wrap-break-word">
                    {activity.title} · {t(($) => $[`onboarding.kind.${activity.kind}`])} ·{' '}
                    {activity.assigneeId
                      ? (names.get(activity.assigneeId) ?? activity.assigneeId)
                      : t(($) => $['onboarding.unassigned'])}{' '}
                    · {dates.format(new Date(`${activity.dueOn}T00:00:00Z`))}
                  </li>
                ))}
              </ul>
            </div>
          ),
      )}
    </div>
  );
}

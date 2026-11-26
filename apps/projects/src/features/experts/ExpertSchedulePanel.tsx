import { useLocale, useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useExpertScheduleContext } from './useExpertRequests';

export function ExpertSchedulePanel({
  organizationSlug,
  people,
  startsOn,
  endsOn,
}: {
  organizationSlug: string;
  people: readonly { personId: string; displayName: string }[];
  startsOn: string;
  endsOn: string;
}) {
  const { t } = useTranslation('projects');
  const locale = useLocale();
  const context = useExpertScheduleContext(
    organizationSlug,
    people.map((person) => person.personId),
    startsOn,
    endsOn,
  );
  const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const hours = new Intl.NumberFormat(locale, { style: 'unit', unit: 'hour', unitDisplay: 'long' });
  const range = (start: string, end: string) => date.formatRange(new Date(start), new Date(end));
  if (!context.isEnabled) return null;

  return (
    <section
      className="grid gap-3 rounded-xl border border-border bg-card p-4"
      aria-label={t(($) => $.expertScheduleContext)}
    >
      <h3 className="m-0 text-sm font-semibold">{t(($) => $.expertScheduleContext)}</h3>
      <QueryContent state={context} loading={t(($) => $.expertLoadingScheduleContext)}>
        {(records) => {
          const byPerson = new Map(records.map((item) => [item.personId, item]));
          return (
            <ul className="m-0 grid list-none gap-3 divide-y divide-border p-0">
              {people.map((person) => {
                const item = byPerson.get(person.personId);
                return (
                  <li key={person.personId} className="grid gap-2 pb-3 last:pb-0">
                    <h4 className="m-0 text-sm font-medium">{person.displayName}</h4>
                    {!item ? (
                      <p className="m-0 text-sm text-muted-foreground">
                        {t(($) => $.expertScheduleStale)}
                      </p>
                    ) : item.assignments === null && item.unavailability === null ? (
                      <p className="m-0 text-sm text-muted-foreground">
                        {t(($) => $.expertScheduleLimited)}
                      </p>
                    ) : (
                      <dl className="m-0 grid gap-3 text-sm">
                        {item.assignments && (
                          <div>
                            <dt className="text-muted-foreground">
                              {t(($) => $.expertAssignmentOverlaps)}
                            </dt>
                            <dd className="m-0">
                              {item.assignments.length === 0 ? (
                                t(($) => $.expertNoAssignmentOverlaps)
                              ) : (
                                <ul className="m-0 grid list-none gap-1 p-0">
                                  {item.assignments.map((assignment, index) => (
                                    <li className="wrap-break-word" key={index}>
                                      {t(($) => $.expertAssignmentOverlap, {
                                        project: assignment.projectName,
                                        responsibility: assignment.responsibility,
                                        dates: range(assignment.startsOn, assignment.endsOn),
                                      })}
                                    </li>
                                  ))}
                                </ul>
                              )}
                            </dd>
                          </div>
                        )}
                        {item.unavailability && (
                          <div>
                            <dt className="text-muted-foreground">
                              {t(($) => $.expertUnavailability)}
                            </dt>
                            <dd className="m-0">
                              {item.unavailability.length === 0 ? (
                                t(($) => $.expertNoUnavailability)
                              ) : (
                                <ul className="m-0 grid list-none gap-1 p-0">
                                  {item.unavailability.map((period, index) => {
                                    const dates = range(period.startsOn, period.endsOn);
                                    return (
                                      <li key={index}>
                                        {period.hours === null
                                          ? dates
                                          : t(($) => $.expertPartialUnavailability, {
                                              dates,
                                              hours: hours.format(Number(period.hours)),
                                            })}
                                      </li>
                                    );
                                  })}
                                </ul>
                              )}
                            </dd>
                          </div>
                        )}
                      </dl>
                    )}
                  </li>
                );
              })}
            </ul>
          );
        }}
      </QueryContent>
    </section>
  );
}

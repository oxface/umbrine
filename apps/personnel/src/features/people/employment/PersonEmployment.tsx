import { useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { employmentApi, type EmploymentPeriod } from './api';
import { ChecklistPanel } from '../../checklists/ChecklistPanel';
import { usePersonnelPermissions } from '../usePersonnelPermissions';
import { RecordEmploymentEndPanel } from './RecordEmploymentEndPanel';

export function PersonEmployment({
  organizationSlug,
  personSlug,
}: {
  organizationSlug: string;
  personSlug: string;
}) {
  const { t } = useTranslation('personnel');
  const { t: common } = useTranslation('common');
  const locale = useLocale();
  const { user } = useAccount();
  const client = useQueryClient();
  const path = { organizationSlug, personSlug };
  const scope = [user.id, organizationSlug, personSlug];
  const queryKey = ['person-employment', ...scope];
  const query = useQuery({
    queryKey,
    queryFn: () => employmentApi.get(path),
    meta: { errorDisplay: 'inline' },
  });
  const { canMaintainOffboardingPresets } = usePersonnelPermissions(organizationSlug);
  const [selectedPeriod, selectPeriod] = useState<string>();
  const [ending, setEnding] = useState<EmploymentPeriod>();
  const [saved, setSaved] = useState(false);
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const format = (value: string) => dates.format(new Date(`${value}T00:00:00Z`));

  return (
    <div className="grid gap-4">
      <Card role="region" aria-label={t(($) => $['employment.title'])}>
        <CardHeader className="flex flex-wrap items-center justify-between gap-3">
          <h2 className="m-0 text-base font-semibold">{t(($) => $['employment.title'])}</h2>
          {saved && <SaveStatus state="saved" label={common(($) => $['activity.saved'])} />}
        </CardHeader>
        <CardContent>
          <QueryContent state={query} loading={t(($) => $['employment.loading'])}>
            {({ periods, canRecordEnd }) =>
              periods.length === 0 ? (
                <p className="m-0 text-sm">{t(($) => $['employment.empty'])}</p>
              ) : (
                <ul className="m-0 grid list-none gap-3 p-0">
                  {periods.map((period) => {
                    const reason = period.departureReason;
                    return (
                      <li
                        key={period.id}
                        className="flex flex-wrap items-center justify-between gap-4 rounded-lg border border-border p-4"
                      >
                        <dl className="m-0 grid gap-x-8 gap-y-2 sm:grid-flow-col sm:auto-cols-max">
                          <div>
                            <dt className="text-xs text-muted-foreground">
                              {t(($) => $['employment.start'])}
                            </dt>
                            <dd className="m-0 text-sm font-medium">{format(period.startOn)}</dd>
                          </div>
                          <div>
                            <dt className="text-xs text-muted-foreground">
                              {t(($) => $['employment.end'])}
                            </dt>
                            <dd className="m-0 text-sm font-medium">
                              {period.endOn ? format(period.endOn) : t(($) => $['employment.open'])}
                            </dd>
                          </div>
                          {reason && (
                            <div>
                              <dt className="text-xs text-muted-foreground">
                                {t(($) => $['employment.departureReason'])}
                              </dt>
                              <dd className="m-0 text-sm font-medium">
                                {t(($) => $[`employment.departure.${reason}`])}
                              </dd>
                            </div>
                          )}
                        </dl>
                        {canRecordEnd && period.endOn && (
                          <Button
                            variant="outline"
                            aria-pressed={selectedPeriod === period.id}
                            onClick={() => selectPeriod(period.id)}
                          >
                            {t(($) => $['offboarding.open'])}
                          </Button>
                        )}
                        {canRecordEnd && !period.endOn && (
                          <Button
                            variant="outline"
                            onClick={() => {
                              setSaved(false);
                              setEnding(period);
                            }}
                          >
                            {t(($) => $['employment.recordEnd'])}
                          </Button>
                        )}
                      </li>
                    );
                  })}
                </ul>
              )
            }
          </QueryContent>
          {ending && (
            <RecordEmploymentEndPanel
              period={ending}
              path={path}
              onClose={() => setEnding(undefined)}
              onSaved={async (workspace) => {
                await client.cancelQueries({ queryKey });
                client.setQueryData(queryKey, workspace);
                setEnding(undefined);
                setSaved(true);
                await client.invalidateQueries({ queryKey: ['person-history', ...scope] });
              }}
            />
          )}
        </CardContent>
      </Card>
      {selectedPeriod && query.data?.canRecordEnd && (
        <ChecklistPanel
          key={selectedPeriod}
          {...path}
          periodId={selectedPeriod}
          process="offboarding"
          canMaintainPresets={canMaintainOffboardingPresets}
        />
      )}
    </div>
  );
}

import { useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import {
  employmentApi,
  type EmploymentPeriod,
  type ExistingEmploymentSource,
  type PersonEmploymentWorkspace,
} from './api';
import { ChecklistPanel } from '../../checklists/ChecklistPanel';
import { usePersonnelPermissions } from '../usePersonnelPermissions';
import { RecordEmploymentEndPanel } from './RecordEmploymentEndPanel';
import { RecordExistingEmploymentPanel } from './RecordExistingEmploymentPanel';
import { EmploymentCorrectionReviewPanel } from './EmploymentCorrectionReviewPanel';
import { ProposeEmploymentCorrectionPanel } from './ProposeEmploymentCorrectionPanel';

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
  const [recordingExisting, setRecordingExisting] = useState(false);
  const [saved, setSaved] = useState(false);
  const [correcting, setCorrecting] = useState<
    EmploymentPeriod & { existingSource: ExistingEmploymentSource }
  >();
  const [reviewing, setReviewing] = useState<string>();
  const review = query.data?.pendingCorrections.find((item) => item.correctionId === reviewing);
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const format = (value: string) => dates.format(new Date(`${value}T00:00:00Z`));

  async function onSaved(workspace: PersonEmploymentWorkspace) {
    await client.cancelQueries({ queryKey });
    client.setQueryData(queryKey, workspace);
    setEnding(undefined);
    setRecordingExisting(false);
    setCorrecting(undefined);
    setReviewing(undefined);
    setSaved(true);
    await client.invalidateQueries({ queryKey: ['person-history', ...scope] });
  }

  return (
    <div className="grid gap-4">
      <Card role="region" aria-label={t(($) => $['employment.title'])}>
        <CardHeader className="flex flex-wrap items-center justify-between gap-3">
          <h2 className="m-0 text-base font-semibold">{t(($) => $['employment.title'])}</h2>
          <div className="flex flex-wrap items-center gap-3">
            {saved && <SaveStatus state="saved" label={common(($) => $['activity.saved'])} />}
            {query.data?.canRecordExisting && (
              <Button
                variant="outline"
                onClick={() => {
                  setSaved(false);
                  setRecordingExisting(true);
                }}
              >
                {t(($) => $['employment.recordExisting'])}
              </Button>
            )}
          </div>
        </CardHeader>
        <CardContent>
          <QueryContent state={query} loading={t(($) => $['employment.loading'])}>
            {({ periods, canRecordEnd, canProposeCorrection, pendingCorrections }) =>
              periods.length === 0 ? (
                <p className="m-0 text-sm">{t(($) => $['employment.empty'])}</p>
              ) : (
                <ul className="m-0 grid list-none gap-3 p-0">
                  {periods.map((period) => {
                    const reason = period.departureReason;
                    const source = period.existingSource;
                    const correction = pendingCorrections.find(
                      (item) => item.periodId === period.id,
                    );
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
                          {source && (
                            <div>
                              <dt className="text-xs text-muted-foreground">
                                {t(($) => $['employment.existingSource'])}
                              </dt>
                              <dd className="m-0 text-sm font-medium">
                                {t(($) => $[`employment.source.${source}`])}
                              </dd>
                            </div>
                          )}
                        </dl>
                        <div className="flex flex-wrap gap-2">
                          {correction ? (
                            <Button
                              variant="outline"
                              onClick={() => {
                                setSaved(false);
                                setReviewing(correction.correctionId);
                              }}
                            >
                              {t(($) => $['employment.correction.review'])}
                            </Button>
                          ) : (
                            source &&
                            canProposeCorrection && (
                              <Button
                                variant="outline"
                                onClick={() => {
                                  setSaved(false);
                                  setCorrecting({ ...period, existingSource: source });
                                }}
                              >
                                {t(($) => $['employment.correction.propose'])}
                              </Button>
                            )
                          )}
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
                        </div>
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
              onSaved={onSaved}
            />
          )}
          {correcting && (
            <ProposeEmploymentCorrectionPanel
              path={path}
              period={correcting}
              onClose={() => setCorrecting(undefined)}
              onSaved={onSaved}
            />
          )}
          {review && (
            <EmploymentCorrectionReviewPanel
              key={review.correctionId}
              path={path}
              correction={review}
              onClose={() => setReviewing(undefined)}
              onSaved={onSaved}
            />
          )}
          {recordingExisting && (
            <RecordExistingEmploymentPanel
              path={path}
              onClose={() => setRecordingExisting(false)}
              onSaved={onSaved}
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

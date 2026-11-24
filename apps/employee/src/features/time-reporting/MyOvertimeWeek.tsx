import { useState } from 'react';
import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import {
  formatWorkDate,
  OvertimeRequestTable,
  useOvertimeWeek,
  type ActualOvertimeCandidate,
} from '@umbrine/time-reporting-work';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { TextField } from '@umbrine/ui/components/text-field';
import { ActualOvertimeEditor } from './ActualOvertimeEditor';
import { AdvanceOvertimeEditor } from './AdvanceOvertimeEditor';

export function MyOvertimeWeek({
  organizationSlug,
  initialDate,
  today,
}: {
  organizationSlug: string;
  initialDate: string;
  today: string;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const [date, setDate] = useState(initialDate);
  const [actualEditor, setActualEditor] = useState<ActualOvertimeCandidate[]>();
  const [advanceEditor, setAdvanceEditor] = useState(false);
  const [outcome, setOutcome] = useState<'overtimeRequestSent' | 'advanceOvertimeApplied'>();
  const week = useOvertimeWeek(organizationSlug, date);

  return (
    <Card size="sm">
      <CardContent className="grid gap-3">
        <CollectionToolbar className="items-end justify-between">
          <TextField
            type="date"
            label={t(($) => $.weekContaining)}
            value={date}
            min="0001-01-01"
            max="9999-12-31"
            onChange={(value) => {
              setDate(value || initialDate);
              setOutcome(undefined);
            }}
          />
          <div className="flex flex-wrap gap-2">
            {!!week.data?.candidates.length && (
              <Button
                type="button"
                variant="outline"
                onClick={() => {
                  setOutcome(undefined);
                  setActualEditor(week.data?.candidates);
                }}
              >
                {t(($) => $.requestOvertime)}
              </Button>
            )}
            <Button
              type="button"
              onClick={() => {
                setOutcome(undefined);
                setAdvanceEditor(true);
              }}
            >
              {t(($) => $.requestPlannedOvertime)}
            </Button>
          </div>
        </CollectionToolbar>
        {outcome && (
          <p role="status" className="m-0 text-sm text-muted-foreground">
            {t(($) => $[outcome])}
          </p>
        )}
        <QueryContent state={week} loading={t(($) => $.overtimeLoading)}>
          {({
            startsOn,
            endsOn,
            expectedHours,
            acceptedAbsenceHours,
            actualWorkedHours,
            excessHours,
            unrequestedHours,
            requests,
          }) => {
            const totals = [
              ['expectedHours', expectedHours],
              ['acceptedAbsenceHours', acceptedAbsenceHours],
              ['actualWorkedHours', actualWorkedHours],
              ['excessHours', excessHours],
              ['unrequestedOvertimeHours', unrequestedHours],
            ] as const;

            return (
              <>
                <p className="m-0 text-xs text-muted-foreground">
                  {t(($) => $.datesInView, {
                    start: formatWorkDate(locale, startsOn),
                    end: formatWorkDate(locale, endsOn),
                  })}
                </p>
                <dl className="m-0 grid grid-cols-2 gap-3 rounded-lg bg-muted/50 p-3 text-sm lg:grid-cols-5">
                  {totals.map(([label, amount]) => (
                    <div className="min-w-0" key={label}>
                      <dt className="text-xs text-muted-foreground">{t(($) => $[label])}</dt>
                      <dd className="m-0 font-semibold tabular-nums">
                        {t(($) => $.hoursAmount, { hours: formatNumber(Number(amount), locale) })}
                      </dd>
                    </div>
                  ))}
                </dl>
                {requests.length ? (
                  <OvertimeRequestTable requests={requests} />
                ) : (
                  <p className="m-0 text-sm text-muted-foreground">
                    {t(($) => $.noOvertimeRequests)}
                  </p>
                )}
              </>
            );
          }}
        </QueryContent>
        {actualEditor && (
          <ActualOvertimeEditor
            organizationSlug={organizationSlug}
            candidates={actualEditor}
            onClose={() => setActualEditor(undefined)}
            onRequested={(appliedAdvance) => {
              setActualEditor(undefined);
              setOutcome(appliedAdvance ? 'advanceOvertimeApplied' : 'overtimeRequestSent');
            }}
          />
        )}
        {advanceEditor && (
          <AdvanceOvertimeEditor
            organizationSlug={organizationSlug}
            initialDate={date >= today ? date : today}
            today={today}
            onClose={() => setAdvanceEditor(false)}
            onRequested={(workDate) => {
              setAdvanceEditor(false);
              setDate(workDate);
              setOutcome('overtimeRequestSent');
            }}
          />
        )}
      </CardContent>
    </Card>
  );
}

import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import {
  formatWorkDate,
  formatReportingMonth,
  isOvertimeDecidable,
  OvertimeRequestStatus,
  OvertimeRequestTable,
  overtimeRequestKind,
  useDecideOvertime,
  useOvertimeApprovals,
  type OvertimeRequest,
} from '@umbrine/time-reporting-work';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';

export function ProjectOvertimeApprovals({
  organizationSlug,
  month,
}: {
  organizationSlug: string;
  month: string;
}) {
  const { t } = useTranslation('timeReporting');
  const approvals = useOvertimeApprovals(organizationSlug, month);
  const [requestId, setRequestId] = useState<string>();

  return (
    <Card size="sm">
      <CardContent className="grid gap-3">
        <QueryContent state={approvals} loading={t(($) => $.overtimeLoading)}>
          {(requests) => {
            const request = requests.find((item) => item.id === requestId);
            return (
              <>
                {requests.length ? (
                  <OvertimeRequestTable
                    requests={requests}
                    onOpen={(item) => setRequestId(item.id)}
                  />
                ) : (
                  <p className="m-0 text-sm text-muted-foreground">
                    {t(($) => $.noOvertimeRequests)}
                  </p>
                )}
                {request && (
                  <OvertimeDecisionPanel
                    key={request.id}
                    organizationSlug={organizationSlug}
                    request={request}
                    onClose={() => setRequestId(undefined)}
                  />
                )}
              </>
            );
          }}
        </QueryContent>
      </CardContent>
    </Card>
  );
}

function OvertimeDecisionPanel({
  organizationSlug,
  request,
  onClose,
}: {
  organizationSlug: string;
  request: OvertimeRequest;
  onClose: () => void;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const [expectedVersion] = useState(request.version);
  const [refusing, setRefusing] = useState(false);
  const save = useDecideOvertime(organizationSlug, request.id);
  const form = useForm({
    defaultValues: { note: '' },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync({
          expectedVersion,
          decision: refusing ? 'Refused' : 'Approved',
          reason: value.note.trim() || null,
        });
        form.reset();
        onClose();
      } catch {
        // Keep the note available with the failed decision.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || save.isPending);
  const hours = (value: number | string) =>
    t(($) => $.hoursAmount, { hours: formatNumber(Number(value), locale) });
  const details = [
    ['person', request.personName],
    ['project', request.projectName],
    ['overtimeRequestKind', t(($) => $[overtimeRequestKind(request)])],
    [request.entryId ? 'workDate' : 'plannedWorkDate', formatWorkDate(locale, request.workDate)],
    ['article', request.articleName],
    [
      request.adjustmentMonth ? 'adjustmentWorkedHours' : 'entryWorkedHours',
      request.entryHours != null ? hours(request.entryHours) : undefined,
    ],
    ['overtimeHours', hours(request.hours)],
  ] as const;

  return (
    <RecordPanel title={t(($) => $.overtimeDetails)} busy={save.isPending} onClose={onClose}>
      <div className="grid gap-4">
        <dl className="m-0 grid grid-cols-[auto_minmax(0,1fr)] items-baseline gap-x-4 gap-y-2 text-sm">
          {details.map(([label, value]) =>
            value == null ? null : (
              <div key={label} className="contents">
                <dt className="text-muted-foreground">{t(($) => $[label])}</dt>
                <dd className="m-0 wrap-break-word">{value}</dd>
              </div>
            ),
          )}
          {request.adjustmentMonth && (
            <>
              <dt className="text-muted-foreground">{t(($) => $.month)}</dt>
              <dd className="m-0">{formatReportingMonth(locale, request.adjustmentMonth)}</dd>
              <dt className="text-muted-foreground">{t(($) => $.originalWorkweek)}</dt>
              <dd className="m-0">{formatWorkDate(locale, request.weekStart)}</dd>
            </>
          )}
        </dl>
        <OvertimeRequestStatus request={request} />
        {request.description && (
          <p className="m-0 text-sm wrap-break-word whitespace-pre-wrap">{request.description}</p>
        )}
        {isOvertimeDecidable(request) && (
          <form
            className="grid gap-3 border-t border-border pt-3"
            onSubmit={(event) => {
              event.preventDefault();
              void form.handleSubmit();
            }}
          >
            <form.Field
              name="note"
              validators={{
                onSubmit: ({ value }) =>
                  refusing && !value.trim() ? t(($) => $.overtimeRefusalReasonRequired) : undefined,
              }}
            >
              {(field) => (
                <FormTextField
                  field={field}
                  label={t(($) => $.overtimeDecisionNote)}
                  rows={3}
                  maxLength={2000}
                  disabled={save.isPending}
                />
              )}
            </form.Field>
            <ErrorMessage error={save.error} />
            <div className="flex flex-wrap gap-2">
              <Button type="submit" disabled={save.isPending}>
                {t(($) => $[refusing ? 'refuseOvertime' : 'approveOvertime'])}
              </Button>
              <Button
                type="button"
                variant="outline"
                disabled={save.isPending}
                onClick={() => setRefusing(!refusing)}
              >
                {t(($) => $[refusing ? 'cancel' : 'refuseOvertime'])}
              </Button>
            </div>
          </form>
        )}
      </div>
    </RecordPanel>
  );
}

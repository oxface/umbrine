import { useState } from 'react';
import { useMutation } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@umbrine/ui/components/table';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import {
  checklistApi,
  type ChecklistAddress,
  type ChecklistCase,
  type ChecklistWorkspace,
} from './api';
import { ChecklistChangeReview } from './ChecklistChangeReview';

type Version = ChecklistCase['version'];
// A typed date stays bound to the case version and date the coordinator reviewed when the edit
// began or the activity was chosen, so a newer value is never replaced without a fresh confirmation.
type Reviewed = { reviewedVersion: Version; reviewedDate: string };
type Edit =
  | ({ kind: 'changeDate'; date: string } & Reviewed)
  | ({ kind: 'adjustDeadline'; date: string; activityId: string } & Reviewed);
type Action =
  | { kind: 'changeDate'; expectedVersion: Version; date: string }
  | { kind: 'adjustDeadline'; expectedVersion: Version; date: string; activityId: string }
  | { kind: 'applyDeadlines'; expectedVersion: Version };

export function ChecklistDateControls({
  address,
  item,
  busy,
  onSaved,
  onConflict,
}: {
  address: ChecklistAddress;
  item: ChecklistCase;
  busy: boolean;
  onSaved: (workspace: ChecklistWorkspace) => Promise<void>;
  onConflict: () => Promise<void>;
}) {
  const { t } = useTranslation('personnel');
  const locale = useLocale();
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const showDate = (date: string) => {
    const value = new Date(`${date}T00:00:00Z`);
    return Number.isNaN(value.getTime()) ? date : dates.format(value);
  };
  const [edit, setEdit] = useState<Edit>();
  const api = checklistApi(address);
  const mutation = useMutation({
    mutationFn: (action: Action) => {
      const { expectedVersion } = action;
      if (action.kind === 'changeDate')
        return api.changeDate({ expectedVersion, date: action.date });
      if (action.kind === 'adjustDeadline')
        return api.adjustDeadline({
          expectedVersion,
          activityId: action.activityId,
          dueOn: action.date,
        });

      return api.applyDeadlines({ expectedVersion });
    },
    onSuccess: async (next) => {
      setEdit(undefined);
      await onSaved(next);
    },
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409) return onConflict();
    },
    meta: { errorDisplay: 'inline' },
  });

  const outstanding = item.activities.filter((row) => !row.completedAt);
  const proposed = outstanding.filter((row) => row.proposedDueOn);
  const current =
    edit?.kind === 'adjustDeadline'
      ? outstanding.find((row) => row.id === edit.activityId)?.dueOn
      : item.anchorOn;
  const changed = Boolean(edit?.date && current && edit.date !== current);
  const stale = Boolean(
    edit &&
    (edit.kind === 'changeDate' || edit.activityId) &&
    String(edit.reviewedVersion) !== String(item.version),
  );
  useUnsavedChanges(Boolean(edit?.date && edit.date !== edit.reviewedDate) || mutation.isPending);
  const disabled = busy || mutation.isPending;
  const anchorLabel = t(
    ($) => $[address.process === 'offboarding' ? 'checklistDates.end' : 'checklistDates.joining'],
  );

  return (
    <>
      <div className="flex flex-wrap gap-2">
        <Button
          size="sm"
          variant="outline"
          disabled={disabled}
          onClick={() => {
            mutation.reset();
            setEdit({
              kind: 'changeDate',
              date: item.anchorOn,
              reviewedVersion: item.version,
              reviewedDate: item.anchorOn,
            });
          }}
        >
          {anchorLabel}
        </Button>
        {outstanding.length > 0 && (
          <Button
            size="sm"
            variant="outline"
            disabled={disabled}
            onClick={() => {
              mutation.reset();
              setEdit({
                kind: 'adjustDeadline',
                activityId: '',
                date: '',
                reviewedVersion: item.version,
                reviewedDate: '',
              });
            }}
          >
            {t(($) => $['checklistDates.adjust'])}
          </Button>
        )}
      </div>
      {proposed.length > 0 && (
        <section
          aria-label={t(($) => $['checklistDates.proposed'])}
          className="grid gap-3 rounded-lg border border-border p-3"
        >
          <h3 className="m-0 text-sm font-semibold">{t(($) => $['checklistDates.proposed'])}</h3>
          <Table
            className="[&_td:first-child]:whitespace-normal"
            aria-label={t(($) => $['checklistDates.proposed'])}
          >
            <TableHeader>
              <TableRow>
                <TableHead>{t(($) => $['onboarding.activity'])}</TableHead>
                <TableHead>{t(($) => $['checklistDates.before'])}</TableHead>
                <TableHead>{t(($) => $['checklistDates.after'])}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {proposed.map((row) => (
                <TableRow key={row.id}>
                  <TableCell>{row.title}</TableCell>
                  <TableCell>{showDate(row.dueOn)}</TableCell>
                  <TableCell>{showDate(row.proposedDueOn!)}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
          <Button
            size="sm"
            className="w-fit"
            disabled={disabled}
            onClick={() =>
              // The click applies the proposal set displayed at this moment.
              mutation.mutate({ kind: 'applyDeadlines', expectedVersion: item.version })
            }
          >
            {t(($) => $['checklistDates.apply'])}
          </Button>
        </section>
      )}
      {!edit && <ErrorMessage error={mutation.error} />}
      {edit && (
        <RecordPanel
          title={edit.kind === 'changeDate' ? anchorLabel : t(($) => $['checklistDates.adjust'])}
          description={
            edit.kind === 'changeDate' ? t(($) => $['checklistDates.dateHelp']) : undefined
          }
          busy={disabled}
          onClose={() => {
            mutation.reset();
            setEdit(undefined);
          }}
        >
          <form
            className="grid gap-4"
            onSubmit={(event) => {
              event.preventDefault();
              if (!changed || stale || disabled) return;

              const expectedVersion = edit.reviewedVersion;
              mutation.mutate(
                edit.kind === 'changeDate'
                  ? { kind: 'changeDate', expectedVersion, date: edit.date }
                  : {
                      kind: 'adjustDeadline',
                      expectedVersion,
                      date: edit.date,
                      activityId: edit.activityId,
                    },
              );
            }}
          >
            {edit.kind === 'adjustDeadline' && (
              <FieldSelect
                label={t(($) => $['onboarding.activity'])}
                value={edit.activityId}
                disabled={disabled}
                options={outstanding.map((row) => ({ value: row.id, label: row.title }))}
                onChange={(activityId) => {
                  const dueOn = outstanding.find((row) => row.id === activityId)?.dueOn ?? '';
                  setEdit({
                    kind: 'adjustDeadline',
                    activityId,
                    date: dueOn,
                    reviewedVersion: item.version,
                    reviewedDate: dueOn,
                  });
                }}
              />
            )}
            <TextField
              label={
                edit.kind === 'changeDate'
                  ? t(($) => $['checklistDates.newDate'])
                  : t(($) => $['onboarding.dueOn'])
              }
              value={edit.date}
              type="date"
              disabled={disabled || !current}
              onChange={(date) => setEdit({ ...edit, date })}
            />
            {stale && (
              <ChecklistChangeReview
                disabled={disabled}
                rows={[
                  {
                    label: t(($) => $['checklistDates.reviewedDate']),
                    value: showDate(edit.reviewedDate),
                  },
                  {
                    label: t(($) => $['checklistDates.currentDate']),
                    value: current ? showDate(current) : t(($) => $['onboarding.completed']),
                  },
                  ...(edit.date
                    ? [
                        {
                          label: t(($) => $['checklistDates.proposedDate']),
                          value: showDate(edit.date),
                        },
                      ]
                    : []),
                ]}
                onConfirm={() => {
                  // Rebase onto the case just reviewed. Typed input is kept; an untouched draft
                  // follows the current value, and a completed activity can no longer be adjusted.
                  mutation.reset();
                  const reviewed = { reviewedVersion: item.version, reviewedDate: current ?? '' };
                  const untouched = edit.date === edit.reviewedDate;
                  setEdit(
                    edit.kind === 'adjustDeadline' && !current
                      ? { ...edit, ...reviewed, activityId: '', date: '' }
                      : { ...edit, ...reviewed, date: untouched ? (current ?? '') : edit.date },
                  );
                }}
              />
            )}
            {!stale && <ErrorMessage error={mutation.error} />}
            <Button type="submit" className="w-fit" disabled={disabled || stale || !changed}>
              {t(
                ($) =>
                  $[
                    edit.kind === 'changeDate'
                      ? 'checklistDates.saveDate'
                      : 'checklistDates.saveDeadline'
                  ],
              )}
            </Button>
          </form>
        </RecordPanel>
      )}
    </>
  );
}

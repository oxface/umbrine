import { useState } from 'react';
import { Link } from '@tanstack/react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { TextField } from '@umbrine/ui/components/text-field';
import { checklistApi, type ChecklistWorkspace, type ChecklistProcess } from './api';
import { ChecklistActivities } from './ChecklistActivities';
import { ChecklistActivityHistory } from './ChecklistActivityHistory';
import { ChecklistDateControls } from './ChecklistDateControls';
import { ChecklistDraftEditor } from './ChecklistDraftEditor';
import { ChecklistProbationWarning } from './ChecklistProbationWarning';
import { ChecklistReassignment } from './ChecklistReassignment';
import { OffboardingAccess } from './OffboardingAccess';
import { OffboardingHandover } from './OffboardingHandover';

const historyLabels = {
  'draft-created': 'onboarding.history.created',
  'draft-revised': 'onboarding.history.revised',
  'activity-reassigned': 'checklistAssignment.changed',
  started: 'history.started',
  closed: 'history.closed',
  cancelled: 'history.cancelled',
  'external-confirmed': 'onboarding.history.external',
  'manager-satisfied': 'onboarding.history.manager',
  'manager-reopened': 'onboarding.history.reopened',
  'date-changed': 'checklistDates.changed',
  'deadline-adjusted': 'checklistDates.adjusted',
  'deadlines-applied': 'checklistDates.applied',
} as const;

function historyLabel(action: string, process: 'onboarding' | 'offboarding') {
  const key = historyLabels[action.split('.')[1] as keyof typeof historyLabels];
  if (key === 'history.started' || key === 'history.closed' || key === 'history.cancelled')
    return `${process}.${key}` as const;

  return key ?? (`${process}.history.unknown` as const);
}

type Intent =
  | { kind: 'draft'; presetId: string; presetVersion: number | string; employmentPeriodId: string }
  | { kind: 'start' | 'close'; expectedVersion: number | string }
  | { kind: 'cancel'; expectedVersion: number | string; reason: string };

export function ChecklistPanel({
  organizationSlug,
  personSlug,
  canMaintainPresets,
  periodId,
  process = 'onboarding',
}: {
  organizationSlug: string;
  personSlug: string;
  canMaintainPresets: boolean;
  periodId?: string;
  process?: ChecklistProcess;
}) {
  const { t } = useTranslation('personnel');
  const { t: common } = useTranslation('common');
  const locale = useLocale();
  const client = useQueryClient();
  const { user } = useAccount();
  const path = { organizationSlug, personSlug };
  const address = { ...path, periodId, process };
  const api = checklistApi(address);
  const queryKey = ['person-checklist', user.id, organizationSlug, personSlug, process, periodId];
  const query = useQuery({
    queryKey,
    queryFn: api.read,
    meta: { errorDisplay: 'inline' },
    retry: false,
    refetchInterval: (query) => {
      const access = query.state.data?.membershipAccess;
      return access?.isActive && access.suspensionAt ? 15_000 : false;
    },
  });
  const [presetId, setPresetId] = useState('');
  const [editing, setEditing] = useState(false);
  const [cancelReason, setCancelReason] = useState<string>();
  const [saved, setSaved] = useState(false);
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  async function accept(next: ChecklistWorkspace) {
    await client.cancelQueries({ queryKey });
    client.setQueryData(queryKey, next);
    setSaved(true);
    setEditing(false);
    setCancelReason(undefined);
  }
  const action = useMutation({
    mutationFn: (intent: Intent) => {
      if (intent.kind === 'draft') {
        const { presetId, presetVersion, employmentPeriodId } = intent;
        return api.draft({ presetId, presetVersion, employmentPeriodId });
      }
      if (intent.kind === 'cancel')
        return api.cancel({
          expectedVersion: intent.expectedVersion,
          reason: intent.reason,
        });

      return api[intent.kind]({ expectedVersion: intent.expectedVersion });
    },
    onSuccess: accept,
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409)
        return client.invalidateQueries({ queryKey });
    },
    meta: { errorDisplay: 'inline' },
  });

  if (query.error instanceof ApiError && query.error.status === 403) {
    return (
      <Card size="sm">
        <CardContent className="grid gap-3">
          <p className="m-0 text-sm">{t(($) => $[`${process}.coordinatorRequired`])}</p>
          <Link
            to="/organizations/$organizationSlug/people/$personSlug"
            params={path}
            search={{ tab: 'responsible-hr' }}
            className="w-fit text-sm text-primary hover:underline"
          >
            {t(($) => $['onboarding.openResponsibleHr'])}
          </Link>
        </CardContent>
      </Card>
    );
  }

  return (
    <QueryContent state={query} loading={t(($) => $[`${process}.loading`])}>
      {({
        employment,
        anchorOn,
        case: item,
        presets,
        members,
        membershipAccess,
        handover,
        probationWarning,
      }) => {
        const preset = presets.find((option) => option.id === presetId);
        const departureReason = employment?.departureReason;
        const suggested = departureReason
          ? presets.filter((option) => option.departureReason === departureReason)
          : [];
        const remaining = departureReason
          ? presets.filter((option) => option.departureReason !== departureReason)
          : presets;
        const editable = item?.state === 'Draft';
        const active = item?.state === 'Active';
        return (
          <div className="grid min-w-0 gap-4">
            <Card size="sm">
              <CardHeader className="flex flex-wrap items-start justify-between gap-3">
                <h2 className="m-0 text-base font-semibold">{t(($) => $[`${process}.title`])}</h2>
                <div className="flex flex-wrap items-center gap-2">
                  {saved && <SaveStatus state="saved" label={common(($) => $['activity.saved'])} />}
                  {item && (
                    <Badge variant="outline">{t(($) => $[`onboarding.state.${item.state}`])}</Badge>
                  )}
                </div>
              </CardHeader>
              <CardContent className="grid min-w-0 gap-4">
                {anchorOn ? (
                  <p className="m-0 text-sm text-muted-foreground">
                    {t(($) => $[`${process}.joiningDate`], {
                      date: dates.format(new Date(`${anchorOn}T00:00:00Z`)),
                    })}
                  </p>
                ) : (
                  <p className="m-0 text-sm">{t(($) => $[`${process}.noEmployment`])}</p>
                )}
                {probationWarning && (
                  <ChecklistProbationWarning
                    organizationSlug={organizationSlug}
                    warning={probationWarning}
                  />
                )}
                {process === 'offboarding' && employment && (
                  <OffboardingAccess
                    access={membershipAccess}
                    reviewCutoff={Boolean(
                      item?.accessCutoffToReview &&
                      item.accessCutoffToReview === membershipAccess?.suspensionAt,
                    )}
                    cancelled={item?.state === 'Cancelled'}
                  />
                )}
                {handover && (
                  <OffboardingHandover
                    handover={handover}
                    refreshing={query.isFetching}
                    onRefresh={() => void query.refetch()}
                  />
                )}
                {!item && employment && anchorOn && (
                  <div className="grid max-w-lg gap-3">
                    <FieldSelect
                      label={t(($) => $['onboarding.preset'])}
                      value={presetId}
                      options={[
                        ...suggested.map((option) => ({
                          value: option.id,
                          label: t(($) => $['offboarding.suggestedPreset'], { name: option.name }),
                        })),
                        ...remaining.map((option) => ({ value: option.id, label: option.name })),
                      ]}
                      onChange={setPresetId}
                      emptyText={t(($) => $[`${process}.noPresets`])}
                      disabled={action.isPending}
                    />
                    {canMaintainPresets && (
                      <Link
                        to={
                          process === 'offboarding'
                            ? '/organizations/$organizationSlug/offboarding/presets'
                            : '/organizations/$organizationSlug/onboarding/presets'
                        }
                        params={{ organizationSlug }}
                        className="w-fit text-sm text-primary hover:underline"
                      >
                        {t(($) => $[`${process}.presets`])}
                      </Link>
                    )}
                    <Button
                      className="w-fit"
                      disabled={!preset || action.isPending}
                      onClick={() =>
                        preset &&
                        action.mutate({
                          kind: 'draft',
                          presetId: preset.id,
                          presetVersion: preset.version,
                          employmentPeriodId: employment.id,
                        })
                      }
                    >
                      {t(($) => $[`${process}.createDraft`])}
                    </Button>
                  </div>
                )}
                {item && active && (
                  <ChecklistDateControls
                    address={address}
                    item={item}
                    busy={action.isPending}
                    onSaved={async (workspace) => {
                      await accept(workspace);
                      await Promise.all([
                        client.invalidateQueries({
                          queryKey: ['person-employment', user.id, organizationSlug, personSlug],
                        }),
                        client.invalidateQueries({
                          queryKey: ['person-history', user.id, organizationSlug, personSlug],
                        }),
                      ]);
                    }}
                    onConflict={() => client.invalidateQueries({ queryKey })}
                  />
                )}
                {item && <ChecklistActivities item={item} members={members} process={process} />}
                {item && active && (
                  <ChecklistReassignment
                    address={address}
                    item={item}
                    members={members}
                    busy={action.isPending}
                    onSaved={accept}
                    onConflict={() => client.invalidateQueries({ queryKey })}
                  />
                )}
                {item && (editable || active) && (
                  <div className="flex flex-wrap items-center gap-2">
                    {editable && (
                      <Button
                        variant="outline"
                        disabled={action.isPending}
                        onClick={() => setEditing(true)}
                      >
                        {t(($) => $['onboarding.editDraft'])}
                      </Button>
                    )}
                    <Button
                      disabled={
                        action.isPending ||
                        item.activities.some((row) =>
                          editable ? !row.assigneeId : !row.completedAt,
                        )
                      }
                      onClick={() =>
                        action.mutate({
                          kind: editable ? 'start' : 'close',
                          expectedVersion: item.version,
                        })
                      }
                    >
                      {t(($) => $[`${process}.${editable ? 'start' : 'close'}`])}
                    </Button>
                    <Button
                      variant="ghost"
                      disabled={action.isPending}
                      onClick={() => {
                        action.reset();
                        setCancelReason('');
                      }}
                    >
                      {t(($) => $[`${process}.cancel`])}
                    </Button>
                  </div>
                )}
                {cancelReason === undefined && <ErrorMessage error={action.error} />}
              </CardContent>
            </Card>
            {item && (
              <AuditHistory
                title={t(($) => $[`${process}.history`])}
                entries={item.history}
                pending={false}
                error={null}
                actorName={(id) => members.find((member) => member.userId === id)?.name}
                renderEvent={(entry) => ({
                  title: t(($) => $[historyLabel(entry.action, process)]),
                  details:
                    entry.activitiesBefore || entry.activitiesAfter ? (
                      <ChecklistActivityHistory entry={entry} members={members} />
                    ) : entry.previousDate ||
                      entry.deadlineChanges?.length ||
                      entry.suspensionAt ? (
                      <div className="grid gap-1">
                        {entry.previousDate && entry.newDate && (
                          <div>
                            {t(($) => $['checklistDates.moved'], {
                              before: entry.previousDate,
                              after: entry.newDate,
                            })}
                          </div>
                        )}
                        {entry.deadlineChanges?.map((change) => (
                          <div key={change.activityId}>
                            {change.title} · {t(($) => $['checklistDates.moved'], change)}
                          </div>
                        ))}
                        {entry.suspensionAt && (
                          <div>
                            {t(($) => $['checklistDates.cutoffFlagged'], {
                              cutoff: formatDateTime(entry.suspensionAt, undefined, locale),
                            })}
                          </div>
                        )}
                      </div>
                    ) : (
                      (entry.activity ?? entry.note)
                    ),
                })}
              />
            )}
            {item && editable && editing && (
              <ChecklistDraftEditor
                address={address}
                item={item}
                members={members}
                onSaved={accept}
                onClose={() => setEditing(false)}
              />
            )}
            {item && cancelReason !== undefined && (
              <RecordPanel
                title={t(($) => $[`${process}.cancel`])}
                busy={action.isPending}
                onClose={() => {
                  action.reset();
                  setCancelReason(undefined);
                }}
              >
                <form
                  className="grid gap-4"
                  onSubmit={(event) => {
                    event.preventDefault();
                    if (cancelReason.trim() && !action.isPending)
                      action.mutate({
                        kind: 'cancel',
                        expectedVersion: item.version,
                        reason: cancelReason,
                      });
                  }}
                >
                  <TextField
                    label={t(($) => $['onboarding.cancelReason'])}
                    rows={3}
                    value={cancelReason}
                    onChange={setCancelReason}
                    maxLength={2000}
                  />
                  <ErrorMessage error={action.error} />
                  <Button
                    type="submit"
                    variant="destructive"
                    className="w-fit"
                    disabled={!cancelReason.trim() || action.isPending}
                  >
                    {t(($) => $[`${process}.cancel`])}
                  </Button>
                </form>
              </RecordPanel>
            )}
          </div>
        );
      }}
    </QueryContent>
  );
}

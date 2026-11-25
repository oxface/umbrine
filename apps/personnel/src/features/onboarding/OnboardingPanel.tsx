import { useState } from 'react';
import { Link } from '@tanstack/react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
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
import { onboardingApi, type OnboardingWorkspace } from './api';
import { OnboardingActivities } from './OnboardingActivities';
import { OnboardingDraftEditor } from './OnboardingDraftEditor';

const historyLabels = {
  'onboarding.draft-created': 'onboarding.history.created',
  'onboarding.draft-revised': 'onboarding.history.revised',
  'onboarding.started': 'onboarding.history.started',
  'onboarding.closed': 'onboarding.history.closed',
  'onboarding.cancelled': 'onboarding.history.cancelled',
  'onboarding.external-confirmed': 'onboarding.history.external',
  'onboarding.manager-satisfied': 'onboarding.history.manager',
  'onboarding.manager-reopened': 'onboarding.history.reopened',
} as const;

type Intent =
  | { kind: 'draft'; presetId: string; presetVersion: number | string; employmentPeriodId: string }
  | { kind: 'start' | 'close'; expectedVersion: number | string }
  | { kind: 'cancel'; expectedVersion: number | string; reason: string };

export function OnboardingPanel({
  organizationSlug,
  personSlug,
  canMaintainPresets,
}: {
  organizationSlug: string;
  personSlug: string;
  canMaintainPresets: boolean;
}) {
  const { t } = useTranslation('personnel');
  const { t: common } = useTranslation('common');
  const locale = useLocale();
  const client = useQueryClient();
  const { user } = useAccount();
  const path = { organizationSlug, personSlug };
  const queryKey = ['person-onboarding', user.id, organizationSlug, personSlug];
  const query = useQuery({
    queryKey,
    queryFn: () => onboardingApi.read(path),
    meta: { errorDisplay: 'inline' },
    retry: false,
  });
  const [presetId, setPresetId] = useState('');
  const [editing, setEditing] = useState(false);
  const [cancelReason, setCancelReason] = useState<string>();
  const [saved, setSaved] = useState(false);
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  async function accept(next: OnboardingWorkspace) {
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
        return onboardingApi.draft(path, { presetId, presetVersion, employmentPeriodId });
      }
      if (intent.kind === 'cancel')
        return onboardingApi.cancel(path, {
          expectedVersion: intent.expectedVersion,
          reason: intent.reason,
        });

      return onboardingApi[intent.kind](path, { expectedVersion: intent.expectedVersion });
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
          <p className="m-0 text-sm">{t(($) => $['onboarding.coordinatorRequired'])}</p>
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
    <QueryContent state={query} loading={t(($) => $['onboarding.loading'])}>
      {({ employment, case: item, presets, members }) => {
        const preset = presets.find((option) => option.id === presetId);
        const editable = item?.state === 'Draft';
        const active = item?.state === 'Active';
        return (
          <div className="grid min-w-0 gap-4">
            <Card size="sm">
              <CardHeader className="flex flex-wrap items-start justify-between gap-3">
                <h2 className="m-0 text-base font-semibold">{t(($) => $['onboarding.title'])}</h2>
                <div className="flex flex-wrap items-center gap-2">
                  {saved && <SaveStatus state="saved" label={common(($) => $['activity.saved'])} />}
                  {item && (
                    <Badge variant="outline">{t(($) => $[`onboarding.state.${item.state}`])}</Badge>
                  )}
                </div>
              </CardHeader>
              <CardContent className="grid min-w-0 gap-4">
                {employment ? (
                  <p className="m-0 text-sm text-muted-foreground">
                    {t(($) => $['onboarding.joiningDate'], {
                      date: dates.format(new Date(`${employment.startOn}T00:00:00Z`)),
                    })}
                  </p>
                ) : (
                  <p className="m-0 text-sm">{t(($) => $['onboarding.noEmployment'])}</p>
                )}
                {!item && employment && (
                  <div className="grid max-w-lg gap-3">
                    <FieldSelect
                      label={t(($) => $['onboarding.preset'])}
                      value={presetId}
                      options={presets.map((option) => ({ value: option.id, label: option.name }))}
                      onChange={setPresetId}
                      emptyText={t(($) => $['onboarding.noPresets'])}
                      disabled={action.isPending}
                    />
                    {canMaintainPresets && (
                      <Link
                        to="/organizations/$organizationSlug/onboarding/presets"
                        params={{ organizationSlug }}
                        className="w-fit text-sm text-primary hover:underline"
                      >
                        {t(($) => $['onboarding.presets'])}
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
                      {t(($) => $['onboarding.createDraft'])}
                    </Button>
                  </div>
                )}
                {item && <OnboardingActivities item={item} members={members} />}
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
                      {t(($) => $[editable ? 'onboarding.start' : 'onboarding.close'])}
                    </Button>
                    <Button
                      variant="ghost"
                      disabled={action.isPending}
                      onClick={() => {
                        action.reset();
                        setCancelReason('');
                      }}
                    >
                      {t(($) => $['onboarding.cancel'])}
                    </Button>
                  </div>
                )}
                {cancelReason === undefined && <ErrorMessage error={action.error} />}
              </CardContent>
            </Card>
            {item && (
              <AuditHistory
                title={t(($) => $['onboarding.history'])}
                entries={item.history}
                pending={false}
                error={null}
                actorName={(id) => members.find((member) => member.userId === id)?.name}
                renderEvent={(entry) => ({
                  title: t(
                    ($) =>
                      $[
                        historyLabels[entry.action as keyof typeof historyLabels] ??
                          'onboarding.history.unknown'
                      ],
                  ),
                  details: entry.activity ?? entry.note,
                })}
              />
            )}
            {item && editable && editing && (
              <OnboardingDraftEditor
                organizationSlug={organizationSlug}
                personSlug={personSlug}
                item={item}
                members={members}
                onSaved={accept}
                onClose={() => setEditing(false)}
              />
            )}
            {item && cancelReason !== undefined && (
              <RecordPanel
                title={t(($) => $['onboarding.cancel'])}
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
                    {t(($) => $['onboarding.cancel'])}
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

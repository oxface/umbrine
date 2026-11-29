import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { client } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader, CardTitle } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useHiringPermissions } from '../../shared/access/useHiringPermissions';
import { hireHandoffKey, workflowsApi, type HireHandoff } from './api';

export function HireHandoffView({
  organizationSlug,
  considerationSlug,
}: {
  organizationSlug: string;
  considerationSlug: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const permissions = useHiringPermissions(organizationSlug);
  const queryClient = useQueryClient();
  const key = hireHandoffKey(account.user.id, organizationSlug, considerationSlug);
  const canManage = !permissions.error && permissions.data?.includes('personnel.people.manage');
  const query = useQuery({
    queryKey: key,
    queryFn: async () => (await workflowsApi.handoff(organizationSlug, considerationSlug)) ?? null,
    enabled: !!canManage,
    meta: { errorDisplay: 'inline' },
  });
  if (!canManage) return null;
  return (
    <QueryContent state={query} loading={t(($) => $['workflow.loading'])}>
      {(record) =>
        record && (
          <HandoffRecord
            organizationSlug={organizationSlug}
            considerationSlug={considerationSlug}
            record={record}
            onSaved={(value) => queryClient.setQueryData(key, value)}
          />
        )
      }
    </QueryContent>
  );
}

function HandoffRecord({
  organizationSlug,
  considerationSlug,
  record,
  onSaved,
}: {
  organizationSlug: string;
  considerationSlug: string;
  record: HireHandoff;
  onSaved: (record: HireHandoff) => void;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const [personSlug, setPersonSlug] = useState('');
  const people = useQuery({
    queryKey: ['hire-person-selection', account.user.id, organizationSlug],
    queryFn: () =>
      client.GET('/api/organizations/{organizationSlug}/personnel/people', {
        params: { path: { organizationSlug } },
      }),
    enabled: !record.personSlug && !record.sourceCorrectionPending,
    meta: { errorDisplay: 'inline' },
  });
  const apply = useMutation({
    mutationFn: () =>
      workflowsApi.applyHandoff(organizationSlug, considerationSlug, {
        expectedVersion: record.version,
        existingPersonSlug: personSlug || null,
      }),
    onSuccess: onSaved,
    meta: { errorDisplay: 'inline' },
  });
  const personnelOrigin = String(import.meta.env.VITE_PERSONNEL_ORIGIN ?? '').replace(/\/+$/, '');
  const base = `${personnelOrigin}/organizations/${encodeURIComponent(organizationSlug)}`;
  const probationSearch = new URLSearchParams({
    person: record.personSlug ?? '',
    period: record.employmentPeriodId ?? '',
    start: record.startOn,
  });
  return (
    <Card>
      <CardHeader>
        <CardTitle>{t(($) => $['workflow.handoff'])}</CardTitle>
      </CardHeader>
      <CardContent className="grid gap-4">
        <div>
          <p className="m-0 font-medium">{record.candidateName}</p>
          {record.contactEmail && <p className="m-0 text-sm">{record.contactEmail}</p>}
          <p className="m-0 text-sm">
            {t(($) => $['workflow.startDate'])} · {record.startOn}
          </p>
        </div>
        {record.sourceWithdrawn && (
          <p role="status" className="m-0 text-sm text-muted-foreground">
            {t(($) => $['workflow.withdrawnAfterHandoff'])}
          </p>
        )}
        {record.personSlug ? (
          <div className="flex flex-wrap gap-3">
            <a
              className={buttonVariants({ variant: 'outline' })}
              href={`${base}/people/${encodeURIComponent(record.personSlug)}`}
            >
              {t(($) => $['workflow.openPerson'])}
            </a>
            {!record.sourceWithdrawn && (
              <a
                className={buttonVariants({ variant: 'outline' })}
                href={`${base}/people/${encodeURIComponent(record.personSlug)}?tab=onboarding`}
              >
                {t(($) => $['workflow.openOnboarding'])}
              </a>
            )}
            {!record.sourceWithdrawn && (
              <a
                className={buttonVariants()}
                href={`${base}/probation?${probationSearch.toString()}`}
              >
                {t(($) => $['workflow.openProbation'])}
              </a>
            )}
          </div>
        ) : record.sourceCorrectionPending ? (
          <p role="status" className="m-0 text-sm">
            {t(($) => $['workflow.handoffCorrectionPending'])}
          </p>
        ) : (
          <>
            <FieldSelect
              label={t(($) => $['workflow.personChoice'])}
              value={personSlug}
              onChange={setPersonSlug}
              options={[
                { value: '', label: t(($) => $['workflow.createPerson']) },
                ...(people.data ?? [])
                  .filter((person) => person.status.toLowerCase() !== 'draft')
                  .map((person) => ({
                    value: person.slug,
                    label: person.displayName,
                  })),
              ]}
              loading={people.isPending}
              disabled={apply.isPending}
            />
            <ErrorMessage error={apply.error ?? people.error} />
            <Button
              className="justify-self-start"
              disabled={apply.isPending || !people.isSuccess}
              onClick={() => apply.mutate()}
            >
              {t(($) => $['workflow.recordEmployment'])}
            </Button>
          </>
        )}
      </CardContent>
    </Card>
  );
}

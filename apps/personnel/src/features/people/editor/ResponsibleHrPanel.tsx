import { Trash2Icon, UserPlusIcon, RefreshCwIcon } from 'lucide-react';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { Item, ItemContent, ItemTitle } from '@umbrine/ui/components/item';
import { Empty, EmptyTitle } from '@umbrine/ui/components/empty';
import { useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardHeader, CardContent, CardDescription } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { PeoplePicker } from '@umbrine/ui/components/people-picker';
import { personCandidateOptions } from './person-candidate-options';
import { api, ApiError, type Person } from '../api';
import type { usePersonEditor } from './usePersonEditor';

export function ResponsibleHrPanel({
  organizationSlug,
  person,
  canAssign,
  editor,
}: {
  organizationSlug: string;
  person: Person;
  canAssign: boolean;
  editor: ReturnType<typeof usePersonEditor>;
}) {
  const { t } = useTranslation('personnel');
  const account = useAccount();
  const client = useQueryClient();
  const [selected, setSelected] = useState('');
  const [assigning, setAssigning] = useState(false);
  const candidates = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['hr-candidates', account.user.id, organizationSlug],
    queryFn: () => api.responsibleHrCandidates(organizationSlug),
    enabled: canAssign && assigning,
  });
  const available = candidates.error
    ? []
    : (candidates.data ?? []).filter(
        (x) => !person.responsibleHr.some((hr) => hr.userId === x.userId),
      );
  const member = available.find((x) => x.userId === selected);
  const { hrChange } = editor;
  const blocked =
    editor.dirty ||
    editor.save.isPending ||
    editor.apply.isPending ||
    editor.accountChange.isPending ||
    !!editor.save.error;
  const change = (userId: string, isAssigned: boolean) =>
    hrChange.mutate(
      { userId, isAssigned, expectedVersion: editor.version },
      {
        onSuccess: () => {
          setSelected('');
          setAssigning(false);
        },
      },
    );
  return (
    <Card role="region" aria-label={t(($) => $['hr.title'])}>
      <CardHeader>
        <h2 className="m-0 text-base font-semibold">{t(($) => $['hr.title'])}</h2>
        <CardDescription>{t(($) => $['hr.description'])}</CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-5">
        {person.responsibleHr.length === 0 && (
          <Empty>
            <EmptyTitle>{t(($) => $['hr.empty'])}</EmptyTitle>
          </Empty>
        )}
        <ul className="m-0 flex list-none flex-col gap-3 p-0">
          {person.responsibleHr.map((hr) => (
            <li key={hr.userId}>
              <Item>
                <ItemContent>
                  <ItemTitle>
                    {hr.displayName ??
                      t(($) => $['personHistory.accountReference'], { id: hr.userId })}
                  </ItemTitle>
                  <p className="mb-0 mt-1 text-xs text-muted-foreground">
                    {t(($) => $[hr.isActive ? 'accountLink.active' : 'accountLink.inactive'])}
                  </p>
                </ItemContent>
                {canAssign && (
                  <Button
                    variant="outline"
                    size="sm"
                    aria-label={t(($) => $['hr.removePerson'], {
                      name: hr.displayName ?? hr.userId,
                    })}
                    disabled={blocked || hrChange.isPending}
                    onClick={() => change(hr.userId, false)}
                  >
                    <Trash2Icon aria-hidden="true" />
                    {t(($) => $['hr.remove'])}
                  </Button>
                )}
              </Item>
            </li>
          ))}
        </ul>
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $['hr.noGrant'])}</p>
        {!assigning && <ErrorMessage error={hrChange.error} />}
        {!assigning && hrChange.isSuccess && (
          <p role="status" className="text-sm">
            {t(($) => $['hr.updated'])}
          </p>
        )}
        {canAssign && (
          <Button
            variant="outline"
            className="self-start"
            disabled={blocked || hrChange.isPending}
            onClick={() => setAssigning(true)}
          >
            <UserPlusIcon aria-hidden="true" />
            {t(($) => $['hr.assign'])}
          </Button>
        )}
        {canAssign && assigning && (
          <RecordPanel
            title={t(($) => $['hr.assign'])}
            description={t(($) => $['hr.noGrant'])}
            busy={hrChange.isPending}
            onClose={() => {
              setAssigning(false);
              setSelected('');
            }}
          >
            <div className="flex flex-col items-stretch gap-3 sm:flex-row sm:items-end">
              <div className="min-w-0 flex-1 space-y-2">
                <PeoplePicker
                  id="hr-member"
                  label={t(($) => $['hr.member'])}
                  placeholder={t(($) => $['hr.choose'])}
                  emptyText={t(($) => $['hr.none'])}
                  items={personCandidateOptions(available, t)}
                  value={selected}
                  onChange={setSelected}
                  currentUserId={account.user.id}
                  showConnections
                  disabled={hrChange.isPending || candidates.isPending || !!candidates.error}
                />
              </div>
              <Button
                disabled={blocked || hrChange.isPending || !member}
                onClick={() => member && change(member.userId, true)}
              >
                <UserPlusIcon aria-hidden="true" />
                {t(($) => $['hr.assign'])}
              </Button>
            </div>
            {candidates.isPending && <p role="status">{t(($) => $['hr.loading'])}</p>}
            <ErrorMessage error={candidates.error ?? hrChange.error} />
            {candidates.error && (
              <Button
                variant="outline"
                disabled={candidates.isFetching}
                onClick={() => void candidates.refetch()}
              >
                <RefreshCwIcon aria-hidden="true" />
                {t(($) => $['accountLink.retry'])}
              </Button>
            )}
            {hrChange.error instanceof ApiError && hrChange.error.status === 409 && (
              <Button
                variant="outline"
                disabled={blocked || hrChange.isPending}
                onClick={async () => {
                  hrChange.reset();
                  await client.invalidateQueries({
                    queryKey: ['person', account.user.id, organizationSlug, person.slug],
                  });
                }}
              >
                <RefreshCwIcon aria-hidden="true" />
                {t(($) => $['accountLink.refresh'])}
              </Button>
            )}
            {blocked && (
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $['hr.saveDraftFirst'])}
              </p>
            )}
            {hrChange.isPending && <p role="status">{t(($) => $['hr.saving'])}</p>}
            {hrChange.isSuccess && (
              <p role="status" className="m-0 text-sm text-muted-foreground">
                {t(($) => $['hr.updated'])}
              </p>
            )}
          </RecordPanel>
        )}
      </CardContent>
    </Card>
  );
}

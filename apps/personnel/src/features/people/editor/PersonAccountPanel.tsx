import { RefreshCwIcon, BanIcon, XIcon, LinkIcon } from 'lucide-react';
import { useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardHeader, CardContent, CardDescription } from '@umbrine/ui/components/card';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { PeoplePicker } from '@umbrine/ui/components/people-picker';
import { personCandidateOptions } from './person-candidate-options';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogCancel,
  AlertDialogAction,
} from '@umbrine/ui/components/alert-dialog';
import { api, ApiError, type Person } from '../api';
import type { usePersonEditor } from './usePersonEditor';

export function PersonAccountPanel({
  organizationSlug,
  person,
  canLink,
  editor,
}: {
  organizationSlug: string;
  person: Person;
  canLink: boolean;
  editor: ReturnType<typeof usePersonEditor>;
}) {
  const { t } = useTranslation('personnel');
  const account = useAccount();
  const client = useQueryClient();
  const [selected, setSelected] = useState('');
  const [reason, setReason] = useState('');
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [confirm, setConfirm] = useState<{
    kind: 'link' | 'unlink';
    userId: string;
    displayName: string;
    expectedVersion: Person['version'];
  } | null>(null);
  const candidates = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['account-candidates', account.user.id, organizationSlug],
    queryFn: () => api.accountCandidates(organizationSlug),
    enabled: canLink && !person.linkedAccount,
  });
  const { accountChange } = editor;
  const blocked =
    editor.dirty ||
    editor.save.isPending ||
    editor.apply.isPending ||
    editor.hrChange.isPending ||
    !!editor.save.error;
  const pending = accountChange.isPending;
  // Hide cached directory results when the current request loses permission or fails.
  const available = candidates.error ? [] : (candidates.data ?? []);
  const member = available.find((x) => x.userId === selected);
  const link = person.linkedAccount;
  const changed = () => {
    if (!confirm) return;
    setConfirmOpen(false);
    const expectedVersion = confirm.expectedVersion;
    if (confirm.kind === 'unlink')
      accountChange.mutate({ reason, expectedVersion }, { onSuccess: () => setReason('') });
    else
      accountChange.mutate(
        { userId: confirm.userId, expectedVersion },
        {
          onSuccess: () => {
            setSelected('');
          },
        },
      );
  };

  return (
    <Card role="region" aria-label={t(($) => $['accountLink.title'])}>
      <CardHeader>
        <h2 className="m-0 text-base font-semibold">{t(($) => $['accountLink.title'])}</h2>
        <CardDescription>{t(($) => $['accountLink.description'])}</CardDescription>
      </CardHeader>
      <CardContent className="grid gap-4">
        {link ? (
          <div className="space-y-1">
            <p className="m-0 wrap-break-word font-medium">
              {link.displayName ??
                t(($) => $['personHistory.accountReference'], { id: link.userId })}
            </p>
            <p className="m-0 text-xs text-muted-foreground">
              {t(($) => $[link.isActive ? 'accountLink.active' : 'accountLink.inactive'])}
            </p>
          </div>
        ) : (
          <p className="m-0 text-sm">{t(($) => $['accountLink.unlinked'])}</p>
        )}
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $['accountLink.noAccessChange'])}
        </p>
        {canLink && (
          <>
            {!link && (
              <>
                <div className="grid gap-2">
                  <PeoplePicker
                    id="account-member"
                    label={t(($) => $['accountLink.member'])}
                    placeholder={t(($) => $['accountLink.choose'])}
                    emptyText={t(($) => $['accountLink.none'])}
                    items={personCandidateOptions(available, t)}
                    value={selected}
                    onChange={setSelected}
                    currentUserId={account.user.id}
                    showConnections
                    disabled={pending || candidates.isPending || !!candidates.error}
                  />
                </div>
                {candidates.isPending && <p role="status">{t(($) => $['accountLink.loading'])}</p>}
                <ErrorMessage error={candidates.error} />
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
              </>
            )}
            <ErrorMessage error={accountChange.error} />
            {accountChange.error instanceof ApiError && accountChange.error.status === 409 && (
              <Button
                variant="outline"
                disabled={blocked || pending}
                onClick={async () => {
                  accountChange.reset();
                  await client.invalidateQueries({
                    queryKey: ['person', account.user.id, organizationSlug, person.slug],
                  });
                  await candidates.refetch();
                }}
              >
                <RefreshCwIcon aria-hidden="true" />
                {t(($) => $['accountLink.refresh'])}
              </Button>
            )}
            {blocked && (
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $['accountLink.saveDraftFirst'])}
              </p>
            )}
            {pending && <p role="status">{t(($) => $['accountLink.saving'])}</p>}
            {accountChange.isSuccess && <p role="status">{t(($) => $['accountLink.changed'])}</p>}
            <Button
              className="justify-self-start"
              variant={link ? 'outline' : 'default'}
              disabled={blocked || pending || (!link && !member)}
              onClick={() => {
                const target = link ?? member;
                if (!target) return;
                setReason('');
                setConfirmOpen(true);
                setConfirm({
                  kind: link ? 'unlink' : 'link',
                  userId: target.userId,
                  displayName: target.displayName ?? target.userId,
                  expectedVersion: editor.version,
                });
              }}
            >
              {link ? <BanIcon aria-hidden="true" /> : <LinkIcon aria-hidden="true" />}
              {t(($) => $[link ? 'accountLink.unlink' : 'accountLink.link'])}
            </Button>
            <AlertDialog open={confirmOpen} onOpenChange={setConfirmOpen}>
              <AlertDialogContent>
                <AlertDialogHeader>
                  <AlertDialogTitle>
                    {t(
                      ($) =>
                        $[
                          confirm?.kind === 'unlink'
                            ? 'accountLink.unlinkTitle'
                            : 'accountLink.confirmTitle'
                        ],
                    )}
                  </AlertDialogTitle>
                  <AlertDialogDescription>
                    {t(
                      ($) =>
                        $[
                          confirm?.kind === 'unlink'
                            ? 'accountLink.unlinkDescription'
                            : 'accountLink.confirmDescription'
                        ],
                      { member: confirm?.displayName ?? '' },
                    )}
                  </AlertDialogDescription>
                </AlertDialogHeader>
                {confirm?.kind === 'unlink' && (
                  <div className="space-y-2">
                    <label htmlFor="account-unlink-reason">
                      {t(($) => $['accountLink.reason'])}
                    </label>
                    <Input
                      id="account-unlink-reason"
                      value={reason}
                      maxLength={500}
                      onChange={(e) => setReason(e.currentTarget.value)}
                    />
                  </div>
                )}
                <AlertDialogFooter>
                  <AlertDialogCancel>
                    <XIcon aria-hidden="true" />
                    {t(($) => $['accountLink.cancel'])}
                  </AlertDialogCancel>
                  <AlertDialogAction
                    variant={confirm?.kind === 'unlink' ? 'destructive' : 'default'}
                    disabled={
                      blocked ||
                      pending ||
                      !confirm ||
                      (confirm.kind === 'unlink' && !reason.trim())
                    }
                    onClick={changed}
                  >
                    {confirm?.kind === 'unlink' ? (
                      <BanIcon aria-hidden="true" />
                    ) : (
                      <LinkIcon aria-hidden="true" />
                    )}
                    {t(
                      ($) =>
                        $[confirm?.kind === 'unlink' ? 'accountLink.unlink' : 'accountLink.link'],
                    )}
                  </AlertDialogAction>
                </AlertDialogFooter>
              </AlertDialogContent>
            </AlertDialog>
          </>
        )}
      </CardContent>
    </Card>
  );
}

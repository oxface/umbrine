import { useState } from 'react';
import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { SupportApprovalEditor } from './SupportApprovalEditor';
import { useCustomerSupport, type CustomerSupportSession } from './useCustomerOperations';

export function CustomerSupportPanel({
  organizationSlug,
  visible,
}: {
  organizationSlug: string;
  visible: boolean;
}) {
  const { t } = useTranslation('organization');
  const { t: workforce } = useTranslation('operator');
  const locale = useLocale();
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 10 });
  const [historyPage, setHistoryPage] = useState({ pageIndex: 0, pageSize: 10 });
  const [approval, setApproval] = useState<CustomerSupportSession>();
  const [revocation, setRevocation] = useState<CustomerSupportSession>();
  const { sessions, history, members, approve, revoke } = useCustomerSupport(
    organizationSlug,
    visible,
    page,
    historyPage,
  );
  const memberLabel = (id: string) =>
    members.data?.find((member) => member.userId === id)?.name ?? id;
  return (
    <div className="grid gap-6">
      <Card>
        <CardHeader className="flex flex-row flex-wrap justify-between gap-3">
          <div>
            <h2 className="m-0 text-base font-semibold">{t(($) => $['support.heading'])}</h2>
            <p className="mt-1 mb-0 text-sm text-muted-foreground">
              {t(($) => $['support.description'])}
            </p>
          </div>
          <Button
            variant="outline"
            onClick={() => void Promise.all([sessions.refetch(), history.refetch()])}
          >
            {t(($) => $['support.refresh'])}
          </Button>
        </CardHeader>
        <CardContent className="grid gap-4">
          {(approve.isSuccess || revoke.isSuccess) && (
            <SaveStatus
              state="saved"
              label={t(($) => $[revoke.isSuccess ? 'support.revoked' : 'support.approved'])}
            />
          )}
          <QueryContent state={sessions} loading={t(($) => $['support.loading'])}>
            {({ items, totalCount }) =>
              items.length ? (
                <>
                  <ul
                    aria-label={t(($) => $['support.heading'])}
                    className="m-0 grid list-none gap-2 p-0"
                  >
                    {items.map((session) => (
                      <li
                        key={session.id}
                        className="flex flex-wrap items-start justify-between gap-3 rounded-lg border border-border p-3"
                      >
                        <div className="grid min-w-0 flex-1 gap-1">
                          <div className="flex flex-wrap items-center gap-2">
                            <strong className="wrap-break-word text-sm">
                              {session.operatorName}
                            </strong>
                            <Badge variant="secondary">
                              {workforce(($) => $.supportStatuses[session.status])}
                            </Badge>
                          </div>
                          <p className="m-0 wrap-break-word text-sm">{session.reason}</p>
                          {session.pageSlug && session.effectiveUserId && (
                            <p className="m-0 wrap-break-word text-xs text-muted-foreground">
                              {t(($) => $['support.approvedScope'], {
                                page: session.pageSlug!,
                                member: memberLabel(session.effectiveUserId!),
                              })}
                            </p>
                          )}
                          {session.expiresAt && (
                            <span className="text-xs text-muted-foreground">
                              {workforce(($) => $.supportExpires, {
                                date: formatDateTime(session.expiresAt!, undefined, locale),
                              })}
                            </span>
                          )}
                        </div>
                        <div className="flex flex-wrap gap-2">
                          {session.status === 'Requested' && (
                            <Button
                              variant="outline"
                              onClick={() => {
                                approve.reset();
                                revoke.reset();
                                setApproval(session);
                              }}
                            >
                              {t(($) => $['support.approve'])}
                            </Button>
                          )}
                          {(session.status === 'Approved' || session.status === 'Requested') && (
                            <Button
                              variant="ghost"
                              onClick={() => {
                                approve.reset();
                                revoke.reset();
                                setRevocation(session);
                              }}
                            >
                              {t(
                                ($) =>
                                  $[
                                    session.status === 'Approved'
                                      ? 'support.revoke'
                                      : 'support.closeRequest'
                                  ],
                              )}
                            </Button>
                          )}
                        </div>
                      </li>
                    ))}
                  </ul>
                  {Number(totalCount) > page.pageSize && (
                    <CollectionPagination
                      total={Number(totalCount)}
                      {...page}
                      onPageChange={(pageIndex) => setPage({ ...page, pageIndex })}
                      onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
                    />
                  )}
                </>
              ) : (
                <p className="m-0 text-sm text-muted-foreground">{t(($) => $['support.empty'])}</p>
              )
            }
          </QueryContent>
        </CardContent>
      </Card>
      <Card>
        <CardHeader>
          <h2 className="m-0 text-base font-semibold">{t(($) => $['support.history'])}</h2>
        </CardHeader>
        <CardContent className="grid gap-4">
          <QueryContent state={history} loading={t(($) => $['support.loading'])}>
            {({ items, totalCount }) =>
              items.length ? (
                <>
                  <ol
                    aria-label={t(($) => $['support.history'])}
                    className="m-0 grid list-none gap-3 p-0"
                  >
                    {items.map((read, index) => (
                      <li
                        key={`${read.occurredAt}-${index}`}
                        className="grid gap-1 rounded-lg border border-border p-3 text-sm"
                      >
                        <p className="m-0 font-medium">
                          {t(($) => $['support.pageRead'], {
                            operator: read.operatorName,
                            page: read.pageSlug,
                          })}
                        </p>
                        <p className="m-0 wrap-break-word text-muted-foreground">
                          {t(($) => $['support.attribution'], {
                            member: memberLabel(read.effectiveUserId),
                            approver: memberLabel(read.approvedBy),
                          })}
                        </p>
                        <time dateTime={read.occurredAt} className="text-xs text-muted-foreground">
                          {formatDateTime(read.occurredAt, undefined, locale)}
                        </time>
                      </li>
                    ))}
                  </ol>
                  {Number(totalCount) > historyPage.pageSize && (
                    <CollectionPagination
                      total={Number(totalCount)}
                      {...historyPage}
                      onPageChange={(pageIndex) => setHistoryPage({ ...historyPage, pageIndex })}
                      onPageSizeChange={(pageSize) => setHistoryPage({ pageIndex: 0, pageSize })}
                    />
                  )}
                </>
              ) : (
                <p className="m-0 text-sm text-muted-foreground">
                  {t(($) => $['support.noReads'])}
                </p>
              )
            }
          </QueryContent>
        </CardContent>
      </Card>
      {approval && (
        <SupportApprovalEditor
          organizationSlug={organizationSlug}
          session={approval}
          members={members}
          approve={approve}
          onClose={() => setApproval(undefined)}
          onSaved={() => setApproval(undefined)}
        />
      )}
      {revocation && (
        <RecordPanel
          title={t(
            ($) => $[revocation.status === 'Approved' ? 'support.revoke' : 'support.closeRequest'],
          )}
          busy={revoke.isPending}
          onClose={() => setRevocation(undefined)}
          footer={
            <Button
              variant="destructive"
              disabled={revoke.isPending}
              onClick={() =>
                revoke.mutate(
                  { sessionId: revocation.id, expectedVersion: revocation.version },
                  { onSuccess: () => setRevocation(undefined) },
                )
              }
            >
              {t(($) => $['support.confirmRevoke'])}
            </Button>
          }
        >
          <p className="m-0 wrap-break-word text-sm">{revocation.reason}</p>
          <ErrorMessage error={revoke.error} />
        </RecordPanel>
      )}
    </div>
  );
}

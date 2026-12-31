import { useState } from 'react';
import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Markdown } from '@umbrine/ui/components/markdown';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useOperatorSupport, type OperatorSupportSession } from './useOperatorOperations';

export function OperatorSupportView({ slug, visible }: { slug: string; visible: boolean }) {
  const { t } = useTranslation('operator');
  const locale = useLocale();
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 10 });
  const [requesting, setRequesting] = useState(false);
  const [selected, setSelected] = useState<OperatorSupportSession>();
  const { sessions, request, read } = useOperatorSupport(slug, visible, page);
  return (
    <div className="grid gap-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h2 className="m-0 text-base font-semibold">{t(($) => $.support)}</h2>
          <p className="mt-1 mb-0 text-sm text-muted-foreground">
            {t(($) => $.supportDescription)}
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button
            variant="ghost"
            disabled={sessions.isFetching}
            onClick={() => void sessions.refetch()}
          >
            {t(($) => $.refreshSupport)}
          </Button>
          <Button
            variant="outline"
            onClick={() => {
              request.reset();
              setRequesting(true);
            }}
          >
            {t(($) => $.requestSupport)}
          </Button>
        </div>
      </div>
      {request.isSuccess && <SaveStatus state="saved" label={t(($) => $.supportRequested)} />}
      <QueryContent state={sessions} loading={t(($) => $.loading)}>
        {({ items, totalCount }) =>
          items.length ? (
            <div className="grid gap-3">
              <ul aria-label={t(($) => $.support)} className="m-0 grid list-none gap-2 p-0">
                {items.map((item) => (
                  <li
                    key={item.id}
                    className="flex flex-wrap items-start justify-between gap-3 rounded-lg border border-border bg-card p-4"
                  >
                    <div className="grid min-w-0 flex-1 gap-2">
                      <p className="m-0 wrap-break-word text-sm font-medium">{item.reason}</p>
                      <div className="flex flex-wrap items-center gap-2 text-xs text-muted-foreground">
                        <Badge variant="secondary">
                          {t(($) => $.supportStatuses[item.status])}
                        </Badge>
                        <span>{formatDateTime(item.requestedAt, undefined, locale)}</span>
                        {item.expiresAt && (
                          <span>
                            {t(($) => $.supportExpires, {
                              date: formatDateTime(item.expiresAt!, undefined, locale),
                            })}
                          </span>
                        )}
                      </div>
                    </div>
                    {item.status === 'Approved' && (
                      <Button
                        variant="outline"
                        onClick={() => {
                          setSelected(item);
                          read.mutate(item.id);
                        }}
                      >
                        {t(($) => $.openSupportPage)}
                      </Button>
                    )}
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
            </div>
          ) : (
            <p className="m-0 text-sm text-muted-foreground">{t(($) => $.noSupportRequests)}</p>
          )
        }
      </QueryContent>
      {requesting && (
        <SupportRequestEditor
          request={request}
          onClose={() => setRequesting(false)}
          onSaved={() => {
            setPage((value) => ({ ...value, pageIndex: 0 }));
            setRequesting(false);
          }}
        />
      )}
      {selected && (
        <RecordPanel
          title={read.data?.title ?? t(($) => $.openSupportPage)}
          description={t(($) => $.supportReadOnly)}
          busy={read.isPending}
          onClose={() => {
            setSelected(undefined);
            read.reset();
            void sessions.refetch();
          }}
        >
          {read.isPending && <p role="status">{t(($) => $.loading)}</p>}
          <ErrorMessage error={read.error} />
          {read.data && (
            <>
              <p className="m-0 text-sm text-muted-foreground">{read.data.section}</p>
              <p className="m-0 text-sm text-muted-foreground">{t(($) => $.supportLinksAsText)}</p>
              <div className="rounded-lg border border-border p-4">
                {/* Tenant-authored links show their destination and cannot leave the portal. */}
                <Markdown links="destination-text">{read.data.markdown}</Markdown>
              </div>
            </>
          )}
        </RecordPanel>
      )}
    </div>
  );
}

function SupportRequestEditor({
  request,
  onClose,
  onSaved,
}: {
  request: ReturnType<typeof useOperatorSupport>['request'];
  onClose: () => void;
  onSaved: () => void;
}) {
  const { t } = useTranslation('operator');
  const [reason, setReason] = useState('');
  useUnsavedChanges(Boolean(reason.trim()) || request.isPending);
  return (
    <RecordPanel
      title={t(($) => $.requestSupport)}
      description={t(($) => $.supportRequestDescription)}
      busy={request.isPending}
      onClose={onClose}
      footer={
        <Button
          disabled={!reason.trim() || request.isPending}
          onClick={() => request.mutate(reason.trim(), { onSuccess: onSaved })}
        >
          {t(($) => $.sendSupportRequest)}
        </Button>
      }
    >
      <TextField
        label={t(($) => $.reason)}
        value={reason}
        onChange={setReason}
        rows={4}
        maxLength={500}
        disabled={request.isPending}
      />
      <ErrorMessage error={request.error} />
    </RecordPanel>
  );
}

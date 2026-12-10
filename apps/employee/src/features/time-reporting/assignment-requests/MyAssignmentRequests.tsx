import { PlusIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { myAssignmentRequestsApi } from './api';
import { MyAssignmentRequestHistory } from './MyAssignmentRequestHistory';
import { RequestAssignmentPanel } from './RequestAssignmentPanel';
import {
  useMyAssignmentRequestMutation,
  useMyPendingAssignmentRequests,
} from './useMyAssignmentRequests';

export function MyAssignmentRequests({
  organizationSlug,
  initialDate,
}: {
  organizationSlug: string;
  initialDate: string;
}) {
  const { t } = useTranslation('projects');
  const pending = useMyPendingAssignmentRequests(organizationSlug);
  const [editing, setEditing] = useState(false);
  const [sent, setSent] = useState(false);
  const withdraw = useMyAssignmentRequestMutation(organizationSlug, (id: string) =>
    myAssignmentRequestsApi.withdraw(organizationSlug, id),
  );

  return (
    <section aria-label={t(($) => $.assignmentRequests)} className="grid gap-4">
      <CollectionToolbar className="max-sm:flex-col max-sm:items-start">
        <p className="m-0 flex-1 text-sm text-muted-foreground">
          {t(($) => $.requestWhenProjectMissing)}
        </p>
        <Button
          onClick={() => {
            setSent(false);
            setEditing(true);
          }}
        >
          <PlusIcon aria-hidden="true" />
          {t(($) => $.newAssignmentRequest)}
        </Button>
      </CollectionToolbar>
      {sent && (
        <p role="status" className="m-0 text-sm">
          {t(($) => $.assignmentRequestSent)}
        </p>
      )}
      <section aria-label={t(($) => $.pendingAssignmentRequests)} className="grid gap-2">
        <h2 className="m-0 text-base">{t(($) => $.pendingAssignmentRequests)}</h2>
        <ErrorMessage error={withdraw.error} />
        <QueryContent state={pending} loading={t(($) => $.loadingAssignmentRequests)}>
          {(items) =>
            items.length ? (
              <ul className="m-0 list-none divide-y divide-border rounded-xl border border-border bg-card p-0">
                {items.map((item) => (
                  <li
                    id={`assignment-${item.id}`}
                    key={item.id}
                    className="flex flex-wrap items-start justify-between gap-3 p-4"
                  >
                    <div className="grid min-w-0 gap-2">
                      <div className="flex flex-wrap items-center gap-2 text-sm">
                        <time dateTime={item.workDate}>{item.workDate}</time>
                        <Badge variant="secondary">
                          {t(($) => $.assignmentRequestStatus[item.status])}
                        </Badge>
                      </div>
                      <p className="m-0 whitespace-pre-wrap wrap-break-word">{item.description}</p>
                    </div>
                    <Button
                      variant="outline"
                      size="sm"
                      disabled={withdraw.isPending}
                      onClick={() => withdraw.mutate(item.id)}
                    >
                      {t(($) => $.withdrawAssignmentRequest)}
                    </Button>
                  </li>
                ))}
              </ul>
            ) : (
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $.noPendingAssignmentRequests)}
              </p>
            )
          }
        </QueryContent>
      </section>
      <MyAssignmentRequestHistory organizationSlug={organizationSlug} />
      {editing && (
        <RequestAssignmentPanel
          organizationSlug={organizationSlug}
          initialDate={initialDate}
          onClose={() => setEditing(false)}
          onRequested={() => {
            setEditing(false);
            setSent(true);
          }}
        />
      )}
    </section>
  );
}

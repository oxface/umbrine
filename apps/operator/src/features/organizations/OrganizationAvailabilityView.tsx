import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { OrganizationAvailabilityEditor } from './OrganizationAvailabilityEditor';
import { OrganizationStatusBadge } from './OrganizationStatusBadge';
import {
  useOrganizationAvailability,
  type OrganizationAvailabilityState,
} from './useOrganizationAvailability';

export function OrganizationAvailabilityView({
  slug,
  visible,
}: {
  slug: string;
  visible: boolean;
}) {
  const { t } = useTranslation('operator');
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 10 });
  const [editing, setEditing] = useState<OrganizationAvailabilityState>();
  const state = useOrganizationAvailability(slug, page, visible);
  const entries = state.history.data?.items;

  function closeEditor() {
    setEditing(undefined);
    state.change.reset();
  }

  return (
    <div className="grid gap-5">
      <QueryContent state={state.availability} loading={t(($) => $.loading)}>
        {(availability) => (
          <Card>
            <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
              <div className="flex flex-wrap items-center gap-2">
                <h2 className="m-0 text-base font-semibold">{t(($) => $.availability)}</h2>
                <OrganizationStatusBadge active={availability.isActive} />
              </div>
              {state.canManage && (
                <Button
                  variant="outline"
                  onClick={() => {
                    setEditing(availability);
                  }}
                >
                  {t(($) =>
                    availability.isActive ? $.suspendOrganization : $.activateOrganization,
                  )}
                </Button>
              )}
            </CardHeader>
            <CardContent className="space-y-2 text-sm text-muted-foreground">
              <p className="m-0">
                {t(($) =>
                  availability.isActive
                    ? $.organizationActiveDescription
                    : $.organizationSuspendedDescription,
                )}
              </p>
              {!state.canManage && <p className="m-0">{t(($) => $.availabilityReadOnly)}</p>}
            </CardContent>
          </Card>
        )}
      </QueryContent>
      <div>
        <AuditHistory
          title={t(($) => $.availabilityHistory)}
          entries={entries}
          pending={state.history.isPending}
          error={state.history.error}
          actorName={(id) => entries?.find((entry) => entry.actorId === id)?.details?.actorName}
          renderEvent={(entry) => ({
            title: t(($) =>
              !entry.details
                ? $.unknownAvailabilityEvent
                : entry.details.after.isActive
                  ? $.organizationActivated
                  : $.organizationSuspended,
            ),
            details: entry.details && (
              <p className="m-0 whitespace-pre-wrap">{entry.details.reason}</p>
            ),
          })}
        />
        {Number(state.history.data?.totalCount ?? 0) > page.pageSize && (
          <CollectionPagination
            total={Number(state.history.data?.totalCount)}
            pageIndex={page.pageIndex}
            pageSize={page.pageSize}
            onPageChange={(pageIndex) => setPage({ ...page, pageIndex })}
            onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
          />
        )}
      </div>
      {editing && state.canManage && (
        <OrganizationAvailabilityEditor
          current={editing}
          change={state.change}
          onReload={async () => (await state.availability.refetch()).isSuccess}
          onClose={closeEditor}
          onSaved={() => {
            setPage((previous) => ({ ...previous, pageIndex: 0 }));
            closeEditor();
          }}
        />
      )}
    </div>
  );
}

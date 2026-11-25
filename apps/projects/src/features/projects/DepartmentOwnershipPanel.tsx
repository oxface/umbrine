import { PencilIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardHeader } from '@umbrine/ui/components/card';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { DepartmentOwnershipEditor } from './DepartmentOwnershipEditor';
import type { DepartmentOwnership, OwnershipKind } from './ownership-api';
import { useDepartmentOwnership } from './useDepartmentOwnership';

export function DepartmentOwnershipPanel({
  organizationSlug,
  kind,
  id,
  canManage,
}: {
  organizationSlug: string;
  kind: OwnershipKind;
  id: string;
  canManage: boolean;
}) {
  const { t } = useTranslation('projects');
  const ownership = useDepartmentOwnership(organizationSlug, kind, id);
  const [editor, setEditor] = useState<DepartmentOwnership>();
  const [saved, setSaved] = useState(false);
  const title = t(
    ($) => $[kind === 'customer-account' ? 'customerRelationshipOwner' : 'deliveryOwner'],
  );
  const organizationOwner = t(($) => $.organizationOwner);

  return (
    <QueryContent state={ownership} loading={t(($) => $.loadingOwnership)}>
      {(record) => (
        <div className="grid gap-4">
          <Card role="region" aria-label={title}>
            <CardHeader className="flex flex-wrap items-start justify-between gap-3">
              <div className="grid min-w-0 gap-2">
                <h2 className="m-0 text-base font-semibold">{title}</h2>
                <div className="flex flex-wrap items-center gap-2">
                  <p className="m-0 min-w-0 font-medium wrap-break-word">
                    {record.department?.name ?? organizationOwner}
                  </p>
                  {saved && <SaveStatus state="saved" label={t(($) => $.ownershipSaved)} />}
                </div>
              </div>
              {canManage && (
                <Button
                  variant="outline"
                  size="sm"
                  onClick={() => {
                    setSaved(false);
                    setEditor(record);
                  }}
                >
                  <PencilIcon aria-hidden="true" />
                  {t(($) => $.changeOwner)}
                </Button>
              )}
            </CardHeader>
          </Card>
          <AuditHistory
            title={t(($) => $.ownershipHistory)}
            entries={record.history}
            pending={false}
            error={null}
            renderEvent={(entry) => ({
              title: t(($) => $.ownershipChanged),
              details: t(($) => $.ownershipChangedFromTo, {
                from: entry.previous?.name ?? organizationOwner,
                to: entry.current?.name ?? organizationOwner,
              }),
            })}
          />
          {canManage && editor && (
            <DepartmentOwnershipEditor
              organizationSlug={organizationSlug}
              kind={kind}
              id={id}
              initial={editor}
              eligibleDepartments={record.eligibleDepartments}
              onClose={() => setEditor(undefined)}
              onSaved={() => {
                setSaved(true);
                setEditor(undefined);
              }}
            />
          )}
        </div>
      )}
    </QueryContent>
  );
}

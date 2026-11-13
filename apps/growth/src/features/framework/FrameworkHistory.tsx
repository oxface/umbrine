import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { RequirementLabel } from './ProfileRequirementPicker';
import type { GrowthHistoryEntry } from './types';
const actions = [
  'skill.created',
  'skill.draft-saved',
  'skill.published',
  'skill.revision-started',
  'skill.tags-changed',
  'skill.archived',
  'skill.restored',
  'target-profile.created',
  'target-profile.draft-saved',
  'target-profile.published',
  'target-profile.revision-started',
] as const;
function record(value: unknown): Record<string, unknown> {
  return value !== null && typeof value === 'object' && !Array.isArray(value)
    ? (value as Record<string, unknown>)
    : {};
}
function text(value: unknown) {
  return typeof value === 'string' ? value : '';
}
function array(value: unknown) {
  return Array.isArray(value) ? value : [];
}
export function FrameworkHistory({
  organizationSlug,
  queryKey,
  load,
}: {
  organizationSlug: string;
  queryKey: string[];
  load: (
    page: number,
    pageSize: number,
  ) => Promise<{ items: GrowthHistoryEntry[]; totalCount: number | string }>;
}) {
  const { t } = useTranslation('growth');
  const [page, setPage] = useState(0);
  const [pageSize, setPageSize] = useState(25);
  const query = useQuery({
    queryKey: [...queryKey, page, pageSize],
    queryFn: () => load(page, pageSize),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="space-y-3">
      <AuditHistory
        title={t(($) => $.history)}
        entries={query.data?.items}
        pending={query.isPending}
        error={query.error}
        renderEvent={(entry) => {
          const action = actions.find((key) => key === entry.action);
          return {
            title: action ? t(($) => $[action]) : t(($) => $.change),
            details:
              Number(entry.schemaVersion) === 1 ? (
                <HistoryEntry entry={entry} organizationSlug={organizationSlug} />
              ) : undefined,
          };
        }}
      />
      {query.data && (
        <CollectionPagination
          total={Number(query.data.totalCount)}
          pageIndex={page}
          pageSize={pageSize}
          onPageChange={setPage}
          onPageSizeChange={(size) => {
            setPageSize(size);
            setPage(0);
          }}
        />
      )}
    </div>
  );
}
function HistoryEntry({
  entry,
  organizationSlug,
}: {
  entry: GrowthHistoryEntry;
  organizationSlug: string;
}) {
  const { t } = useTranslation('growth');
  const [open, setOpen] = useState(false);
  const snapshot = record(record(entry.details).Snapshot);
  const content = record(snapshot.Content ?? record(snapshot.Draft ?? snapshot.Published).Content);
  return (
    <details
      open={open}
      onToggle={(event) => setOpen(event.currentTarget.open)}
      className="my-3 rounded-lg border border-border p-4"
    >
      <summary className="cursor-pointer text-sm">{t(($) => $.snapshot)}</summary>
      {open && (
        <div className="space-y-3">
          <p className="text-sm">{t(($) => $.actor, { actor: entry.actorId })}</p>
          {text(content.Name) && <h3 className="text-base">{text(content.Name)}</h3>}
          {text(content.Description) && (
            <p className="whitespace-pre-wrap text-sm">{text(content.Description)}</p>
          )}
          {array(content.Levels).map((value, index) => {
            const level = record(value);
            return (
              <div key={index} className="mt-3 space-y-2 border-t border-border pt-3">
                <h4 className="text-sm font-medium">{text(level.Label)}</h4>
                <p className="whitespace-pre-wrap text-sm">{text(level.Description)}</p>
                {text(level.LowerLevelExceptions) && (
                  <p className="whitespace-pre-wrap text-sm">{text(level.LowerLevelExceptions)}</p>
                )}
                {array(level.Points).map((value, position) => {
                  const point = record(value);
                  return (
                    <div key={position} className="text-sm">
                      <p className="whitespace-pre-wrap">{text(point.Description)}</p>
                      {(typeof point.RequiredXp === 'number' ||
                        typeof point.RequiredXp === 'string') && (
                        <p>{t(($) => $.xpValue, { value: String(point.RequiredXp) })}</p>
                      )}
                    </div>
                  );
                })}
              </div>
            );
          })}
          {array(content.Requirements).map((value, index) => {
            const requirement = record(value);
            return (
              text(requirement.SkillSlug) && (
                <RequirementLabel
                  key={index}
                  organizationSlug={organizationSlug}
                  requirement={{
                    skillSlug: text(requirement.SkillSlug),
                    revision: Number(requirement.Revision),
                    levelKey: text(requirement.LevelKey),
                  }}
                />
              )
            );
          })}
          {array(snapshot.Tags).map((value, index) => {
            const tag = record(value);
            return (
              <p key={index} className="text-sm">
                {text(tag.Group)} · {text(tag.Name)}
              </p>
            );
          })}
        </div>
      )}
    </details>
  );
}

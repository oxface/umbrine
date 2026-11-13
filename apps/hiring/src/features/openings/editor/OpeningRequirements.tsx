import { useState } from 'react';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { RecordWorkspace } from '@umbrine/ui/components/record-workspace';
import { Badge } from '@umbrine/ui/components/badge';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { CriterionRevisionNotice } from '@/shared/criteria/CriterionRevisionNotice';
import { useCriterionRevisions } from '@/shared/criteria/useCriterionRevisions';
import { OpeningRequirement } from './OpeningRequirement';
import type { OpeningEditor } from './useOpeningEditor';

export function OpeningRequirements({
  organizationSlug,
  editor,
  canViewSources,
}: {
  organizationSlug: string;
  editor: OpeningEditor;
  canViewSources: boolean;
}) {
  const { t } = useTranslation('hiring');
  const [selected, setSelected] = useState<string>();
  const content = editor.content;
  const source = editor.record.source;
  const criterion = source.criteria.find((item) => item.criterionSlug === selected);
  type Source = (typeof source.criteria)[number];
  const requirement = (row: Source) =>
    content.requirements.find((item) => item.criterionSlug === row.criterionSlug);
  const columns: ColumnDef<typeof collectionTableFeatures, Source>[] = [
    {
      id: 'criterion',
      header: t(($) => $['report.criterion']),
      accessorFn: (row) => row.content.name || t(($) => $['untitled']),
      enableSorting: false,
    },
    {
      id: 'revision',
      header: t(($) => $['requirements.revision']),
      accessorFn: (row) => String(row.revision),
      enableSorting: false,
    },
    {
      id: 'target',
      header: t(($) => $['openings.target']),
      accessorFn: (row) => {
        const value = requirement(row)?.targetLevelKey;
        return (
          row.content.levels.find((level) => level.key === value)?.label ??
          value ??
          t(($) => $['openings.noTarget'])
        );
      },
      enableSorting: false,
    },
    {
      id: 'priority',
      header: t(($) => $['openings.priority']),
      accessorFn: (row) => {
        const priority = requirement(row)?.priority;
        return priority
          ? t(($) => $[`openings.priority.${priority}`])
          : t(($) => $['openings.unspecified']);
      },
      enableSorting: false,
    },
    {
      id: 'state',
      header: t(($) => $['requirements.state']),
      enableSorting: false,
      cell: ({ row }) => (
        <div className="flex flex-wrap gap-1">
          <Badge variant="outline">
            {t(($) => $[row.original.isInherited ? 'openings.inherited' : 'openings.additional'])}
          </Badge>
          <Badge variant="secondary">
            {t(
              ($) =>
                $[
                  requirement(row.original)?.isExcluded
                    ? 'requirements.excluded'
                    : row.original.isPublished
                      ? 'published'
                      : 'draft'
                ],
            )}
          </Badge>
          <RequirementWarnings
            organizationSlug={organizationSlug}
            source={row.original}
            requirement={requirement(row.original)}
            canViewSources={canViewSources}
          />
        </div>
      ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: source.criteria,
    columns,
    getRowId: (row) => row.criterionSlug,
    manualPagination: true,
  });
  return (
    <RecordWorkspace
      title={criterion?.content.name || t(($) => $['openings.requirements'])}
      onClose={() => setSelected(undefined)}
      detail={
        criterion && (
          <OpeningRequirement
            key={criterion.criterionSlug}
            source={criterion}
            organizationSlug={organizationSlug}
            disabled={!editor.editable}
            canViewSources={canViewSources}
            value={
              content.requirements.find(
                (item) => item.criterionSlug === criterion.criterionSlug,
              ) ?? {
                criterionSlug: criterion.criterionSlug,
                targetLevelKey: null,
                priority: null,
                assessmentNotes: '',
                isExcluded: false,
                revisionOverride: null,
              }
            }
            onChange={(value) =>
              editor.update({
                ...content,
                requirements: [
                  ...content.requirements.filter(
                    (item) => item.criterionSlug !== criterion.criterionSlug,
                  ),
                  value,
                ],
              })
            }
            selectedRevision={
              criterion.isInherited
                ? (content.requirements.find(
                    (item) => item.criterionSlug === criterion.criterionSlug,
                  )?.revisionOverride ?? criterion.revision)
                : (content.additionalCriteria.find(
                    (item) => item.criterionSlug === criterion.criterionSlug,
                  )?.revision ?? criterion.revision)
            }
            onRevisionChange={(revision) => editor.changeCriterionRevision(criterion, revision)}
            onResetRevision={() => editor.resetCriterionRevision(criterion.criterionSlug)}
            onRemove={() => {
              setSelected(undefined);
              editor.update({
                ...content,
                additionalCriteria: content.additionalCriteria.filter(
                  (item) => item.criterionSlug !== criterion.criterionSlug,
                ),
                requirements: content.requirements.filter(
                  (item) => item.criterionSlug !== criterion.criterionSlug,
                ),
              });
            }}
          />
        )
      }
    >
      <CollectionResults
        selectedRecordId={selected ?? undefined}
        table={table}
        label={t(($) => $['openings.requirements'])}
        identityColumn="criterion"
        recordLabel={(row) => row.content.name || t(($) => $['untitled'])}
        onOpenRecord={(row) => setSelected(row.criterionSlug)}
      />
    </RecordWorkspace>
  );
}

function RequirementWarnings({
  organizationSlug,
  source,
  requirement,
  canViewSources,
}: {
  organizationSlug: string;
  source: OpeningEditor['record']['source']['criteria'][number];
  requirement: OpeningEditor['content']['requirements'][number] | undefined;
  canViewSources: boolean;
}) {
  const { t } = useTranslation('hiring');
  const revisions = useCriterionRevisions(
    organizationSlug,
    canViewSources ? source.criterionSlug : undefined,
  );
  const invalid =
    requirement?.targetLevelKey &&
    !source.content.levels.some((level) => level.key === requirement.targetLevelKey);
  return (
    <>
      {invalid && <Badge variant="destructive">{t(($) => $['openings.invalidTarget'])}</Badge>}
      {requirement?.revisionOverride != null && (
        <Badge variant="outline">{t(($) => $['openings.revisionOverride'])}</Badge>
      )}
      <CriterionRevisionNotice
        organizationSlug={organizationSlug}
        selectedRevision={source.revision}
        criterion={revisions.query.data}
      />
    </>
  );
}

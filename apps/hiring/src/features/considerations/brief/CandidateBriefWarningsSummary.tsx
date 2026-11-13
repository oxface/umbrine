import { candidateBriefSources, candidateBriefSourceLabel } from './candidate-brief-sources';
import { useMemo, useState } from 'react';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { TriangleAlertIcon, EyeIcon } from 'lucide-react';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { Markdown } from '@umbrine/ui/components/markdown';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetDescription,
} from '@umbrine/ui/components/sheet';
import { candidateBriefWarnings } from './candidate-brief-warnings';
import type { CandidateBrief, CandidateBriefContent } from './api';

export function CandidateBriefWarningsSummary({
  content,
  opening,
  context,
  onOpenFinding,
}: {
  content: CandidateBriefContent;
  opening: CandidateBrief['opening'];
  context: CandidateBrief['context'];
  onOpenFinding?: (criterionSlug: string) => void;
}) {
  const { t } = useTranslation('hiring');
  const [source, setSource] = useState<string | null>(null);
  const selectedSource = candidateBriefSources.find((item) => item.key === source);
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 10 });
  const warnings = useMemo(() => candidateBriefWarnings(content, opening), [content, opening]);
  type Row = (typeof warnings)[number];
  const columns: ColumnDef<typeof collectionTableFeatures, Row>[] = [
    { id: 'criterion', header: t(($) => $['brief.area']), accessorFn: (row) => row.name },
    {
      id: 'kind',
      header: t(($) => $['brief.warningKind']),
      accessorFn: (row) => t(($) => $[`brief.warningKind.${row.warning.kind}`]),
      cell: ({ row }) => (
        <Badge variant="outline">
          {t(($) => $[`brief.warningKind.${row.original.warning.kind}`])}
        </Badge>
      ),
    },
    {
      id: 'priority',
      header: t(($) => $['openings.priority']),
      accessorFn: (row) => {
        const priority = row.priority;
        return priority
          ? t(($) => $[`openings.priority.${priority}`])
          : t(($) => $['brief.noPriority']);
      },
    },
    {
      id: 'issue',
      header: t(($) => $['brief.warningMessage']),
      accessorFn: (row) => row.warning.message,
      cell: ({ row }) => (
        <div className="grid gap-2">
          <p className="m-0 whitespace-pre-wrap wrap-break-word">
            {row.original.warning.message || t(($) => $['brief.warningIncomplete'])}
          </p>
          <div className="flex flex-wrap gap-2">
            {row.original.warning.sourceKeys.map((key) => (
              <Button
                key={key}
                variant="link"
                size="sm"
                className="h-auto p-0"
                onClick={() => setSource(key)}
              >
                <EyeIcon aria-hidden="true" />
                {t(($) => $[candidateBriefSourceLabel(key)])}
              </Button>
            ))}
          </div>
        </div>
      ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: warnings,
    columns,
    defaultColumn: { enableSorting: false },
    state: { pagination: page },
    onPaginationChange: setPage,
    getRowId: (row) => `${row.criterionSlug}:${row.index}`,
  });
  return (
    <section aria-label={t(($) => $['brief.warnings'])} className="grid min-w-0 gap-3">
      <h3 className="m-0 flex items-center gap-2 text-sm font-semibold">
        <TriangleAlertIcon aria-hidden="true" className="size-4" />
        {t(($) => $['brief.warnings'])} <Badge variant="secondary">{warnings.length}</Badge>
      </h3>
      <p className="m-0 text-xs text-muted-foreground">{t(($) => $['brief.warningsHelp'])}</p>
      {warnings.length ? (
        <div className="overflow-hidden rounded-lg border border-border">
          <CollectionResults
            table={table}
            label={t(($) => $['brief.warnings'])}
            identityColumn="criterion"
            recordLabel={(row) => row.name}
            onOpenRecord={onOpenFinding ? (row) => onOpenFinding(row.criterionSlug) : undefined}
          />
          {warnings.length > 10 && (
            <CollectionPagination
              total={warnings.length}
              {...page}
              onPageChange={(pageIndex) => setPage((current) => ({ ...current, pageIndex }))}
              onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
            />
          )}
        </div>
      ) : (
        <p className="m-0 rounded-md bg-muted p-3 text-sm text-muted-foreground">
          {t(($) => $['brief.noWarnings'])}
        </p>
      )}
      <Sheet
        open={source !== null}
        onOpenChange={(open) => {
          if (!open) setSource(null);
        }}
      >
        <SheetContent side="responsive" className="sm:data-[side=responsive]:w-[min(44rem,90vw)]">
          <SheetHeader>
            <SheetTitle>{t(($) => $[selectedSource?.label ?? 'brief.unknownSource'])}</SheetTitle>
            <SheetDescription>{t(($) => $['brief.currentSource'])}</SheetDescription>
          </SheetHeader>
          <div className="min-h-0 overflow-y-auto px-4 pb-4">
            <Markdown>{selectedSource ? context[selectedSource.field] : ''}</Markdown>
          </div>
        </SheetContent>
      </Sheet>
    </section>
  );
}

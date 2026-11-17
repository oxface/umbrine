import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import type { components } from '@umbrine/api-client/schema';
import { FileInputIcon, CheckIcon, RefreshCwIcon, XIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogAction,
  AlertDialogCancel,
} from '@umbrine/ui/components/alert-dialog';
import { performanceApi, type Review } from './api';
import { reviewRefused } from './query-keys';
type Row = components['schemas']['ReviewExperienceProposal'];
export function ReviewRecordedWork({
  organizationSlug,
  userId,
  review,
  disabled,
  onApplied,
  onApplying,
  selfAssessment = false,
}: {
  organizationSlug: string;
  userId: string;
  review: Review;
  disabled: boolean;
  onApplied: (review: Review) => Promise<unknown>;
  onApplying: (value: boolean) => void;
  selfAssessment?: boolean;
}) {
  const { t } = useTranslation('performanceReviews');
  const client = useQueryClient();
  const [open, setOpen] = useState(false);
  const [confirm, setConfirm] = useState(false);
  const [selected, setSelected] = useState<string[] | null>(null);
  const query = useQuery({
    queryKey: ['review-recorded-work', userId, organizationSlug, review.id, review.version],
    queryFn: () => performanceApi.recordedWork(organizationSlug, review.id),
    meta: { errorDisplay: 'inline' },
  });
  const prepare = useMutation({
    mutationFn: () => performanceApi.includeSources(organizationSlug, review.id, review.version),
    onSuccess: async (result) => {
      await onApplied(result);
      setConfirm(false);
      setOpen(true);
      setSelected(null);
    },
    onError: (error) => reviewRefused(client, userId, organizationSlug, review.id, error),
    meta: { errorDisplay: 'inline' },
  });
  const choices = query.error ? [] : (query.data?.experience ?? []);
  const selection = selected ?? choices.map((x) => x.skillSlug);
  const apply = useMutation({
    mutationFn: () =>
      performanceApi.applyExperienceProposals(organizationSlug, review.id, {
        expectedReviewVersion: review.version,
        expectedVersion: review.consolidation?.version ?? 0,
        sourceKey: query.data!.sourceKey,
        skillSlugs: selection,
      }),
    onSuccess: async (result) => {
      await onApplied(result);
      setOpen(false);
    },
    onError: (error) => reviewRefused(client, userId, organizationSlug, review.id, error),
    meta: { errorDisplay: 'inline' },
  });
  const busy = prepare.isPending || apply.isPending;
  useEffect(() => {
    onApplying(busy);
    return () => onApplying(false);
  }, [busy, onApplying]);
  useEffect(() => {
    if (query.error) void reviewRefused(client, userId, organizationSlug, review.id, query.error);
  }, [client, query.error, userId, organizationSlug, review.id]);
  const columns: ColumnDef<typeof collectionTableFeatures, Row>[] = [
    {
      id: 'select',
      header: () => (
        <Checkbox
          aria-label={t(($) => $.selectExperienceProposals)}
          disabled={disabled || busy}
          checked={choices.length > 0 && choices.every((x) => selection.includes(x.skillSlug))}
          onCheckedChange={(checked) => setSelected(checked ? choices.map((x) => x.skillSlug) : [])}
        />
      ),
      cell: ({ row }) => (
        <Checkbox
          aria-label={t(($) => $.selectSkill, { name: row.original.skillName })}
          disabled={disabled || busy}
          checked={selection.includes(row.original.skillSlug)}
          onCheckedChange={(checked) =>
            setSelected(
              checked
                ? [...selection, row.original.skillSlug]
                : selection.filter((x) => x !== row.original.skillSlug),
            )
          }
        />
      ),
      enableSorting: false,
    },
    { id: 'skill', header: t(($) => $.skill), accessorKey: 'skillName', enableSorting: false },
    {
      id: 'previous',
      header: t(($) => $.previousXp),
      accessorFn: (row) =>
        row.previousXp == null
          ? '—'
          : `${row.previousXp} (${row.previousActiveMonthsPerXp} ${t(($) => $.monthsPerXpShort)})`,
      enableSorting: false,
    },
    {
      id: 'months',
      header: t(($) => $.activeMonths),
      accessorFn: (row) => String(row.activeMonths),
      enableSorting: false,
    },
    {
      id: 'proposed',
      header: t(($) => (selfAssessment ? $.includedClaimedXp : $.proposedXp)),
      accessorFn: (row) => String(row.xp),
      enableSorting: false,
    },
    {
      id: 'evidence',
      header: t(($) => $.supportingRecords),
      cell: ({ row }) => (
        <details>
          <summary>{t(($) => $.viewSupportingRecords)}</summary>
          <ul className="mt-2 list-disc pl-4 text-sm">
            {row.original.sourceIds.map((id) => (
              <li key={id}>{review.sources.find((source) => source.id === id)?.title}</li>
            ))}
          </ul>
        </details>
      ),
      enableSorting: false,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: choices,
    columns: selfAssessment ? columns.filter((column) => column.id !== 'select') : columns,
    getRowId: (row) => row.skillSlug,
    manualPagination: true,
    manualSorting: true,
  });
  return (
    <div className="space-y-3">
      {query.data?.newExperienceAvailable && !query.error && (
        <p role="status" className="text-sm font-medium">
          {t(($) => $.newExperienceAvailable)}
        </p>
      )}
      <Button
        variant="outline"
        disabled={disabled || busy}
        onClick={() =>
          !selfAssessment && review.canIncludeSources ? setConfirm(true) : setOpen(true)
        }
      >
        <FileInputIcon aria-hidden="true" />
        {t(($) => (selfAssessment ? $.experienceSummary : $.prepareRecordedWork))}
      </Button>
      <ErrorMessage error={prepare.error} />
      <AlertDialog
        open={confirm}
        onOpenChange={(value) => {
          if (!busy) setConfirm(value);
        }}
      >
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t(($) => $.prepareRecordedWork)}</AlertDialogTitle>
            <AlertDialogDescription>{t(($) => $.prepareRecordedWorkHelp)}</AlertDialogDescription>
          </AlertDialogHeader>
          <ErrorMessage error={prepare.error} />
          <AlertDialogFooter>
            <AlertDialogCancel disabled={busy}>
              <XIcon aria-hidden="true" />
              {t(($) => $.dismiss)}
            </AlertDialogCancel>
            <AlertDialogAction
              disabled={busy || disabled}
              onClick={(event) => {
                event.preventDefault();
                prepare.mutate();
              }}
            >
              <RefreshCwIcon aria-hidden="true" />
              {t(($) => $.prepareRecordedWork)}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
      {open && (
        <RecordPanel
          title={t(($) => $.experienceProposals)}
          onClose={() => setOpen(false)}
          busy={busy}
        >
          <p className="text-sm">
            {t(($) => (selfAssessment ? $.experienceSummaryHelp : $.experienceProposalsHelp))}
          </p>
          <QueryContent state={query} loading={t(($) => $.loading)}>
            {(data) => (
              <>
                <div className="overflow-hidden rounded-lg border border-border">
                  <CollectionResults
                    table={table}
                    label={t(($) => $.experienceProposals)}
                    identityColumn="skill"
                    recordLabel={(row) => row.skillName}
                  />
                </div>
                {!data.experience.length && <p>{t(($) => $.noExperienceProposals)}</p>}
                <ErrorMessage error={apply.error} />
                {!selfAssessment && (
                  <Button
                    disabled={disabled || busy || query.isFetching || !selection.length}
                    onClick={() => apply.mutate()}
                  >
                    <CheckIcon aria-hidden="true" />
                    {t(($) => $.applyExperienceProposals, { count: selection.length })}
                  </Button>
                )}
              </>
            )}
          </QueryContent>
        </RecordPanel>
      )}
    </div>
  );
}

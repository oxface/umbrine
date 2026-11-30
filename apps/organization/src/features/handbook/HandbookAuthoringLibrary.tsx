import { Link } from '@tanstack/react-router';
import {
  columnFilteringFeature,
  createFilteredRowModel,
  filterFn_equals,
  tableFeatures,
  useTable,
  type ColumnDef,
} from '@tanstack/react-table';
import { ArrowLeftIcon, ChevronRightIcon, FileTextIcon, PlusIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { ContextHelp } from '@umbrine/app-shell/help';
import { useAccount } from '@umbrine/auth';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { NewHandbookPage } from './NewHandbookPage';
import type { HandbookDraftSummary } from './api';
import { publicationState } from './presentation';
import { useHandbookCatalogue } from './useHandbookAuthoring';

const reviewFilters = tableFeatures({
  columnFilteringFeature,
  filteredRowModel: createFilteredRowModel(),
  filterFns: { equals: filterFn_equals },
});
const draftColumns: ColumnDef<typeof reviewFilters, HandbookDraftSummary>[] = [
  { id: 'reviewer', accessorKey: 'pendingReviewerUserId', filterFn: 'equals' },
];

export function HandbookAuthoringLibrary({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('handbook');
  const { user } = useAccount();
  const catalogue = useHandbookCatalogue(organizationSlug);
  const [creating, setCreating] = useState(false);
  const [assignedOnly, setAssignedOnly] = useState(false);

  return (
    <PageLayout>
      <Link
        to="/organizations/$organizationSlug"
        params={{ organizationSlug }}
        className="inline-flex min-h-9 items-center gap-2 text-sm text-muted-foreground hover:text-foreground"
      >
        <ArrowLeftIcon aria-hidden="true" className="size-4" />
        {t(($) => $.organizationSettings)}
      </Link>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-2">
          <h1 className="m-0">{t(($) => $.authoring)}</h1>
          <ContextHelp
            article="organization/handbook-calendar"
            section="publishing"
            label={t(($) => $.authoring)}
          />
        </div>
        {catalogue.data?.canManageDrafts && !catalogue.isError && (
          <Button onClick={() => setCreating(true)}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $.newPage)}
          </Button>
        )}
      </div>
      <QueryContent state={catalogue} loading={t(($) => $.loading)}>
        {({ pages, canPublish }) => {
          return (
            <>
              {canPublish && (
                <Button
                  className="self-start"
                  aria-pressed={assignedOnly}
                  variant="outline"
                  onClick={() => setAssignedOnly((current) => !current)}
                >
                  {t(($) => $.awaitingMyReview)}
                </Button>
              )}
              <DraftIndex
                organizationSlug={organizationSlug}
                pages={pages}
                reviewerUserId={canPublish && assignedOnly ? user.id : undefined}
              />
            </>
          );
        }}
      </QueryContent>
      {creating && catalogue.data?.canManageDrafts && !catalogue.isError && (
        <NewHandbookPage organizationSlug={organizationSlug} onClose={() => setCreating(false)} />
      )}
    </PageLayout>
  );
}

function DraftIndex({
  organizationSlug,
  pages,
  reviewerUserId,
}: {
  organizationSlug: string;
  pages: HandbookDraftSummary[];
  reviewerUserId?: string;
}) {
  const { t } = useTranslation('handbook');
  const table = useTable({
    features: reviewFilters,
    data: pages,
    columns: draftColumns,
    getRowId: (page) => page.slug,
    state: { columnFilters: reviewerUserId ? [{ id: 'reviewer', value: reviewerUserId }] : [] },
  });
  const sections = new Map<string, HandbookDraftSummary[]>();
  for (const { original: page } of table.getRowModel().rows) {
    const entries = sections.get(page.section);
    if (entries) entries.push(page);
    else sections.set(page.section, [page]);
  }

  if (!sections.size)
    return (
      <p className="text-muted-foreground">
        {t(($) => $[reviewerUserId ? 'noAssignedReviews' : 'emptyDrafts'])}
      </p>
    );

  return (
    <div className="grid items-start gap-4 lg:grid-cols-2">
      {Array.from(sections, ([section, entries]) => (
        <Card key={section}>
          <CardContent className="space-y-2">
            <h2 className="text-base font-semibold wrap-break-word">
              {section || t(($) => $.unsectioned)}
            </h2>
            <ul className="m-0 list-none divide-y divide-border p-0">
              {entries.map((page) => (
                <li key={page.slug}>
                  <Link
                    to="/organizations/$organizationSlug/handbook/pages/$pageSlug"
                    params={{ organizationSlug, pageSlug: page.slug }}
                    className="group flex min-h-11 items-center gap-2 rounded-md px-2 py-1.5 text-sm hover:bg-accent"
                  >
                    <FileTextIcon
                      aria-hidden="true"
                      className="size-4 shrink-0 text-muted-foreground"
                    />
                    <span className="min-w-0 flex-1 wrap-break-word group-hover:underline">
                      {page.title || t(($) => $.untitled)}
                    </span>
                    <Badge variant="outline">{t(($) => $[publicationState(page)])}</Badge>
                    {page.reviewState === 'AwaitingReview' && (
                      <Badge variant="secondary">{t(($) => $.reviewAwaiting)}</Badge>
                    )}
                    <ChevronRightIcon
                      aria-hidden="true"
                      className="size-4 shrink-0 text-muted-foreground"
                    />
                  </Link>
                </li>
              ))}
            </ul>
          </CardContent>
        </Card>
      ))}
    </div>
  );
}

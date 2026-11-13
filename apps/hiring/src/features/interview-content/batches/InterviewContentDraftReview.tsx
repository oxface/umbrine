import { ListChecksIcon, RefreshCwIcon, UploadIcon } from 'lucide-react';
import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import {
  Collapsible,
  CollapsibleTrigger,
  CollapsibleContent,
} from '@umbrine/ui/components/collapsible';
import { type Batch } from '../api';
import { useInterviewContentDraftReview } from './useInterviewContentDraftReview';
import { InterviewContentPreview } from '../InterviewContentPreview';

export function InterviewContentDraftReview({
  organizationSlug,
  batch,
}: {
  organizationSlug: string;
  batch: Batch;
}) {
  const { t } = useTranslation('hiring');
  const {
    queries,
    failures,
    drafts,
    publish,
    isSelected,
    select,
    selectAll,
    publishSelected,
    canPublish,
    reload,
  } = useInterviewContentDraftReview(organizationSlug, batch);
  return (
    <section
      className="grid gap-4 rounded-lg border border-border bg-card p-4"
      aria-label={t(($) => $['content.createdDrafts'])}
    >
      <h2 className="m-0 text-base font-semibold">{t(($) => $['content.createdDrafts'])}</h2>
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $['content.reviewDraftsHelp'])}</p>
      <div className="flex flex-wrap gap-3">
        <Button
          variant="outline"
          disabled={publish.isPending || !drafts.length}
          onClick={selectAll}
        >
          <ListChecksIcon aria-hidden="true" />
          {t(($) => $['content.selectAllDrafts'])}
        </Button>
        <Button disabled={publish.isPending || !canPublish} onClick={publishSelected}>
          <UploadIcon aria-hidden="true" />
          {t(($) => $['content.publishSelectedDrafts'])}
        </Button>
      </div>
      {batch.createdDrafts.map((created, index) => {
        const query = queries[index]!;
        return (
          <section
            key={created.slug}
            className="grid min-w-0 gap-3 rounded-lg border border-border p-4"
            aria-label={created.name}
          >
            <Link
              to="/organizations/$organizationSlug/interview-content/$itemSlug"
              params={{ organizationSlug, itemSlug: created.slug }}
              search={{ fromCriterion: batch.criterionSlug }}
              className="font-medium text-primary underline"
            >
              {created.name || t(($) => $['content.untitled'])}
            </Link>
            <QueryContent state={query} loading={t(($) => $['content.loading'])}>
              {(record) => {
                const revision = record.draft ?? record.published;
                return (
                  <>
                    {record.draft && !record.isArchived ? (
                      <label className="flex items-start gap-3 text-sm">
                        <Checkbox
                          checked={isSelected(record)}
                          disabled={publish.isPending || !!query.error}
                          onCheckedChange={(checked) => select(record, checked)}
                        />
                        {t(($) => $['content.selectDraftForPublication'], { name: created.name })}
                      </label>
                    ) : (
                      <p role="status" className="m-0 text-sm">
                        {record.isArchived
                          ? t(($) => $['content.archivedHelp'])
                          : t(($) => $['publishedStatus'], {
                              number: record.published?.number ?? 0,
                            })}
                      </p>
                    )}
                    {revision && (
                      <>
                        <p className="m-0 whitespace-pre-wrap text-sm">
                          {revision.content.text.prompt}
                        </p>
                        <Collapsible>
                          <CollapsibleTrigger render={<Button variant="ghost" size="sm" />}>
                            {t(($) => $['types.preview'])}
                          </CollapsibleTrigger>
                          <CollapsibleContent className="pt-4">
                            <InterviewContentPreview
                              content={revision.content.text}
                              criteria={revision.content.criteria}
                              organizationSlug={organizationSlug}
                            />
                          </CollapsibleContent>
                        </Collapsible>
                      </>
                    )}
                    <ErrorMessage error={failures[record.slug] ?? null} />
                    {!!failures[record.slug] && (
                      <Button
                        variant="outline"
                        disabled={publish.isPending || query.isFetching}
                        onClick={() => reload(index)}
                      >
                        <RefreshCwIcon aria-hidden="true" />
                        {t(($) => $['types.reload'])}
                      </Button>
                    )}
                  </>
                );
              }}
            </QueryContent>
          </section>
        );
      })}
    </section>
  );
}

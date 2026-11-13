import { UploadIcon, PencilIcon } from 'lucide-react';
import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { AssistantWorkspace } from '@umbrine/assistant';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Button } from '@umbrine/ui/components/button';
import { api, type ContentItem } from '../api';
import { useHiringPermissions } from '../../../shared/access/useHiringPermissions';
import { useInterviewContentEditor } from './useInterviewContentEditor';
import { InterviewContentDefinition } from './InterviewContentDefinition';
import { InterviewContentAssistant } from './InterviewContentAssistant';
import { InterviewContentActions } from './InterviewContentActions';
import { InterviewContentHistory } from './InterviewContentHistory';
import { InterviewContentRevisions } from '../revisions/InterviewContentRevisions';

export function InterviewContentItemView({
  organizationSlug,
  itemSlug,
  fromCriterion,
}: {
  organizationSlug: string;
  itemSlug: string;
  fromCriterion?: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const permissions = useHiringPermissions(organizationSlug);
  const query = useQuery({
    queryKey: ['interview-content', account.user.id, organizationSlug, itemSlug],
    queryFn: () => api.get(organizationSlug, itemSlug),
    refetchInterval: (query) =>
      query.state.data?.sources.some((source) => !source.isPublished) ? 10000 : false,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid min-w-0 gap-6">
      <QueryContent state={query} loading={t(($) => $['content.loading'])}>
        {(record) => (
          <InterviewContentRecord
            key={`${organizationSlug}:${itemSlug}`}
            organizationSlug={organizationSlug}
            initial={record}
            fromCriterion={fromCriterion}
            canMaintain={permissions.canMaintainContent}
          />
        )}
      </QueryContent>
    </div>
  );
}

function InterviewContentRecord({
  organizationSlug,
  initial,
  canMaintain,
  fromCriterion,
}: {
  organizationSlug: string;
  initial: ContentItem;
  canMaintain: boolean;
  fromCriterion?: string;
}) {
  const { t } = useTranslation('hiring');
  const editor = useInterviewContentEditor(organizationSlug, initial, canMaintain);
  const record = editor.record;
  const origin = record.sources.find((source) => source.criterionSlug === fromCriterion);
  const returnCriteria = origin ? [origin] : record.sources;

  return (
    <div className="grid min-w-0 gap-6">
      <nav
        aria-label={t(($) => $['content.returnToCriteria'])}
        className="flex flex-wrap gap-x-4 gap-y-2"
      >
        {returnCriteria.length ? (
          returnCriteria.map((source) => (
            <Link
              key={source.criterionSlug}
              to="/organizations/$organizationSlug/interview-content/criteria/$criterionSlug"
              params={{ organizationSlug, criterionSlug: source.criterionSlug }}
              className="text-sm text-muted-foreground hover:text-foreground"
            >
              ← {source.content.name || t(($) => $['untitled'])}
            </Link>
          ))
        ) : (
          <Link
            to="/organizations/$organizationSlug/interview-content"
            params={{ organizationSlug }}
            className="text-sm text-muted-foreground hover:text-foreground"
          >
            ← {t(($) => $['content.title'])}
          </Link>
        )}
      </nav>
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 className="mb-2 wrap-break-word">
            {editor.content.text.name || t(($) => $['content.untitled'])}
          </h1>
          <p className="m-0 text-sm">
            {record.draft
              ? t(($) => $['editingRevision'], { number: record.draft.number })
              : t(($) => $['publishedStatus'], { number: record.published?.number ?? 0 })}
          </p>
        </div>
        <div className="flex flex-wrap items-start gap-3">
          <InterviewContentActions
            organizationSlug={organizationSlug}
            editor={editor}
            canMaintain={canMaintain}
          />
          {canMaintain &&
            !record.isArchived &&
            (record.draft ? (
              <Button
                disabled={editor.dirty || editor.pending || !!editor.save.error}
                onClick={() => editor.publish.mutate()}
              >
                <UploadIcon aria-hidden="true" />
                {t(($) => $['publish'])}
              </Button>
            ) : (
              <Button disabled={editor.pending} onClick={() => editor.revise.mutate()}>
                <PencilIcon aria-hidden="true" />
                {t(($) => $['revise'])}
              </Button>
            ))}
        </div>
      </div>
      <ErrorMessage error={editor.publish.error ?? editor.revise.error} />
      {record.isArchived && (
        <p role="status" className="rounded-lg bg-muted p-4 text-sm">
          {t(($) => $['content.archivedHelp'])}
        </p>
      )}
      {record.isExcluded && (
        <p role="status" className="rounded-lg bg-muted p-4 text-sm">
          {t(($) => $['content.excludedHelp'])}
        </p>
      )}
      {!record.draft && (
        <p className="rounded-lg bg-muted p-4 text-sm">
          {t(($) => $['content.publishedImmutable'])}
        </p>
      )}
      <RecordTabs
        keepMounted
        label={t(($) => $['content.title'])}
        items={[
          {
            value: 'definition',
            label: t(($) => $['editor']),
            content: editor.editable ? (
              <AssistantWorkspace
                definitionLabel={t(($) => $['editor'])}
                definition={
                  <InterviewContentDefinition organizationSlug={organizationSlug} editor={editor} />
                }
                assistant={
                  <InterviewContentAssistant organizationSlug={organizationSlug} editor={editor} />
                }
              />
            ) : (
              <InterviewContentDefinition organizationSlug={organizationSlug} editor={editor} />
            ),
          },
          {
            value: 'history',
            label: t(($) => $['history']),
            content: (
              <InterviewContentHistory organizationSlug={organizationSlug} itemSlug={record.slug} />
            ),
          },
          {
            value: 'revisions',
            label: t(($) => $['revisions']),
            content: (
              <InterviewContentRevisions
                organizationSlug={organizationSlug}
                record={record}
                fromCriterion={origin?.criterionSlug}
              />
            ),
          },
        ]}
      />
    </div>
  );
}

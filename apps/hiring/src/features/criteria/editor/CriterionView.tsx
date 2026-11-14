import { ContextHelp } from '@umbrine/app-shell/help';
import { UploadIcon, PencilIcon } from 'lucide-react';
import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { AssistantWorkspace } from '@umbrine/assistant';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs, type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { Button } from '@umbrine/ui/components/button';
import { api, type Criterion } from '../api';
import { useHiringPermissions } from '../../../shared/access/useHiringPermissions';
import { useCriterionEditor } from './useCriterionEditor';
import { CriterionDefinition } from './CriterionDefinition';
import { CriterionAssistant } from './CriterionAssistant';
import { CriterionHistory } from './CriterionHistory';
import { CriterionRevisions } from '../revisions/CriterionRevisions';

export function CriterionView({
  sections,
  organizationSlug,
  criterionSlug,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  criterionSlug: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const permissions = useHiringPermissions(organizationSlug);
  const query = useQuery({
    queryKey: ['criterion', account.user.id, organizationSlug, criterionSlug],
    queryFn: () => api.get(organizationSlug, criterionSlug),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid min-w-0 gap-6">
      <Link
        to="/organizations/$organizationSlug/criteria"
        params={{ organizationSlug }}
        className="text-sm text-muted-foreground hover:text-foreground"
      >
        ← {t(($) => $['criteria'])}
      </Link>
      <QueryContent state={query} loading={t(($) => $['loadingCriterion'])}>
        {(record) => (
          <CriterionRecord
            sections={sections}
            key={`${organizationSlug}:${criterionSlug}`}
            organizationSlug={organizationSlug}
            initial={record}
            canMaintain={permissions.canMaintain}
          />
        )}
      </QueryContent>
    </div>
  );
}

function CriterionRecord({
  sections,
  organizationSlug,
  initial,
  canMaintain,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  initial: Criterion;
  canMaintain: boolean;
}) {
  const { t } = useTranslation('hiring');
  const editor = useCriterionEditor(organizationSlug, initial, canMaintain);
  const record = editor.record;
  return (
    <div className="grid min-w-0 gap-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex items-start gap-2">
            <h1 className="mb-2 wrap-break-word">
              {editor.content.name || t(($) => $['untitled'])}
            </h1>
            <ContextHelp
              article="hiring/preparation"
              section="definitions"
              label={t(($) => $['criteria'])}
            />
          </div>
          <p className="m-0 text-sm">
            {record.draft
              ? t(($) => $['editingRevision'], { number: record.draft.number })
              : t(($) => $['publishedStatus'], { number: record.published?.number ?? 0 })}
          </p>
        </div>
        {canMaintain &&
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
      {!record.draft && (
        <p className="rounded-lg bg-muted p-4 text-sm">{t(($) => $['publishedImmutable'])}</p>
      )}
      <RecordTabs
        {...sections}
        keepMounted
        label={t(($) => $['criteria'])}
        items={[
          {
            value: 'definition',
            label: t(($) => $['editor']),
            content:
              canMaintain && record.draft ? (
                <AssistantWorkspace
                  definitionLabel={t(($) => $['editor'])}
                  definition={<CriterionDefinition editor={editor} />}
                  assistant={
                    <CriterionAssistant organizationSlug={organizationSlug} editor={editor} />
                  }
                />
              ) : (
                <CriterionDefinition editor={editor} />
              ),
          },
          {
            value: 'history',
            label: t(($) => $['history']),
            content: (
              <CriterionHistory organizationSlug={organizationSlug} criterionSlug={record.slug} />
            ),
          },
          {
            value: 'revisions',
            label: t(($) => $['revisions']),
            content: <CriterionRevisions organizationSlug={organizationSlug} record={record} />,
          },
        ]}
      />
    </div>
  );
}

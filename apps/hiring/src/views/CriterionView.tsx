import { Link, useParams } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { Button } from '@umbrine/ui/components/button';
import { api, type Criterion } from '../api';
import { useHiringPermissions } from '../hooks/useHiringPermissions';
import { useCriterionEditor } from '../hooks/useCriterionEditor';
import { CriterionDefinition } from '../components/CriterionDefinition';
import { CriterionAssistant } from '../components/CriterionAssistant';
import { CriterionHistory } from '../components/CriterionHistory';

export function CriterionView() {
  const { organizationSlug, criterionSlug } = useParams({
    from: '/organizations/$organizationSlug/criteria/$criterionSlug',
  });
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const permissions = useHiringPermissions(organizationSlug);
  const query = useQuery({
    queryKey: ['criterion', account.user.id, organizationSlug, criterionSlug],
    queryFn: () => api.criterion(organizationSlug, criterionSlug),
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
  organizationSlug,
  initial,
  canMaintain,
}: {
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
          <h1 className="mb-2 wrap-break-word">{editor.content.name || t(($) => $['untitled'])}</h1>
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
              {t(($) => $['publish'])}
            </Button>
          ) : (
            <Button disabled={editor.pending} onClick={() => editor.revise.mutate()}>
              {t(($) => $['revise'])}
            </Button>
          ))}
      </div>
      {!record.draft && (
        <p className="rounded-lg bg-muted p-4 text-sm">{t(($) => $['publishedImmutable'])}</p>
      )}
      <RecordTabs
        keepMounted
        label={t(($) => $['criteria'])}
        items={[
          {
            value: 'definition',
            label: t(($) => $['editor']),
            content: (
              <div
                className={
                  canMaintain && record.draft
                    ? 'grid items-start gap-6 lg:grid-cols-[minmax(0,1.4fr)_minmax(20rem,1fr)]'
                    : ''
                }
              >
                <CriterionDefinition editor={editor} />
                {canMaintain && record.draft && (
                  <CriterionAssistant organizationSlug={organizationSlug} editor={editor} />
                )}
              </div>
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
            content: (
              <ul className="space-y-3">
                {record.publishedRevisions.map((number) => (
                  <li key={number}>
                    <Link
                      to="/organizations/$organizationSlug/criteria/$criterionSlug/revisions/$revisionNumber"
                      params={{
                        organizationSlug,
                        criterionSlug: record.slug,
                        revisionNumber: String(number),
                      }}
                      className="text-primary hover:underline"
                    >
                      {t(($) => $['revision'], { number })}
                    </Link>
                  </li>
                ))}
              </ul>
            ),
          },
        ]}
      />
    </div>
  );
}

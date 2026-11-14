import { ContextHelp } from '@umbrine/app-shell/help';
import { UploadIcon, PencilIcon, RefreshCwIcon, XIcon } from 'lucide-react';
import { useState } from 'react';
import { AssistantWorkspace } from '@umbrine/assistant';
import { OpeningTypeAssistant } from './OpeningTypeAssistant';
import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs, type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { Button } from '@umbrine/ui/components/button';
import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogCancel,
  AlertDialogAction,
} from '@umbrine/ui/components/alert-dialog';
import { ApiError } from '@umbrine/api-client';
import { useHiringPermissions } from '../../../shared/access/useHiringPermissions';
import { PublishedRevisions } from '../../../shared/revisions/PublishedRevisions';
import { openingTypesApi, type OpeningType } from '../api';
import { useOpeningTypeEditor } from './useOpeningTypeEditor';
import { OpeningTypeDefinition } from './OpeningTypeDefinition';
import { OpeningTypeHistory } from './OpeningTypeHistory';

export function OpeningTypeView({
  sections,
  organizationSlug,
  openingTypeSlug,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  openingTypeSlug: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const permissions = useHiringPermissions(organizationSlug);
  const query = useQuery({
    queryKey: ['opening-type', account.user.id, organizationSlug, openingTypeSlug],
    queryFn: () => openingTypesApi.get(organizationSlug, openingTypeSlug),
    refetchInterval: (query) =>
      query.state.data?.draft?.criteria.some((x) => !x.isPublished) ? 10000 : false,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid min-w-0 gap-6">
      <Link
        to="/organizations/$organizationSlug/opening-types"
        params={{ organizationSlug }}
        className="text-sm text-muted-foreground hover:text-foreground"
      >
        ← {t(($) => $['types.title'])}
      </Link>
      <QueryContent state={query} loading={t(($) => $['types.loadingRecord'])}>
        {(record) => (
          <OpeningTypeRecord
            sections={sections}
            key={`${organizationSlug}:${openingTypeSlug}`}
            organizationSlug={organizationSlug}
            initial={record}
            canMaintain={permissions.canMaintainTypes}
            canViewCriteria={permissions.canViewCriteria}
            canMaintainCriteria={permissions.canMaintain}
          />
        )}
      </QueryContent>
    </div>
  );
}

function OpeningTypeRecord({
  sections,
  organizationSlug,
  initial,
  canMaintain,
  canViewCriteria,
  canMaintainCriteria,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  initial: OpeningType;
  canMaintain: boolean;
  canViewCriteria: boolean;
  canMaintainCriteria: boolean;
}) {
  const { t } = useTranslation('hiring');
  const { t: common } = useTranslation('common');
  const editor = useOpeningTypeEditor(organizationSlug, initial, canMaintain);
  const [confirmReload, setConfirmReload] = useState(false);
  const record = editor.record;
  const blocked = record.draft?.criteria.filter((x) => !x.isPublished) ?? [];
  return (
    <div className="grid min-w-0 gap-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="min-w-0">
          <div className="flex items-start gap-2">
            <h1 className="mb-2 wrap-break-word">
              {editor.content.name || t(($) => $['types.untitled'])}
            </h1>
            <ContextHelp
              article="hiring/preparation"
              section="definitions"
              label={t(($) => $['types.title'])}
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
        <p className="m-0 rounded-lg bg-muted p-4 text-sm">
          {t(($) => $['types.publishedImmutable'])}
        </p>
      )}
      {blocked.length > 0 && (
        <aside
          className="grid gap-3 rounded-lg border border-border bg-muted/40 p-4 text-sm"
          aria-label={t(($) => $['types.blockers'])}
        >
          <p className="m-0">{t(($) => $['types.blockers'])}</p>
          <ul className="m-0 grid gap-2 pl-5">
            {blocked.map((item) => (
              <li key={item.criterionSlug}>
                <Link
                  to="/organizations/$organizationSlug/criteria/$criterionSlug"
                  params={{ organizationSlug, criterionSlug: item.criterionSlug }}
                  className="underline underline-offset-4"
                >
                  {item.content.name || t(($) => $['untitled'])} ·{' '}
                  {t(($) => $['revision'], { number: item.revision })}
                </Link>
              </li>
            ))}
          </ul>
        </aside>
      )}
      {editor.error instanceof ApiError && editor.error.status === 409 && (
        <Button
          variant="outline"
          className="justify-self-start"
          disabled={editor.pending}
          onClick={() => setConfirmReload(true)}
        >
          <RefreshCwIcon aria-hidden="true" />
          {t(($) => $['types.reload'])}
        </Button>
      )}
      <RecordTabs
        {...sections}
        keepMounted
        label={t(($) => $['types.title'])}
        items={[
          {
            value: 'definition',
            label: t(($) => $['editor']),
            content:
              canMaintain && canViewCriteria && record.draft ? (
                <AssistantWorkspace
                  definitionLabel={t(($) => $['editor'])}
                  definition={
                    <OpeningTypeDefinition
                      organizationSlug={organizationSlug}
                      editor={editor}
                      canViewCriteria={canViewCriteria}
                    />
                  }
                  assistant={
                    canMaintain && canViewCriteria && record.draft ? (
                      <OpeningTypeAssistant
                        organizationSlug={organizationSlug}
                        editor={editor}
                        canMaintainCriteria={canMaintainCriteria}
                      />
                    ) : undefined
                  }
                />
              ) : (
                <OpeningTypeDefinition
                  organizationSlug={organizationSlug}
                  editor={editor}
                  canViewCriteria={canViewCriteria}
                />
              ),
          },
          {
            value: 'history',
            label: t(($) => $['history']),
            content: canViewCriteria ? (
              <OpeningTypeHistory organizationSlug={organizationSlug} slug={record.slug} />
            ) : (
              <p className="text-sm">{t(($) => $['types.criteriaPermission'])}</p>
            ),
          },
          {
            value: 'revisions',
            label: t(($) => $['revisions']),
            content: (
              <PublishedRevisions
                revisions={record.publishedRevisions}
                link={(revision) => (
                  <Link
                    to="/organizations/$organizationSlug/opening-types/$openingTypeSlug/revisions/$revisionNumber"
                    params={{
                      organizationSlug,
                      openingTypeSlug: record.slug,
                      revisionNumber: String(revision.number),
                    }}
                  />
                )}
              />
            ),
          },
        ]}
      />
      <AlertDialog open={confirmReload} onOpenChange={setConfirmReload}>
        <AlertDialogContent>
          <AlertDialogTitle>{t(($) => $['types.reload'])}</AlertDialogTitle>
          <AlertDialogDescription>{t(($) => $['types.reloadHelp'])}</AlertDialogDescription>
          <AlertDialogFooter>
            <AlertDialogCancel>
              <XIcon aria-hidden="true" />
              {common(($) => $['actions.cancel'])}
            </AlertDialogCancel>
            <AlertDialogAction
              onClick={() => {
                setConfirmReload(false);
                editor.reload.mutate();
              }}
            >
              <RefreshCwIcon aria-hidden="true" />
              {t(($) => $['types.reload'])}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  );
}

import { ContextHelp } from '@umbrine/app-shell/help';
import { RefreshCwIcon, XIcon } from 'lucide-react';
import { useState } from 'react';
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
import { AssistantWorkspace } from '@umbrine/assistant';
import { useHiringPermissions } from '../../../shared/access/useHiringPermissions';
import { openingsApi, type Opening } from '../api';
import { useOpeningEditor } from './useOpeningEditor';
import { OpeningDefinition } from './OpeningDefinition';
import { OpeningTypeSetup } from './OpeningTypeSetup';
import { OpeningAssistant } from './OpeningAssistant';
import { OpeningHistory } from './OpeningHistory';
import { OpeningPreparationView } from '../preparation/OpeningPreparationView';
import { OpeningPreparationSummary } from '../preparation/OpeningPreparationSummary';
import { OpeningBlueprintView } from '../blueprint/OpeningBlueprintView';
import { ConsiderationsList } from '../../considerations/ConsiderationsList';
import { OpeningWorkflowView } from '../../workflows/OpeningWorkflowView';
import { OpeningInterviewerPool } from '../../interviewers/OpeningInterviewerPool';
export function OpeningView({
  sections,
  organizationSlug,
  openingSlug,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  openingSlug: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const permissions = useHiringPermissions(organizationSlug);
  const query = useQuery({
    queryKey: ['opening', account.user.id, organizationSlug, openingSlug],
    queryFn: () => openingsApi.get(organizationSlug, openingSlug),
    refetchInterval: (query) =>
      query.state.data?.source.criteria.some((x) => !x.isPublished) ||
      (query.state.data?.draft.openingType && !query.state.data.source.typeIsPublished)
        ? 10000
        : false,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid min-w-0 gap-6">
      <Link
        to="/organizations/$organizationSlug/openings"
        params={{ organizationSlug }}
        className="text-sm text-muted-foreground hover:text-foreground"
      >
        ← {t(($) => $['openings.title'])}
      </Link>
      <QueryContent state={query} loading={t(($) => $['openings.loading'])}>
        {(record) => (
          <OpeningRecord
            sections={sections}
            key={`${organizationSlug}:${openingSlug}`}
            organizationSlug={organizationSlug}
            openingSlug={openingSlug}
            initial={record}
            canMaintain={permissions.canMaintainOpenings}
            canViewSources={permissions.canViewCriteria && permissions.canViewTypes}
          />
        )}
      </QueryContent>
    </div>
  );
}
function OpeningRecord({
  sections,
  organizationSlug,
  openingSlug,
  initial,
  canMaintain,
  canViewSources,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  openingSlug: string;
  initial: Opening;
  canMaintain: boolean;
  canViewSources: boolean;
}) {
  const { t } = useTranslation('hiring');
  const { t: common } = useTranslation('common');
  const editor = useOpeningEditor(organizationSlug, openingSlug, initial, canMaintain);
  const [confirmReload, setConfirmReload] = useState(false);
  const definition = (
    <OpeningDefinition
      organizationSlug={organizationSlug}
      editor={editor}
      canViewSources={canViewSources}
    />
  );
  return (
    <div className="grid min-w-0 gap-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          {editor.record.draft.code && (
            <p className="mb-2 text-sm text-muted-foreground">{editor.record.draft.code}</p>
          )}
          <div className="flex items-start gap-2">
            <h1 className="mb-2 wrap-break-word">
              {editor.content.name || t(($) => $['openings.untitled'])}
            </h1>
            <ContextHelp
              article="hiring/preparation"
              section="opening"
              label={t(($) => $['openings.title'])}
            />
          </div>
          <p className="m-0 text-sm">{t(($) => $['openings.preparation'])}</p>
        </div>
        <Button variant="outline" disabled={editor.pending} onClick={() => setConfirmReload(true)}>
          <RefreshCwIcon aria-hidden="true" />
          {t(($) => $['types.reload'])}
        </Button>
      </div>
      <OpeningPreparationSummary
        organizationSlug={organizationSlug}
        openingSlug={editor.record.slug}
      />
      <RecordTabs
        {...sections}
        keepMounted
        label={t(($) => $['openings.title'])}
        items={[
          {
            value: 'workflow',
            label: t(($) => $['workflow.title']),
            content: (
              <div className="grid gap-6">
                <OpeningTypeSetup
                  organizationSlug={organizationSlug}
                  editor={editor}
                  canViewSources={canViewSources}
                />
                <OpeningWorkflowView
                  organizationSlug={organizationSlug}
                  openingSlug={editor.record.slug}
                  canMaintain={canMaintain}
                  authoringPending={editor.dirty || editor.pending}
                />
              </div>
            ),
          },
          {
            value: 'definition',
            label: t(($) => $['editor']),
            content:
              editor.editable && canViewSources ? (
                <AssistantWorkspace
                  definitionLabel={t(($) => $['editor'])}
                  definition={definition}
                  assistant={
                    <OpeningAssistant organizationSlug={organizationSlug} editor={editor} />
                  }
                />
              ) : (
                definition
              ),
          },
          {
            value: 'preparation',
            label: t(($) => $['preparation.title']),
            content: (
              <OpeningPreparationView
                organizationSlug={organizationSlug}
                openingSlug={editor.record.slug}
                canMaintain={canMaintain}
                authoringPending={editor.dirty || editor.pending}
              />
            ),
          },
          {
            value: 'interviewers',
            label: t(($) => $['pool.title']),
            content: (
              <OpeningInterviewerPool
                organizationSlug={organizationSlug}
                openingSlug={editor.record.slug}
                canMaintain={canMaintain}
              />
            ),
          },
          {
            value: 'blueprint',
            label: t(($) => $['workflow.standaloneBlueprint']),
            content: (
              <OpeningBlueprintView
                organizationSlug={organizationSlug}
                openingSlug={editor.record.slug}
                canMaintain={canMaintain}
                authoringPending={editor.dirty || editor.pending}
              />
            ),
          },
          {
            value: 'candidates',
            label: t(($) => $['candidate.title']),
            content: (
              <ConsiderationsList
                organizationSlug={organizationSlug}
                openingSlug={editor.record.slug}
              />
            ),
          },
          {
            value: 'history',
            label: t(($) => $['history']),
            content: (
              <OpeningHistory organizationSlug={organizationSlug} slug={editor.record.slug} />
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

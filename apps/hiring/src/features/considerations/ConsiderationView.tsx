import {
  Breadcrumb,
  BreadcrumbList,
  BreadcrumbItem,
  BreadcrumbSeparator,
  BreadcrumbPage,
} from '@umbrine/ui/components/breadcrumb';
import { screeningOutcomeKey } from './screening/api';
import { CaseInterviews } from '../interviews/CaseInterviews';
import { InterviewPreparationView } from './preparation/InterviewPreparationView';
import { useState } from 'react';
import { ArrowUpRightIcon, FileTextIcon, RefreshCwIcon } from 'lucide-react';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { Markdown } from '@umbrine/ui/components/markdown';
import { Link } from '@tanstack/react-router';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs, type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { Card, CardHeader, CardContent } from '@umbrine/ui/components/card';
import { FormattableMarkdownField } from '@umbrine/assistant';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Badge } from '@umbrine/ui/components/badge';
import { useHiringPermissions } from '@/shared/access/useHiringPermissions';
import { HiringSaveControls } from '../shared/HiringSaveControls';
import { HiringArchiveButton } from '../shared/HiringArchiveButton';
import { HiringCandidateHistory } from '../shared/HiringCandidateHistory';
import { useRecordEditor as useHiringRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import { useConsiderationTextFormatting } from '../shared/useHiringTextFormatting';
import { CandidateBackgroundSource } from './CandidateBackgroundSource';
import { CandidatePipelineView } from '../workflows/CandidatePipelineView';
import { CandidateBriefView } from './brief/CandidateBriefView';
import { considerationsApi, type ConsiderationDetail } from './api';
export function ConsiderationView({
  sections,
  organizationSlug,
  considerationSlug,
  initialTab,
  fromOpening,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  considerationSlug: string;
  initialTab?: 'preparation' | 'brief' | 'interviews';
  fromOpening?: boolean;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const query = useQuery({
    queryKey: ['consideration', account.user.id, organizationSlug, considerationSlug],
    queryFn: () => considerationsApi.get(organizationSlug, considerationSlug),
    refetchInterval: 15000,
    meta: { errorDisplay: 'inline' },
  });
  if (
    query.error &&
    'status' in query.error &&
    (query.error.status === 404 || query.error.status === 403)
  ) {
    return (
      <CandidatePipelineView
        organizationSlug={organizationSlug}
        considerationSlug={considerationSlug}
      />
    );
  }

  return (
    <QueryContent state={query} loading={t(($) => $['cases.loading'])}>
      {(record) => (
        <ConsiderationRecord
          sections={sections}
          organizationSlug={organizationSlug}
          initial={record}
          initialTab={initialTab}
          fromOpening={fromOpening}
        />
      )}
    </QueryContent>
  );
}
function ConsiderationRecord({
  sections,
  organizationSlug,
  initial,
  initialTab,
  fromOpening,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  initial: ConsiderationDetail;
  initialTab?: 'preparation' | 'brief' | 'interviews';
  fromOpening?: boolean;
}) {
  const account = useAccount();
  const client = useQueryClient();
  const { t } = useTranslation('hiring');
  const permissions = useHiringPermissions(organizationSlug);
  const [briefPending, setBriefPending] = useState(false);
  const formatText = useConsiderationTextFormatting(organizationSlug, initial.slug);
  const canMaintain = permissions.canMaintainConsiderations && !initial.isArchived;
  const editor = useHiringRecordEditor({
    initial,
    editable: canMaintain && !briefPending,
    queryKey: ['consideration', account.user.id, organizationSlug, initial.slug],
    historyKey: ['consideration-history', account.user.id, organizationSlug, initial.slug],
    valuesOf: (record: ConsiderationDetail) => ({ screeningNotes: record.context.screeningNotes }),
    saveRecord: (values, record) =>
      considerationsApi.save(organizationSlug, initial.slug, {
        ...values,
        expectedVersion: record.version,
      }),
    loadRecord: () => considerationsApi.get(organizationSlug, initial.slug),
    onSaved: () =>
      Promise.all(
        ['candidate-brief', 'screening-decision'].map((key) =>
          client.invalidateQueries({
            queryKey: [key, account.user.id, organizationSlug, initial.slug],
          }),
        ),
      ),
  });
  const refreshCv = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      considerationsApi.refreshCv(organizationSlug, initial.slug, {
        expectedVersion: editor.record.version,
        expectedCandidateVersion: editor.record.candidateVersion,
      }),
    onSuccess: async (result) => {
      await editor.acknowledgeSavedRecord(result);
      await client.invalidateQueries({
        queryKey: ['candidate-brief', account.user.id, organizationSlug, initial.slug],
      });
    },
  });
  const archive = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      considerationsApi.archive(organizationSlug, initial.slug, {
        isArchived: !editor.record.isArchived,
        expectedVersion: editor.record.version,
      }),
    onSuccess: async (result) => {
      await editor.replaceFromSavedRecord(result);
      await client.invalidateQueries({
        queryKey: ['considerations', account.user.id, organizationSlug],
      });
    },
  });
  return (
    <div className="grid min-w-0 gap-6">
      <header className="flex flex-wrap items-start justify-between gap-4">
        <div className="grid gap-2">
          <Breadcrumb>
            <BreadcrumbList>
              {fromOpening ? (
                <>
                  <BreadcrumbItem>
                    <Link
                      to="/organizations/$organizationSlug/openings"
                      params={{ organizationSlug }}
                    >
                      {t(($) => $['openings.title'])}
                    </Link>
                  </BreadcrumbItem>
                  <BreadcrumbSeparator />
                  <BreadcrumbItem>
                    <Link
                      to="/organizations/$organizationSlug/openings/$openingSlug"
                      params={{ organizationSlug, openingSlug: initial.opening.slug }}
                      search={{ tab: 'candidates' }}
                    >
                      {initial.opening.name || t(($) => $['openings.untitled'])}
                    </Link>
                  </BreadcrumbItem>
                </>
              ) : (
                <>
                  <BreadcrumbItem>
                    <Link
                      to="/organizations/$organizationSlug/candidates"
                      params={{ organizationSlug }}
                    >
                      {t(($) => $['candidate.title'])}
                    </Link>
                  </BreadcrumbItem>
                  <BreadcrumbSeparator />
                  <BreadcrumbItem>
                    <Link
                      className="text-sm text-muted-foreground"
                      to="/organizations/$organizationSlug/candidates/$candidateSlug"
                      params={{ organizationSlug, candidateSlug: initial.candidate.slug }}
                    >
                      {initial.candidate.name || t(($) => $['candidate.untitled'])}
                    </Link>
                  </BreadcrumbItem>
                </>
              )}
              <BreadcrumbSeparator />
              <BreadcrumbItem>
                <BreadcrumbPage>
                  {fromOpening
                    ? editor.record.candidate.name || t(($) => $['candidate.untitled'])
                    : initial.opening.name || t(($) => $['openings.untitled'])}
                </BreadcrumbPage>
              </BreadcrumbItem>
            </BreadcrumbList>
          </Breadcrumb>
          <h1 className="m-0 wrap-break-word">
            {editor.record.candidate.name || t(($) => $['candidate.untitled'])}
          </h1>
          <Link
            className="text-sm underline"
            to="/organizations/$organizationSlug/openings/$openingSlug"
            params={{ organizationSlug, openingSlug: initial.opening.slug }}
          >
            {t(($) => $['cases.openOpening'])}:{' '}
            {initial.opening.name || t(($) => $['openings.untitled'])}{' '}
            <ArrowUpRightIcon aria-hidden="true" className="inline size-4" />
          </Link>
          <Badge variant="secondary" className="justify-self-start">
            {t(($) => $[screeningOutcomeKey(editor.record.screeningOutcome)])}
          </Badge>
          {editor.record.isArchived && <Badge>{t(($) => $['record.archived'])}</Badge>}
        </div>
        {permissions.canMaintainConsiderations && (
          <HiringArchiveButton
            archived={editor.record.isArchived}
            disabled={editor.dirty || editor.pending || !!editor.save.error || briefPending}
            pending={archive.isPending}
            onConfirm={() => archive.mutate()}
          />
        )}
      </header>
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $['cases.caseHelp'])}</p>
      <ErrorMessage error={archive.error ?? refreshCv.error ?? permissions.error} />
      <RecordTabs
        {...sections}
        defaultValue={initialTab}
        keepMounted
        label={t(($) => $['cases.title'])}
        items={[
          {
            value: 'context',
            label: t(($) => $['cases.context']),
            content: (
              <Card>
                <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
                  <h2 className="m-0 text-base font-semibold">{t(($) => $['cases.context'])}</h2>
                  {editor.editable && (
                    <HiringSaveControls
                      {...editor}
                      error={editor.save.error ?? editor.reload.error}
                      onRetry={editor.retry}
                      onDiscard={() => editor.reload.mutate()}
                    />
                  )}
                </CardHeader>
                <CardContent className="grid gap-6">
                  {briefPending && (
                    <p role="status" className="m-0 text-sm text-muted-foreground">
                      {t(($) => $['cases.briefPending'])}
                    </p>
                  )}
                  <p className="m-0 text-sm text-muted-foreground">
                    {t(($) => $['cases.contextHelp'])}
                  </p>
                  <ErrorMessage error={editor.save.error ?? editor.reload.error} />
                  <section
                    aria-label={t(($) => $['cases.cv'])}
                    className="grid gap-3 rounded-lg border border-border p-4"
                  >
                    <div className="flex flex-wrap items-center justify-between gap-3">
                      <h3 className="m-0 flex items-center gap-2 text-sm font-semibold">
                        <FileTextIcon aria-hidden="true" className="size-4" />
                        {t(($) => $['cases.cv'])}
                      </h3>
                      <Link
                        className={buttonVariants({ variant: 'outline', size: 'sm' })}
                        to="/organizations/$organizationSlug/candidates/$candidateSlug"
                        params={{ organizationSlug, candidateSlug: initial.candidate.slug }}
                        search={{ tab: 'sources' }}
                      >
                        {t(($) => $['cases.editProfileCv'])}
                      </Link>
                    </div>
                    <p className="m-0 text-xs text-muted-foreground">
                      {t(($) => $['cases.cvSnapshotHelp'])}
                    </p>
                    {editor.record.hasDifferentCandidateCv && (
                      <div className="grid gap-3 rounded-md bg-muted p-3" role="status">
                        <p className="m-0 text-sm">{t(($) => $['cases.cvUpdateAvailable'])}</p>
                        {canMaintain && (
                          <Button
                            className="justify-self-start"
                            variant="outline"
                            disabled={
                              editor.dirty || editor.pending || briefPending || refreshCv.isPending
                            }
                            onClick={() => refreshCv.mutate()}
                          >
                            <RefreshCwIcon aria-hidden="true" />
                            {t(($) => $['cases.refreshCv'])}
                          </Button>
                        )}
                      </div>
                    )}
                    <div className="max-h-96 overflow-y-auto">
                      <Markdown>
                        {editor.record.context.cvText || t(($) => $['cases.emptyCv'])}
                      </Markdown>
                    </div>
                  </section>
                  <CandidateBackgroundSource
                    organizationSlug={organizationSlug}
                    record={editor.record}
                    disabled={
                      !canMaintain ||
                      editor.dirty ||
                      editor.pending ||
                      briefPending ||
                      !!editor.save.error
                    }
                    onChanged={(result) => editor.acknowledgeSavedRecord(result)}
                  />
                  <editor.form.Field name="screeningNotes">
                    {(field) => (
                      <FormattableMarkdownField
                        field={field}
                        onFormat={formatText}
                        formattingDisabled={editor.dirty || editor.pending || !!editor.save.error}
                        label={t(($) => $['cases.screening'])}
                        rows={6}
                        maxLength={128000}
                        disabled={!editor.editable}
                      />
                    )}
                  </editor.form.Field>
                </CardContent>
              </Card>
            ),
          },
          {
            value: 'brief',
            label: t(($) => $['brief.title']),
            content: (
              <CandidateBriefView
                organizationSlug={organizationSlug}
                considerationSlug={initial.slug}
                editable={canMaintain}
                onPendingChange={setBriefPending}
                contextPending={editor.dirty || editor.pending || !!editor.save.error}
              />
            ),
          },
          ...(permissions.canViewContent && permissions.canViewInterviewers
            ? [
                {
                  value: 'preparation',
                  label: t(($) => $['interviewPreparation.title']),
                  content: (
                    <InterviewPreparationView
                      organizationSlug={organizationSlug}
                      considerationSlug={initial.slug}
                      editable={canMaintain && !briefPending && !editor.dirty && !editor.pending}
                    />
                  ),
                },
              ]
            : []),
          {
            value: 'pipeline',
            label: t(($) => $['workflow.title']),
            content: (
              <CandidatePipelineView
                organizationSlug={organizationSlug}
                considerationSlug={initial.slug}
                openingSlug={initial.opening.slug}
                screeningBlocked={editor.dirty || editor.pending || briefPending}
                isArchived={editor.record.isArchived}
              />
            ),
          },
          {
            value: 'interviews',
            label: t(($) => $['interviews.title']),
            content: (
              <CaseInterviews
                organizationSlug={organizationSlug}
                considerationSlug={initial.slug}
                editable={
                  canMaintain && permissions.canViewContent && permissions.canViewInterviewers
                }
              />
            ),
          },
          {
            value: 'history',
            label: t(($) => $['history']),
            content: (
              <HiringCandidateHistory
                organizationSlug={organizationSlug}
                slug={initial.slug}
                kind="consideration"
              />
            ),
          },
        ]}
      />
    </div>
  );
}
